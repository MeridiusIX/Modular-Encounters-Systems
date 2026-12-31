using System;
using System.Collections.Generic;
using System.Linq;
using VRageMath;
using static ModularEncountersSystems.Behavior.Subsystems.AutoPilot.RouteManager;

namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
{
    public static class PathManager
    {
        public static long GraphRevision { get; private set; }

        public static void IncrementGraphRevision()
        {
            GraphRevision++;
        }

        public static void Reset()
        {
            GraphRevision++;

            HashSet<ShortestPath> paths = new HashSet<ShortestPath>();

            foreach (Node node in NodeManager.Nodes.Values)
            {
                foreach (var destination in node.Destinations.Values)
                {
                    foreach (ShortestPath path in destination.Values)
                        paths.Add(path);
                }
            }

            foreach (ShortestPath path in paths)
                path.Invalidate();

            foreach (Node node in NodeManager.Nodes.Values)
                node.Destinations.Clear();
        }

        public static ShortestPath GetPath(Node startNode, PathRequest request)
        {
            if (startNode == null || request == null || request.Destination == null || request.Conditions == null)
                return null;

            if (!startNode.Active || !request.Destination.Active)
                return null;

            if (startNode == request.Destination)
            {
                if (!NodeAllowed(startNode, request.Conditions))
                    return null;

                return new ShortestPath(startNode, request.Destination, 0, new List<Route>(), new List<Node> { startNode }, GraphRevision, request.GetCacheKey());
            }

            string cacheKey = request.GetCacheKey();

            Dictionary<string, ShortestPath> cachedPaths;

            if (startNode.Destinations.TryGetValue(request.Destination, out cachedPaths))
            {
                ShortestPath cachedPath;

                if (cachedPaths.TryGetValue(cacheKey, out cachedPath))
                {
                    if (cachedPath.Valid && cachedPath.GraphRevision == GraphRevision)
                        return cachedPath;

                    cachedPath.Invalidate();
                }
            }

            return CalculatePath(startNode, request, cacheKey);
        }

        private static ShortestPath CalculatePath(Node startNode, PathRequest request, string cacheKey)
        {
            Node destination = request.Destination;

            if (!NodeAllowed(startNode, request.Conditions) || !NodeAllowed(destination, request.Conditions))
                return null;

            List<Node> openSet = new List<Node>();
            HashSet<Node> closedSet = new HashSet<Node>();

            Dictionary<Node, double> gScore = new Dictionary<Node, double>();
            Dictionary<Node, Node> cameFromNode = new Dictionary<Node, Node>();
            Dictionary<Node, Route> cameFromRoute = new Dictionary<Node, Route>();

            openSet.Add(startNode);
            gScore[startNode] = 0;

            while (openSet.Count > 0)
            {
                Node current = GetLowestCostNode(openSet, gScore);

                if (current == destination)
                {
                    CreateCachedPaths(startNode, destination, cameFromNode, cameFromRoute, cacheKey);

                    Dictionary<string, ShortestPath> paths;

                    if (startNode.Destinations.TryGetValue(destination, out paths))
                    {
                        ShortestPath result;

                        if (paths.TryGetValue(cacheKey, out result))
                            return result;
                    }

                    return null;
                }

                openSet.Remove(current);
                closedSet.Add(current);

                foreach (Route route in current.OutgoingRoutes)
                    ProcessRoute(current, route, request.Conditions, closedSet, openSet, gScore, cameFromNode, cameFromRoute);

                foreach (Route route in current.IncomingRoutes)
                {
                    if (route.Bidirectional)
                        ProcessRoute(current, route, request.Conditions, closedSet, openSet, gScore, cameFromNode, cameFromRoute);
                }
            }

            return null;
        }

        private static void ProcessRoute(Node current, Route route, TravelConditions conditions, HashSet<Node> closedSet, List<Node> openSet, Dictionary<Node, double> gScore, Dictionary<Node, Node> cameFromNode, Dictionary<Node, Route> cameFromRoute)
        {
            if (!RouteAllowed(route, conditions))
                return;

            Node nextNode = route.GetNextNode(current);

            if (nextNode == null || !NodeAllowed(nextNode, conditions) || closedSet.Contains(nextNode))
                return;

            double tentativeGScore = gScore[current] + route.Cost;
            double existingGScore;

            if (gScore.TryGetValue(nextNode, out existingGScore) && tentativeGScore >= existingGScore)
                return;

            cameFromNode[nextNode] = current;
            cameFromRoute[nextNode] = route;
            gScore[nextNode] = tentativeGScore;

            if (!openSet.Contains(nextNode))
                openSet.Add(nextNode);
        }

        private static Node GetLowestCostNode(List<Node> openSet, Dictionary<Node, double> gScore)
        {
            Node lowestNode = null;
            double lowestScore = double.MaxValue;

            foreach (var node in openSet)
            {
                double score = gScore[node];

                if (score < lowestScore)
                {
                    lowestScore = score;
                    lowestNode = node;
                }
            }

            return lowestNode;
        }

        private static bool NodeAllowed(Node node, TravelConditions conditions)
        {
            if (node == null || !node.Active || !node.Resolved)
                return false;

            return TagsAllowed(node.Tags, conditions.RequiredTags, conditions.ExcludedTags);
        }

        private static bool RouteAllowed(Route route, TravelConditions conditions)
        {
            if (route == null || !route.Active || !route.Resolved)
                return false;

            if (route.RequiresFlying && !conditions.CanNavigateFlyingRoutes)
                return false;

            return TagsAllowed(route.Tags, conditions.RequiredTags, conditions.ExcludedTags);
        }

        public static bool TagsAllowed(IEnumerable<string> availableTags, List<string> requiredTags, List<string> excludedTags)
        {
            availableTags = availableTags ?? new List<string>();
            requiredTags = requiredTags ?? new List<string>();
            excludedTags = excludedTags ?? new List<string>();

            foreach (var tag in requiredTags)
                if (!availableTags.Contains(tag, StringComparer.OrdinalIgnoreCase))
                    return false;

            foreach (var tag in excludedTags)
                if (availableTags.Contains(tag, StringComparer.OrdinalIgnoreCase))
                    return false;

            return true;
        }

        private static void CreateCachedPaths(Node startNode, Node destination, Dictionary<Node, Node> cameFromNode, Dictionary<Node, Route> cameFromRoute, string cacheKey)
        {
            List<Node> pathNodes = new List<Node>();
            List<Route> pathRoutes = new List<Route>();

            Node current = destination;

            pathNodes.Add(current);

            while (current != startNode)
            {
                Node previousNode;
                Route previousRoute;

                if (!cameFromNode.TryGetValue(current, out previousNode) || !cameFromRoute.TryGetValue(current, out previousRoute))
                    return;

                pathRoutes.Add(previousRoute);

                current = previousNode;
                pathNodes.Add(current);
            }

            pathNodes.Reverse();
            pathRoutes.Reverse();

            // Create a separate remaining path for every node except the destination.
            for (int i = 0; i < pathNodes.Count - 1; i++)
            {
                Node cacheNode = pathNodes[i];

                List<Node> remainingNodes = pathNodes.Skip(i).ToList();
                List<Route> remainingRoutes = pathRoutes.Skip(i).ToList();

                double totalCost = remainingRoutes.Sum(route => route.Cost);

                Dictionary<string, ShortestPath> cachedPaths;
                ShortestPath existingPath;

                if (cacheNode.Destinations.TryGetValue(destination, out cachedPaths) &&
                    cachedPaths.TryGetValue(cacheKey, out existingPath))
                {
                    if (existingPath.Valid && existingPath.GraphRevision == GraphRevision)
                        continue;

                    existingPath.Invalidate();
                }

                if (!cacheNode.Destinations.TryGetValue(destination, out cachedPaths))
                {
                    cachedPaths = new Dictionary<string, ShortestPath>();
                    cacheNode.Destinations.Add(destination, cachedPaths);
                }

                ShortestPath path = new ShortestPath(cacheNode, destination, totalCost, remainingRoutes, remainingNodes, GraphRevision, cacheKey);
                cachedPaths[cacheKey] = path;
            }
        }

        public class TravelConditions
        {
            public bool CanNavigateFlyingRoutes;
            public List<string> RequiredTags;
            public List<string> ExcludedTags;
        }

        public class NetworkEntryPoint
        {
            public Node Node;
            public Route Route;

            public Vector3D Position;
            public double Distance;

            public int CoordinateIndex;

            public bool IsNode
            {
                get { return Node != null; }
            }

            public bool IsRoute
            {
                get { return Route != null; }
            }
        }

        /// <summary>
        /// All nodes from which the destination can be reached, including the destination itself.
        /// </summary>
        private static HashSet<Node> GetNodesLeadingTo(PathRequest request)
        {
            var nodes = new HashSet<Node>();
            var openNodes = new Queue<Node>();

            if (NodeAllowed(request.Destination, request.Conditions))
            {
                nodes.Add(request.Destination);
                openNodes.Enqueue(request.Destination);
            }

            while (openNodes.Count > 0)
            {
                Node current = openNodes.Dequeue();

                foreach (Route route in current.IncomingRoutes)
                    if (RouteAllowed(route, request.Conditions) && NodeAllowed(route.StartNode, request.Conditions) && nodes.Add(route.StartNode))
                        openNodes.Enqueue(route.StartNode);

                foreach (Route route in current.OutgoingRoutes)
                    if (route.Bidirectional && RouteAllowed(route, request.Conditions) && NodeAllowed(route.EndNode, request.Conditions) && nodes.Add(route.EndNode))
                        openNodes.Enqueue(route.EndNode);
            }

            return nodes;
        }

        /// <summary>
        /// The closest node or route coordinate from which the destination can be reached.
        /// </summary>
        public static NetworkEntryPoint GetClosestNetworkEntryPoint(Vector3D position, PathRequest request)
        {
            if (request == null || request.Conditions == null)
                return null;

            HashSet<Node> reachableNodes = GetNodesLeadingTo(request);
            Node closestNode = NodeManager.GetClosestNode(position, request.Conditions, reachableNodes);
            RouteClosestPoint closestPointOnRoute = RouteManager.GetClosestRouteCoordinate(position, request.Conditions, reachableNodes);

            double nodeDistance = closestNode != null ? closestNode.GetNavigationDistance(position) : double.MaxValue;
            double routeDistance = closestPointOnRoute != null ? closestPointOnRoute.Distance : double.MaxValue;

            if (closestNode == null && closestPointOnRoute == null)
                return null;

            if (nodeDistance <= routeDistance)
            {
                return new NetworkEntryPoint()
                {
                    Node = closestNode,
                    Position = closestNode.Position,
                    Distance = nodeDistance,
                    CoordinateIndex = -1
                };
            }

            return new NetworkEntryPoint()
            {
                Route = closestPointOnRoute.Route,
                Position = closestPointOnRoute.Position,
                Distance = routeDistance,
                CoordinateIndex = closestPointOnRoute.CoordinateIndex
            };
        }
    }
}
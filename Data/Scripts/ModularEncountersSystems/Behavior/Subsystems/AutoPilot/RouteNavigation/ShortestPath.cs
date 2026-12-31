using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
{
    public class ShortestPath
    {
        public bool Valid = true;
        public readonly Node Endpoint;
        public readonly string CacheKey;
        public readonly long GraphRevision;

        public readonly double Cost;
        private readonly List<Route> _routesToTake = new List<Route>();
        public IEnumerable<Route> RoutesToTake { get { return _routesToTake; } }

        public readonly Node CacheNode;

        private readonly HashSet<Node> _nodes = new HashSet<Node>();
        private readonly HashSet<Route> _routes = new HashSet<Route>();

        public ShortestPath(Node cacheNode, Node endpoint, double cost, List<Route> routes, List<Node> nodes, long graphRevision, string cacheKey)
        {
            CacheNode = cacheNode;
            Endpoint = endpoint;
            Cost = cost;
            _routesToTake.AddRange(routes);
            GraphRevision = graphRevision;
            CacheKey = cacheKey;

            if (cacheNode == endpoint && routes.Count == 0)
                return;

            foreach (var node in nodes)
            {
                if (node == null || !_nodes.Add(node))
                    continue;

                node.RegisterPath(this);
            }

            foreach (var route in routes)
            {
                if (route == null || !_routes.Add(route))
                    continue;

                route.RegisterPath(this);
            }
        }

        public void Invalidate()
        {
            if (!Valid)
                return;

            Valid = false;

            foreach (var node in _nodes)
                node.UnregisterPath(this);

            foreach (var route in _routes)
                route.UnregisterPath(this);

            _nodes.Clear();
            _routes.Clear();

            if (CacheNode != null && Endpoint != null)
                CacheNode.RemoveCachedPath(this);
        }

        public Route GetNextRoute(Node currentNode)
        {
            if (!Valid || currentNode == null || _routesToTake.Count == 0)
                return null;

            if (!_nodes.Contains(currentNode))
                return null;

            Route route = _routesToTake[0];

            if (route.GetNextNode(currentNode) == null)
                return null;

            return route;
        }

        public void GetPathOverview(StringBuilder sb, string indent = "")
        {
            sb.Append($"{indent}- Cache Key:                  ").Append(CacheKey).AppendLine();
            sb.Append($"{indent}  - Destination:              ").Append(Endpoint.NodeId).AppendLine();
            sb.Append($"{indent}  - Valid:                    ").Append(Valid).AppendLine();
            sb.Append($"{indent}  - Graph Revision:           ").Append(GraphRevision).AppendLine();
            sb.Append($"{indent}  - Cost:                     ").Append(Math.Round(Cost, 0)).AppendLine();
            sb.Append($"{indent}  - Cached in Nodes:          ").Append(string.Join(", ", _nodes.Select(node => node.NodeId))).AppendLine();

            sb.Append($"{indent}  - Routes ({_routes.Count}):").AppendLine();

            int index = 0;
            foreach (Route route in _routesToTake)
                sb.Append($"{indent}    - Step {index++}: {route.RouteId}").AppendLine();

            sb.AppendLine();
        }
    }
}
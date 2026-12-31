using System;
using System.Collections.Generic;
using System.Linq;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.Logging;
using ModularEncountersSystems.Sync;
using Sandbox.Game;
using Sandbox.ModAPI;
using VRageMath;
using static ModularEncountersSystems.Behavior.Subsystems.AutoPilot.PathManager;

namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
{
    public static class RouteManager
    {
        public static Dictionary<string, Route> Routes = new Dictionary<string, Route>();

        public static void LoadRoutes()
        {
            Routes.Clear();

            string name = "Routes";
            string path = $"Data\\RouteNavigation\\{name}.xml";

            foreach (var mod in MyAPIGateway.Session.Mods)
            {
                if (!MyAPIGateway.Utilities.FileExistsInModLocation(path, mod))
                    continue;

                RoutesDefinition definition = null;

                try
                {
                    using (var reader = MyAPIGateway.Utilities.ReadFileInModLocation(path, mod))
                    {
                        string contents = reader.ReadToEnd();
                        definition = MyAPIGateway.Utilities.SerializeFromXML<RoutesDefinition>(contents);
                    }
                }
                catch (Exception exc)
                {
                    SpawnLogger.Write($"Could not deserialize '{name}.xml' in mod '{mod}'.", SpawnerDebugEnum.Error, true);
                    SpawnLogger.Write(exc.ToString(), SpawnerDebugEnum.Error, true);
                    continue;
                }

                if (definition == null || definition.Routes == null)
                    continue;

                foreach (var routeDefinition in definition.Routes)
                {
                    if (routeDefinition == null || string.IsNullOrWhiteSpace(routeDefinition.RouteId))
                    {
                        SpawnLogger.Write($"Skipping route with missing or invalid ID in '{name}.xml' of mod '{mod}'.", SpawnerDebugEnum.Pathing);
                        continue;
                    }

                    if (Routes.ContainsKey(routeDefinition.RouteId))
                        SpawnLogger.Write($"Duplicate Route ID '{routeDefinition.RouteId}' found in mod '{mod}'. Overriding the previously loaded definition.", SpawnerDebugEnum.Pathing);

                    try
                    {
                        Route route = new Route(routeDefinition);
                        Routes[route.RouteId] = route;
                    }
                    catch (Exception exc)
                    {
                        SpawnLogger.Write($"Could not create route '{routeDefinition.RouteId}' from file '{name}.xml' mod '{mod}'.", SpawnerDebugEnum.Error, true);
                        SpawnLogger.Write(exc.ToString(), SpawnerDebugEnum.Error, true);
                    }
                }
            }
        }

        public static void ResolveNodeReferences()
        {
            foreach (Route route in Routes.Values)
            {
                route.StartNode = null;
                route.EndNode = null;
            }

            foreach (Node node in NodeManager.Nodes.Values)
            {
                node.IncomingRoutes.Clear();
                node.OutgoingRoutes.Clear();
            }

            foreach (var node in NodeManager.Nodes.Values)
            {
                foreach (var routeId in node.IncomingRouteIds)
                {
                    Route route = GetRoute(routeId);

                    if (route == null)
                        continue;

                    if (route.EndNode != null && route.EndNode != node)
                    {
                        SpawnLogger.Write($"Route '{routeId}' has multiple end nodes.", SpawnerDebugEnum.Error, true);
                        continue;
                    }

                    route.EndNode = node;

                    if (!node.IncomingRoutes.Contains(route))
                        node.IncomingRoutes.Add(route);
                }

                foreach (var routeId in node.OutgoingRouteIds)
                {
                    Route route = GetRoute(routeId);

                    if (route == null)
                        continue;

                    if (route.StartNode != null && route.StartNode != node)
                    {
                        SpawnLogger.Write($"Route '{routeId}' has multiple start nodes.", SpawnerDebugEnum.Error, true);
                        continue;
                    }

                    route.StartNode = node;

                    if (!node.OutgoingRoutes.Contains(route))
                        node.OutgoingRoutes.Add(route);
                }
            }
        }

        public static void CalculateRouteCosts()
        {
            foreach (Route route in Routes.Values)
            {
                if (route.StartNode == null || route.EndNode == null)
                {
                    SpawnLogger.Write($"Route '{route.RouteId}' has an unresolved endpoint.", SpawnerDebugEnum.Error, true);
                    continue;
                }

                if (route.StartNode == route.EndNode)
                {
                    SpawnLogger.Write($"Route '{route.RouteId}' ends and starts at the same node '{route.StartNode.NodeId}'.", SpawnerDebugEnum.Error, true);
                    continue;
                }

                if (route.RouteType == RouteType.Standard && route.Coordinates.Count == 0)
                    SpawnLogger.Write($"'{route.RouteId}' is RouteType 'Standard' but defines no valid coordinates.", SpawnerDebugEnum.Error, true);

                if (route.RouteType == RouteType.CoordinateTransition && route.Coordinates.Count != 0)
                    SpawnLogger.Write($"'{route.RouteId}' is RouteType 'CoordinateTransition' but defines coordinates.", SpawnerDebugEnum.Error, true);

                route.CalculateCost(false);
            }
        }

        public static List<bool> ResolveAllRouteCoordinates()
        {
            List<bool> results = new List<bool>();

            foreach (var r in Routes.Values)
                results.Add(r.CalculateCoordinates());

            return results;
        }

        public static Route GetRoute(string routeId)
        {
            Route route = null;

            if (string.IsNullOrWhiteSpace(routeId))
                return null;

            if (Routes.TryGetValue(routeId, out route))
                return route;

            return null;
        }

        public static List<Route> GetRoutesByTags(List<string> tags)
        {
            List<Route> routes = new List<Route>();

            foreach (var route in Routes.Values)
                foreach (var tag in tags)
                    if (route.Tags.Contains(tag))
                    {
                        routes.Add(route);
                        continue;
                    }

            return routes;
        }

        private static bool RouteAllowed(Route route, TravelConditions conditions)
        {
            if (route == null || !route.Active || !route.Resolved)
                return false;

            if (conditions == null)
                return true;

            return PathManager.TagsAllowed(route.Tags, conditions.RequiredTags, conditions.ExcludedTags);
        }

        public class RouteClosestPoint
        {
            public Route Route;
            public Vector3D Position;
            public double Distance;
            public int CoordinateIndex;
        }

        public static RouteClosestPoint GetClosestRouteCoordinate(Vector3D position, TravelConditions conditions = null, HashSet<Node> reachableNodes = null)
        {
            RouteClosestPoint closest = null;
            double closestDistance = double.MaxValue;

            foreach (Route route in Routes.Values)
            {
                if (conditions != null && !conditions.CanNavigateFlyingRoutes && route.RequiresFlying)
                    continue;

                if (!RouteAllowed(route, conditions))
                    continue;

                if (reachableNodes != null && !LeadsToAny(route, reachableNodes))
                    continue;

                for (int i = 0; i < route.Coordinates.Count; i++)
                {
                    double distance = route.GetNavigationDistance(position, i);

                    if (distance >= closestDistance)
                        continue;

                    closestDistance = distance;

                    closest = new RouteClosestPoint()
                    {
                        Route = route,
                        Position = route.Coordinates[i],
                        CoordinateIndex = i,
                        Distance = distance
                    };
                }
            }

            return closest;
        }

        private static bool LeadsToAny(Route route, HashSet<Node> nodes)
        {
            if (route.StartNode == null || route.EndNode == null)
                return false;

            return nodes.Contains(route.EndNode) || (route.Bidirectional && nodes.Contains(route.StartNode));
        }

        public static void RemoveRoute(string routeId)
        {
            Route route = GetRoute(routeId);

            if (route == null)
                return;

            if (route.StartNode != null)
                route.StartNode.RemoveRoute(route.RouteId, false);

            if (route.EndNode != null)
                route.EndNode.RemoveRoute(route.RouteId, true);

            Routes.Remove(route.RouteId);
        }

        public static void UpdateVisualization(PlayerEntity player)
        {
            var routeNavDataContainer = player.ProgressionData.RouteNavVisualization;

            foreach (var route in routeNavDataContainer.Routes.Values)
                foreach (var gps in route)
                    MyVisualScriptLogicProvider.RemoveGPS(gps, player.Player.IdentityId);

            routeNavDataContainer.Routes.Clear();

            if (!routeNavDataContainer.RouteNavRoutesVisualized)
                return;

            foreach (var route in Routes.Values)
                route.UpdateVisualization(player);

            DebugVisualizationManager.SendSignal(SignalMode.RouteNavigation, true, player);
        }

        public static string SerializeToXml(string id = null)
        {
            RoutesDefinition definition = new RoutesDefinition();

            foreach (Route route in Routes.Values)
            {
                if (id != null && !route.RouteId.Equals(id))
                    continue;

                RouteDefinition routeDefinition = new RouteDefinition()
                {
                    RouteId = route.RouteId,
                    Active = route.Active,
                    Type = route.RouteType,
                    Bidirectional = route.Bidirectional,
                    RequiresFlying = route.RequiresFlying,
                    LaneOffset = route.LaneOffset,
                    LaneRotation = route.LaneRotation,
                    RouteCoordinateTolerance = route.RouteCoordinateTolerance,
                    PlanetName = route.PlanetName,
                    Tags = route.Tags.ToList()
                };

                foreach (var coordinate in route.PlanetRelativeCoordinates)
                {
                    routeDefinition.PlanetRelativeCoordinates.Add(new PlanetRelativeCoordinateDefinition()
                    {
                        X = coordinate.Direction.X,
                        Y = coordinate.Direction.Y,
                        Z = coordinate.Direction.Z,
                        Height = coordinate.Height
                    });
                }

                foreach (var coordinate in route.WorldCoordinates)
                {
                    routeDefinition.WorldCoordinates.Add(new WorldCoordinateDefinition()
                    {
                        X = coordinate.X,
                        Y = coordinate.Y,
                        Z = coordinate.Z
                    });
                }

                definition.Routes.Add(routeDefinition);
            }

            return MyAPIGateway.Utilities.SerializeToXML(definition);
        }
    }
}
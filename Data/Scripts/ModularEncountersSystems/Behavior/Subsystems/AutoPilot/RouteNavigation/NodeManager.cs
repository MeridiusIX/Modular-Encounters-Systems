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
    public static class NodeManager
    {
        public static Dictionary<string, Node> Nodes = new Dictionary<string, Node>();

        public static void LoadNodes()
        {
            Nodes.Clear();

            string name = "Nodes";
            string path = $"Data\\RouteNavigation\\{name}.xml";

            foreach (var mod in MyAPIGateway.Session.Mods)
            {
                if (!MyAPIGateway.Utilities.FileExistsInModLocation(path, mod))
                    continue;

                NodesDefinition definition = null;

                try
                {
                    using (var reader = MyAPIGateway.Utilities.ReadFileInModLocation(path, mod))
                    {
                        string contents = reader.ReadToEnd();
                        definition = MyAPIGateway.Utilities.SerializeFromXML<NodesDefinition>(contents);
                    }
                }
                catch (Exception exc)
                {
                    SpawnLogger.Write($"Could not deserialize '{name}.xml' in mod '{mod}'.", SpawnerDebugEnum.Error, true);
                    SpawnLogger.Write(exc.ToString(), SpawnerDebugEnum.Error, true);
                    continue;
                }

                if (definition == null || definition.Nodes == null)
                    continue;

                foreach (var nodeDefinition in definition.Nodes)
                {
                    if (nodeDefinition == null || string.IsNullOrWhiteSpace(nodeDefinition.NodeId))
                    {
                        SpawnLogger.Write($"Skipping node with missing or invalid ID in file '{name}.xml' of mod '{mod}'.", SpawnerDebugEnum.Pathing);
                        continue;
                    }

                    if (Nodes.ContainsKey(nodeDefinition.NodeId))
                        SpawnLogger.Write($"Duplicate Node ID '{nodeDefinition.NodeId}' found in mod '{mod}'. Overriding the previously loaded definition.", SpawnerDebugEnum.Pathing);

                    try
                    {
                        Node node = new Node(nodeDefinition);
                        Nodes[node.NodeId] = node;
                    }
                    catch (Exception exc)
                    {
                        SpawnLogger.Write($"Could not create node '{nodeDefinition.NodeId}' from file '{name}.xml' in mod '{mod}'.", SpawnerDebugEnum.Error, true);
                        SpawnLogger.Write(exc.ToString(), SpawnerDebugEnum.Error, true);
                    }
                }
            }
        }

        public static List<bool> ResolveAllNodePositions()
        {
            List<bool> results = new List<bool>();

            foreach (var n in Nodes)
                results.Add(n.Value.CalculatePosition());

            return results;
        }

        public static List<bool> ResolveAllNodeRouteReferences()
        {
            List<bool> results = new List<bool>();

            foreach (var n in Nodes)
                results.AddRange(n.Value.ResolveRoutes());

            return results;
        }

        public static Node GetNode(string nodeId)
        {
            Node node = null;

            if (string.IsNullOrWhiteSpace(nodeId))
                return null;

            if (Nodes.TryGetValue(nodeId, out node))
                return node;

            return null;
        }

        public static List<Node> GetNodesByTags(List<string> tags)
        {
            List<Node> nodes = new List<Node>();

            foreach (var node in Nodes.Values)
                foreach (var tag in tags)
                    if (node.Tags.Contains(tag))
                    {
                        nodes.Add(node);
                        continue;
                    }

            return nodes;
        }

        private static bool NodeAllowed(Node node, TravelConditions conditions)
        {
            if (node == null || !node.Active || !node.Resolved)
                return false;

            if (conditions == null)
                return true;

            return PathManager.TagsAllowed(node.Tags, conditions.RequiredTags, conditions.ExcludedTags);
        }

        public static Node GetClosestNode(Vector3D position, TravelConditions conditions = null, HashSet<Node> reachableNodes = null)
        {
            Node closestNode = null;
            double closestDistance = double.MaxValue;

            foreach (var n in Nodes.Values)
            {
                if (!n.Active)
                    continue;

                if (!NodeAllowed(n, conditions))
                    continue;

                if (reachableNodes != null && !reachableNodes.Contains(n))
                    continue;

                double distance = n.GetNavigationDistance(position);

                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closestNode = n;
                }
            }

            return closestNode;
        }

        public static List<Node> GetNodesWithConditions(TravelConditions conditions)
        {
            List<Node> nodes = new List<Node>();

            foreach (var n in Nodes.Values)
            {
                if (!NodeAllowed(n, conditions))
                    continue;

                nodes.Add(n);
            }

            return nodes;
        }

        public static void RemoveNode(string nodeId)
        {
            Node node = GetNode(nodeId);

            if (node == null)
                return;

            node.ClearRoutes(true);
            node.ClearRoutes(false);

            Nodes.Remove(node.NodeId);
        }

        public static void UpdateVisualization(PlayerEntity player)
        {
            var routeNavDataContainer = player.ProgressionData.RouteNavVisualization;

            foreach (var gps in routeNavDataContainer.Nodes.Values)
                MyVisualScriptLogicProvider.RemoveGPS(gps, player.Player.IdentityId);

            routeNavDataContainer.Nodes.Clear();

            if (!routeNavDataContainer.RouteNavNodesVisualized)
                return;

            foreach (var node in Nodes.Values)
                node.UpdateVisualization(player);

            DebugVisualizationManager.SendSignal(SignalMode.RouteNavigation, true, player);
        }

        public static string SerializeToXml(string id = null)
        {
            NodesDefinition definition = new NodesDefinition();

            foreach (Node node in Nodes.Values)
            {
                if (id != null && !node.NodeId.Equals(id))
                    continue;

                NodeDefinition nodeDefinition = new NodeDefinition()
                {
                    NodeId = node.NodeId,
                    Active = node.Active,
                    Radius = node.Radius,
                    NodeReservationDistance = node.NodeReservationDistance,
                    PlanetName = node.PlanetName,
                    Height = node.Height,
                    IncomingRoutes = node.IncomingRoutes.Select(route => route.RouteId).ToList(),
                    OutgoingRoutes = node.OutgoingRoutes.Select(route => route.RouteId).ToList(),
                    Tags = node.Tags.ToList()
                };

                if (node.PlanetRelative)
                {
                    nodeDefinition.Direction = new DirectionDefinition()
                    {
                        X = node.Direction.X,
                        Y = node.Direction.Y,
                        Z = node.Direction.Z
                    };
                }
                else
                {
                    nodeDefinition.WorldCoordinate = new WorldCoordinateDefinition()
                    {
                        X = node.WorldCoordinate.X,
                        Y = node.WorldCoordinate.Y,
                        Z = node.WorldCoordinate.Z
                    };
                }

                definition.Nodes.Add(nodeDefinition);
            }

            return MyAPIGateway.Utilities.SerializeToXML(definition);
        }
    }
}
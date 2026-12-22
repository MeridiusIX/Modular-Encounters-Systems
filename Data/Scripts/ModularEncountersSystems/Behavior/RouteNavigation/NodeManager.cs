using System;
using System.Collections.Generic;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.Logging;
using Sandbox.ModAPI;

namespace ModularEncountersSystems.Behavior
{
    public static class NodeManager
    {
        public static Dictionary<string, Node> Nodes = new Dictionary<string, Node>();

        public static void LoadNodes()
        {
            Nodes.Clear();

            string name = "Nodes";
            string path = $"Data\\Routes\\{name}.xml";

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
                    SpawnLogger.Write($"Could not deserialize '{name}.xml' in mod '{mod}'.", SpawnerDebugEnum.Error);
                    SpawnLogger.Write(exc.ToString(), SpawnerDebugEnum.Error);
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
                        Nodes.Add(node.NodeId, node);
                    }
                    catch (Exception exc)
                    {
                        SpawnLogger.Write($"Could not create node '{nodeDefinition.NodeId}' from file '{name}.xml' in mod '{mod}'.", SpawnerDebugEnum.Error);
                        SpawnLogger.Write(exc.ToString(), SpawnerDebugEnum.Error);
                    }
                }
            }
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

        public static List<Node> GetNodesWithTags(List<string> requiredTags, List<string> excludedTags)
        {
            List<Node> nodes = new List<Node>();

            foreach (var n in Nodes)
            {
                if (!PathManager.TagsAllowed(n.Value.Tags, requiredTags, excludedTags))
                    continue;

                nodes.Add(n.Value);
            }

            return nodes;
        }
    }
}
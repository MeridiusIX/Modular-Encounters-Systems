
using System;
using System.Linq;
using System.Text;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Sync;
using Sandbox.Game.Entities;

namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
{
    public class RouteNavigationSystem
    {
        public static bool Initialized { get; private set; }

        public enum ModeType
        {
            None,
            Overview,
            Create,
            Edit,
            Delete,
            Export,
            Reset,
            Diagnose,
            Visualize,
        }
        public RouteNavigationSystem()
        {
            Init();
        }

        public static void Init()
        {
            Initialized = false;

            PathManager.Reset();

            NodeManager.LoadNodes();
            RouteManager.LoadRoutes();

            RouteManager.ResolveNodeReferences();
            NodeManager.ResolveAllNodeRouteReferences();

            RouteManager.ResolveAllRouteCoordinates();
            NodeManager.ResolveAllNodePositions();

            RouteManager.CalculateRouteCosts();

            Initialized = true;
        }

        public static bool IsChatCommand(string message)
        {
            return message.StartsWith("/MES.RNAV.", StringComparison.OrdinalIgnoreCase);
        }

        public static void ProcessChatCommand(ChatMessage msg, string[] array)
        {
            ModeType mode = ModeType.None;

            if (array.Length < 3)
                mode = ModeType.Overview;
            else
                Enum.TryParse(array[2], true, out mode);

            if (mode == ModeType.None)
            {
                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = "Invalid command";
                return;
            }

            switch (mode)
            {
                case ModeType.Overview:
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Route Navigation network overview copied to clipboard.";
                    msg.ClipboardPayload = GetRouteNavigationSystemOverview();
                    break;

                case ModeType.Create:
                    ProcessCreateCommand(msg, array);
                    break;

                case ModeType.Delete:
                    ProcessDeleteCommand(msg, array);
                    break;

                case ModeType.Export:
                    ProcessExportCommand(msg, array);
                    break;

                case ModeType.Reset:
                    ProcessResetCommand(msg, array);
                    break;
            }

        }

        public static string GetRouteNavigationSystemOverview()
        {
            var sb = new StringBuilder();

            var nodes = NodeManager.Nodes;
            var routes = RouteManager.Routes;

            sb.Append("::: Route Navigation System :::").AppendLine();
            sb.Append(Initialized ? "- Initialized:                true" : "!!!!! NOT INITIALIZED !!!!!").AppendLine();
            sb.Append("- Total Node Count:           ").Append(nodes.Count).AppendLine();
            sb.Append("- Total Route Count:          ").Append(routes.Count).AppendLine();
            sb.Append("- Total Cached Path Count:    ").Append(nodes.Sum(x => x.Value.Destinations.Count)).AppendLine();
            sb.Append("- Current Graph Revision:     ").Append(PathManager.GraphRevision).AppendLine();
            sb.AppendLine();

            sb.Append("::: Nodes :::").AppendLine();
            foreach (var node in nodes.Values)
                node.GetNodeOverview(sb);
            sb.AppendLine();

            sb.Append("::: Routes :::").AppendLine();
            foreach (var route in routes.Values)
                route.GetRouteOverview(sb);
            sb.AppendLine();

            sb.Append("::: Cached Paths :::").AppendLine();
            foreach (var node in nodes.Values)
                foreach (var dest in node.Destinations)
                    foreach (var p in dest.Value)
                        p.Value.GetPathOverview(sb);

            sb.AppendLine();

            return sb.ToString();
        }

        public static void ProcessCreateCommand(ChatMessage msg, string[] array)
        {
            if (array.Length < 4 || string.IsNullOrWhiteSpace(array[3]) || array[3].Equals("Info", StringComparison.OrdinalIgnoreCase))
            {
                ProcessCreateCommandInfo(msg, false);
                return;
            }

            if (array.Length < 5 || string.IsNullOrWhiteSpace(array[4]))
            {
                ProcessCreateCommandInfo(msg);
                return;
            }

            string id = array[4];

            if (array[3].Equals("Node", StringComparison.OrdinalIgnoreCase))
            {
                if (NodeManager.Nodes.ContainsKey(id))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot create node '{id}' - a node with this ID already exists.";
                    return;
                }

                Node node = new Node(id)
                {
                    Position = msg.PlayerPosition,
                };

                var planet = PlanetManager.GetNearestPlanet(msg.PlayerPosition);

                if (planet == null)
                {
                    node.PlanetRelative = false;
                    node.WorldCoordinate = msg.PlayerPosition;
                }
                else
                {
                    node.PlanetRelative = true;
                    node.PlanetName = planet.Planet.Generator.Id.SubtypeName;
                    node.Direction = planet.UpAtPosition(msg.PlayerPosition);
                    node.Height = planet.AltitudeAtPosition(msg.PlayerPosition, true);
                }

                NodeManager.Nodes[node.NodeId] = node;

                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Created node '{node.NodeId}' at player position. {(node.PlanetRelative ? $"(Planet-relative to: {node.PlanetName})" : "(Worldspace-relative)")}";
            }

            else if (array[3].Equals("Route", StringComparison.OrdinalIgnoreCase))
            {
                if (RouteManager.Routes.ContainsKey(id))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot create route '{id}' - a route with this ID already exists.";
                    return;
                }

                Route route = new Route(id);

                var planet = PlanetManager.GetNearestPlanet(msg.PlayerPosition);

                if (planet == null)
                {
                    route.PlanetRelative = false;
                }
                else
                {
                    route.PlanetRelative = true;
                    route.PlanetName = planet.Planet.Generator.Id.SubtypeName;
                }

                RouteManager.Routes[route.RouteId] = route;

                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Created route '{route.RouteId}'. {(route.PlanetRelative ? $"(Planet-relative to: {route.PlanetName})" : "(Worldspace-relative)")}";
            }

            else
            {
                ProcessCreateCommandInfo(msg);
            }
        }

        public static void ProcessCreateCommandInfo(ChatMessage msg, bool error = true)
        {
            msg.Mode = ChatMsgMode.ReturnMessage;
            if (error)
                msg.ReturnMessage = "Error: Invalid input. Usage instructions copied to clipboard.";
            else
                msg.ReturnMessage = "Usage instructions copied to clipboard.";

            var sb = new StringBuilder();

            sb.Append("::: /MES.RNAV.Create Usage Instructions :::").AppendLine();
            sb.Append("Type one of the following commands into chat. Aside from IDs they are not case-sensitive.").AppendLine();

            sb.Append("- /MES.RNAV.Create                      ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Create.Info                 ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Create.Node.[Node ID]       ").Append("Creates a new node at the current player position. If in range of a planet, it will be planet-relative.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Create.Node.Node_01").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Create.Route.[Route ID]     ").Append("Creates a new route. If in range of a planet, it will be planet-relative.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Create.Route.Route_01").AppendLine();
            sb.AppendLine();

            sb.Append("Other Route Navigation Command Info:").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"/MES.RNAV.{e}").AppendLine();

            msg.ClipboardPayload = sb.ToString();
        }

        public static void ProcessDeleteCommand(ChatMessage msg, string[] array)
        {
            if (array.Length < 4 || string.IsNullOrWhiteSpace(array[3]) || array[3].Equals("Info", StringComparison.OrdinalIgnoreCase))
            {
                ProcessDeleteCommandInfo(msg, false);
                return;
            }

            if (array.Length < 5 || string.IsNullOrWhiteSpace(array[4]))
            {
                ProcessDeleteCommandInfo(msg);
                return;
            }

            string id = array[4];

            if (array[3].Equals("Node", StringComparison.OrdinalIgnoreCase))
            {
                if (!NodeManager.Nodes.ContainsKey(id))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot delete node '{id}' - a node with this ID doesn't exist.";
                    return;
                }

                NodeManager.Nodes.Remove(id);

                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Deleted node '{id}'. Important: If node remains in Nodes.xml it will re-appear on load or reset.";
            }

            else if (array[3].Equals("Route", StringComparison.OrdinalIgnoreCase))
            {
                if (!RouteManager.Routes.ContainsKey(id))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot delete route '{id}' - a route with this ID doesn't exist.";
                    return;
                }

                RouteManager.Routes.Remove(id);

                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Deleted route '{id}'. Important: If route remains in Routes.xml it will re-appear on load or reset.";
            }

            else
            {
                ProcessDeleteCommandInfo(msg);
            }
        }

        public static void ProcessDeleteCommandInfo(ChatMessage msg, bool error = true)
        {
            msg.Mode = ChatMsgMode.ReturnMessage;
            if (error)
                msg.ReturnMessage = "Error: Invalid input. Usage instructions copied to clipboard.";
            else
                msg.ReturnMessage = "Usage instructions copied to clipboard.";

            var sb = new StringBuilder();

            sb.Append("::: /MES.RNAV.Delete Usage Instructions :::").AppendLine();
            sb.Append("Type one of the following commands into chat. Aside from IDs they are not case-sensitive.").AppendLine();

            sb.Append("- /MES.RNAV.Delete                      ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Delete.Info                 ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Delete.Node.[Node ID]       ").Append("Deletes the specified node. Important: If node is not also removed from Nodes.xml, it will re-appear on load or reset.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Delete.Node.Node_01").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Delete.Route.[Route ID]     ").Append("Deletes the specified route. Important: If node is not also removed from Nodes.xml, it will re-appear on load or reset.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Delete.Route.Route_01").AppendLine();
            sb.AppendLine();

            sb.Append("Other Route Navigation Command Info:").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"/MES.RNAV.{e}").AppendLine();

            msg.ClipboardPayload = sb.ToString();
        }

        public static void ProcessExportCommand(ChatMessage msg, string[] array)
        {
            if (array.Length < 4 || string.IsNullOrWhiteSpace(array[3]) || array[3].Equals("Info", StringComparison.OrdinalIgnoreCase))
            {
                ProcessExportCommandInfo(msg, false);
                return;
            }

            if (array.Length < 5 || string.IsNullOrWhiteSpace(array[4]))
            {
                ProcessExportCommandInfo(msg);
                return;
            }

            string id = array[4];

            if (array[3].Equals("Node", StringComparison.OrdinalIgnoreCase))
            {
                if (id.Equals("All", StringComparison.OrdinalIgnoreCase))
                {
                    msg.ClipboardPayload = NodeManager.SerializeToXml();
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Exported all {NodeManager.Nodes.Count} nodes to clipboard.";
                    return;
                }

                if (!NodeManager.Nodes.ContainsKey(id))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot export node '{id}' - a node with this ID doesn't exist.";
                    return;
                }

                msg.ClipboardPayload = NodeManager.SerializeToXml(id);
                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Exported node '{id}' to clipboard.";
            }

            else if (array[3].Equals("Route", StringComparison.OrdinalIgnoreCase))
            {
                if (id.Equals("All", StringComparison.OrdinalIgnoreCase))
                {
                    msg.ClipboardPayload = RouteManager.SerializeToXml();
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Exported all {RouteManager.Routes.Count} routes to clipboard.";
                    return;
                }

                if (!RouteManager.Routes.ContainsKey(id))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot export route '{id}' - a route with this ID doesn't exist.";
                    return;
                }

                msg.ClipboardPayload = RouteManager.SerializeToXml(id);
                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Exported route '{id}' to clipboard.";
            }

            else
            {
                ProcessExportCommandInfo(msg);
            }
        }

        public static void ProcessExportCommandInfo(ChatMessage msg, bool error = true)
        {
            msg.Mode = ChatMsgMode.ReturnMessage;
            if (error)
                msg.ReturnMessage = "Error: Invalid input. Usage instructions copied to clipboard.";
            else
                msg.ReturnMessage = "Usage instructions copied to clipboard.";

            var sb = new StringBuilder();

            sb.Append("::: /MES.RNAV.Export Usage Instructions :::").AppendLine();
            sb.Append("Type one of the following commands into chat. Aside from IDs they are not case-sensitive.").AppendLine();

            sb.Append("- /MES.RNAV.Export                      ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Export.Info                 ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Export.Node.All             ").Append("Exports all nodes to the clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Export.Node.[Node ID]       ").Append("Exports the specified node to the clipboard.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Export.Node.Node_01").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Export.Route.All            ").Append("Exports all routes to the clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Export.Route.[Route ID]     ").Append("Exports the specified route to the clipboard.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Export.Route.Route_01").AppendLine();
            sb.AppendLine();

            sb.Append("Other Route Navigation Command Info:").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"/MES.RNAV.{e}").AppendLine();

            msg.ClipboardPayload = sb.ToString();
        }

        public static void ProcessResetCommand(ChatMessage msg, string[] array)
        {
            if (array.Length < 4 || string.IsNullOrWhiteSpace(array[3]) || array[3].Equals("Info", StringComparison.OrdinalIgnoreCase))
            {
                ProcessResetCommandInfo(msg, false);
                return;
            }

            if (array.Length < 5 || string.IsNullOrWhiteSpace(array[4]))
            {
                ProcessResetCommandInfo(msg);
                return;
            }

            string id = array[4];

            if (array[3].Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                Init();

                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Reloading all routes and nodes from XMl files.";
            }

            else
            {
                ProcessResetCommandInfo(msg);
            }
        }

        public static void ProcessResetCommandInfo(ChatMessage msg, bool error = true)
        {
            msg.Mode = ChatMsgMode.ReturnMessage;
            if (error)
                msg.ReturnMessage = "Error: Invalid input. Usage instructions copied to clipboard.";
            else
                msg.ReturnMessage = "Usage instructions copied to clipboard.";

            var sb = new StringBuilder();

            sb.Append("::: /MES.RNAV.Reset Usage Instructions :::").AppendLine();
            sb.Append("Type one of the following commands into chat. Aside from IDs they are not case-sensitive.").AppendLine();

            sb.Append("- /MES.RNAV.Reset                      ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Reset.Info                 ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Reset.All                  ").Append("Reloads all routes and nodes from XML files - all adjustments made while ingame are lost unless exported and then manually added to XML files first.").AppendLine();
            sb.AppendLine();

            sb.Append("Other Route Navigation Command Info:").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"/MES.RNAV.{e}").AppendLine();

            msg.ClipboardPayload = sb.ToString();
        }
    }
}
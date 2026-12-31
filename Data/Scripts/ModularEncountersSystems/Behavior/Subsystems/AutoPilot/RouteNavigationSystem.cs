
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Sync;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRageMath;

namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
{
    public class RouteNavigationSystem
    {
        public static bool Initialized { get; private set; }

        // Traffic Management
        public readonly static bool TravelOnRightSide = true;

        // Visualization
        public readonly static Color NodeColor = new Color(0, 255, 123, 255);
        public readonly static Color NodeColorInactive = new Color(255, 0, 60, 255);
        public readonly static Color RouteColor = new Color(0, 255, 255, 255);
        public readonly static Color RouteColorInactive = new Color(255, 34, 0, 255);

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

            MyAPIGateway.Utilities.InvokeOnGameThread(() => UpdateVisualizations(), StartAt: MyAPIGateway.Session.GameplayFrameCounter + 50);

            Initialized = true;
        }

        public static void UpdateVisualizations()
        {
            foreach (var player in PlayerManager.Players)
            {
                NodeManager.UpdateVisualization(player);
                RouteManager.UpdateVisualization(player);
            }
        }

        public static bool IsChatCommand(string message)
        {
            return message.StartsWith("/MES.Debug.RNAV", StringComparison.OrdinalIgnoreCase);
        }

        public static void ProcessChatCommand(ChatMessage msg, string[] array)
        {
            string[] cappedArray = array.Skip(3).ToArray();
            ModeType mode = ModeType.None;

            if (cappedArray.Length < 1)
                mode = ModeType.Overview;
            else
                Enum.TryParse(cappedArray[0], true, out mode);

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
                    ProcessCreateCommand(msg, cappedArray);
                    break;

                case ModeType.Edit:
                    ProcessEditCommand(msg, cappedArray);
                    break;

                case ModeType.Delete:
                    ProcessDeleteCommand(msg, cappedArray);
                    break;

                case ModeType.Export:
                    ProcessExportCommand(msg, cappedArray);
                    break;

                case ModeType.Reset:
                    ProcessResetCommand(msg, cappedArray);
                    break;

                case ModeType.Diagnose:
                    ProcessDiagnoseCommand(msg, cappedArray);
                    break;

                case ModeType.Visualize:
                    ProcessVisualizeCommand(msg, cappedArray);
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
            sb.Append("- Total Cached Path Count:    ").Append(nodes.Sum(x => x.Value.Destinations.Values.Sum(paths => paths.Count))).AppendLine();
            sb.Append("- Current Graph Revision:     ").Append(PathManager.GraphRevision).AppendLine();
            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Nodes :::").AppendLine();
            foreach (var node in nodes.Values)
                node.GetNodeOverview(sb);
            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Routes :::").AppendLine();
            foreach (var route in routes.Values)
                route.GetRouteOverview(sb);
            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Cached Paths :::").AppendLine();
            foreach (var node in nodes.Values)
                foreach (var dest in node.Destinations)
                    foreach (var p in dest.Value)
                        p.Value.GetPathOverview(sb);

            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Other Route Navigation Command Info :::").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"- /MES.RNAV.{e}").AppendLine();

            return sb.ToString();
        }


        public static void ProcessCreateCommand(ChatMessage msg, string[] array)
        {
            if (array.Length < 2 || string.IsNullOrWhiteSpace(array[1]) || array[1].Equals("Info", StringComparison.OrdinalIgnoreCase))
            {
                ProcessCreateCommandInfo(msg, false);
                return;
            }

            if (array.Length < 3 || string.IsNullOrWhiteSpace(array[2]))
            {
                ProcessCreateCommandInfo(msg);
                return;
            }

            string id = array[2];
            PlayerEntity player = PlayerManager.GetPlayerWithIdentityId(msg.PlayerId);

            if (player == null)
            {
                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Cannot create '{id}' - no active player character found.";
                return;
            }

            if (array[1].Equals("Node", StringComparison.OrdinalIgnoreCase) || array[1].Equals("Nodes", StringComparison.OrdinalIgnoreCase))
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
                planet = planet != null && planet.IsPositionInRange(msg.PlayerPosition) ? planet : null;
                if (planet == null)
                {
                    node.WorldCoordinate = msg.PlayerPosition;
                }
                else
                {
                    node.PlanetName = planet.Planet.Generator.Id.SubtypeName;
                    node.Direction = planet.UpAtPosition(msg.PlayerPosition);
                    node.Height = planet.AltitudeAtPosition(msg.PlayerPosition, true);
                    node.SurfacePosition = planet.SurfaceCoordsAtPosition(planet.Center() + node.Direction);
                }

                NodeManager.Nodes[node.NodeId] = node;
                node.UpdateVisualization(player);

                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Created node '{node.NodeId}' at player position. {(node.PlanetRelative ? $"(Planet-relative to: {node.PlanetName})" : "(Worldspace-relative)")}";
            }

            else if (array[1].Equals("Route", StringComparison.OrdinalIgnoreCase) || array[1].Equals("Routes", StringComparison.OrdinalIgnoreCase))
            {
                if (RouteManager.Routes.ContainsKey(id))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot create route '{id}' - a route with this ID already exists.";
                    return;
                }

                Route route = new Route(id);

                var planet = PlanetManager.GetNearestPlanet(msg.PlayerPosition);
                planet = planet != null && planet.IsPositionInRange(msg.PlayerPosition) ? planet : null;
                if (planet != null)
                    route.PlanetName = planet.Planet.Generator.Id.SubtypeName;

                RouteManager.Routes[route.RouteId] = route;
                route.UpdateVisualization(player);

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
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Create                      ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Create.Info                 ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Create.Node.[Node ID]       ").Append("Creates a new node at the current player position. If in range of a planet, it will be planet-relative.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Create.Node.Node_01").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Create.Route.[Route ID]     ").Append("Creates a new route. If in range of a planet, it will be planet-relative.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Create.Route.Route_01").AppendLine();
            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Other Route Navigation Command Info :::").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"- /MES.RNAV.{e}").AppendLine();

            msg.ClipboardPayload = sb.ToString();
        }


        public static void ProcessEditCommand(ChatMessage msg, string[] array)
        {
            if (array.Length < 2 || string.IsNullOrWhiteSpace(array[1]) || array[1].Equals("Info", StringComparison.OrdinalIgnoreCase))
            {
                ProcessEditCommandInfo(msg, false);
                return;
            }

            if (array.Length < 5 || string.IsNullOrWhiteSpace(array[4]))
            {
                ProcessEditCommandInfo(msg);
                return;
            }

            string id = array[2];
            string variable = array[3];
            string valueText = array[4];

            if (array[1].Equals("Node", StringComparison.OrdinalIgnoreCase) || array[1].Equals("Nodes", StringComparison.OrdinalIgnoreCase))
            {
                if (!NodeManager.Nodes.ContainsKey(id))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot edit node '{id}' - a node with this ID doesn't exist.";
                    return;
                }

                var node = NodeManager.Nodes[id];

                // Set Active
                if (variable.Equals("Active", StringComparison.OrdinalIgnoreCase))
                {
                    bool value;
                    if (!bool.TryParse(valueText, out value))
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value.";
                        return;
                    }

                    node.Active = value;

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in node '{node.NodeId}' to '{valueText}'.";
                    return;
                }

                // Set PlanetRelative
                else if (variable.Equals("PlanetRelative", StringComparison.OrdinalIgnoreCase))
                {
                    bool value;
                    if (!bool.TryParse(valueText, out value))
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value.";
                        return;
                    }

                    if (node.PlanetRelative && !value)
                    {
                        node.ConvertToWorldspace();
                    }
                    else if (!node.PlanetRelative && value)
                    {
                        var planet = PlanetManager.GetNearestPlanet(node.Position);
                        planet = planet != null && planet.IsPositionInRange(node.Position) ? planet : null;
                        if (planet == null)
                        {
                            msg.Mode = ChatMsgMode.ReturnMessage;
                            msg.ReturnMessage = $"Could not make node '{node.NodeId}' planet-relative because it is not near any planet.";
                            return;
                        }
                        else
                        {
                            node.ConvertToPlanetRelative();
                        }
                    }
                    else
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Node '{node.NodeId}' is already {(node.PlanetRelative ? "planet-relative" : "worldspace-relative")}.";
                        return;
                    }

                    node.RecalculateConnectedRouteCosts();

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in node '{node.NodeId}' to '{valueText}'.{(node.PlanetRelative ? $" (Planet: {node.PlanetName})" : "")}";
                    return;
                }

                // Set Radius
                else if (variable.Equals("Radius", StringComparison.OrdinalIgnoreCase))
                {
                    int value;
                    if (!int.TryParse(valueText, out value) || value < 0)
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value. Must be 0 or higher.";
                        return;
                    }

                    node.Radius = value;
                    node.ClearConnectedLanes();

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in node '{node.NodeId}' to '{valueText}'.";
                    return;
                }

                // Set NodeReservationDistance
                else if (variable.Equals("NodeReservationDistance", StringComparison.OrdinalIgnoreCase))
                {
                    int value;
                    if (!int.TryParse(valueText, out value) || value < 0)
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value. Must be 0 or higher.";
                        return;
                    }

                    node.NodeReservationDistance = value;
                    node.ClearConnectedLanes(); // Lanes do not affect route costs or paths

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in node '{node.NodeId}' to '{valueText}'.";
                    return;
                }

                // Set Tags
                else if (variable.Equals("Tags", StringComparison.OrdinalIgnoreCase))
                {
                    if (valueText.Equals("Clear", StringComparison.OrdinalIgnoreCase))
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Clearing all {node.Tags.Count()} tags saved to node '{node.NodeId}'.";
                        node.ClearTags();
                        return;
                    }

                    else if (valueText.Equals("Add", StringComparison.OrdinalIgnoreCase))
                    {
                        if (array.Length < 6 || string.IsNullOrWhiteSpace(array[5]))
                        {
                            ProcessEditCommandInfo(msg);
                            return;
                        }

                        var tags = array[5].Split(',')
                            .Select(t => t.Trim())
                            .Where(t => !string.IsNullOrWhiteSpace(t))
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToList();
                        foreach (var t in tags)
                            node.AddTag(t.Trim());

                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Added {tags.Count()} tags to node '{node.NodeId}'.";
                        return;
                    }

                    else if (valueText.Equals("Remove", StringComparison.OrdinalIgnoreCase))
                    {
                        if (array.Length < 6 || string.IsNullOrWhiteSpace(array[5]))
                        {
                            ProcessEditCommandInfo(msg);
                            return;
                        }

                        var tags = array[5].Split(',')
                            .Select(t => t.Trim())
                            .Where(t => !string.IsNullOrWhiteSpace(t))
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToList();
                        foreach (var t in tags)
                            node.RemoveTag(t.Trim());

                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Removed {tags.Count()} tags from node '{node.NodeId}'.";
                        return;
                    }
                }

                // Set Position
                else if (variable.Equals("Position", StringComparison.OrdinalIgnoreCase))
                {
                    if (!valueText.Equals("Set", StringComparison.OrdinalIgnoreCase))
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value.";
                        return;
                    }

                    if (node.PlanetRelative)
                    {
                        var planet = PlanetManager.GetPlanetWithName(node.PlanetName);
                        planet = planet != null && planet.IsPositionInRange(msg.PlayerPosition) ? planet : null;
                        if (planet == null)
                        {
                            msg.Mode = ChatMsgMode.ReturnMessage;
                            msg.ReturnMessage = $"Node '{node.NodeId}' is planet-relative but planet '{node.PlanetName}' cannot be found.";
                            return;
                        }
                    }

                    node.SetPosition(msg.PlayerPosition);

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in node '{node.NodeId}' to '{valueText}'.";
                    return;
                }

                // Set Routes
                else if (variable.Equals("Routes", StringComparison.OrdinalIgnoreCase) || variable.Equals("Routes", StringComparison.OrdinalIgnoreCase))
                {
                    if (valueText.Equals("Clear", StringComparison.OrdinalIgnoreCase))
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Clearing all route connections saved to node '{node.NodeId}'.";
                        node.ClearRoutes(true);
                        node.ClearRoutes(false);
                        return;
                    }

                    else if (valueText.Equals("Add", StringComparison.OrdinalIgnoreCase))
                    {
                        if (array.Length < 6 || string.IsNullOrWhiteSpace(array[5]))
                        {
                            ProcessEditCommandInfo(msg);
                            return;
                        }

                        Route route = RouteManager.GetRoute(array[5]);
                        if (route == null)
                        {
                            msg.Mode = ChatMsgMode.ReturnMessage;
                            msg.ReturnMessage = $"Route '{array[5]}' does not exist. Cannot be assigned to node.";
                            return;
                        }

                        if (!route.ConnectToClosestAvailableEndpoint(node))
                        {
                            msg.Mode = ChatMsgMode.ReturnMessage;
                            msg.ReturnMessage = $"Could not connect node '{node.NodeId}' to route '{route.RouteId}'.";
                            return;
                        }

                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Connected node '{node.NodeId}' to closest available endpoint of route '{route.RouteId}'.";
                        return;
                    }

                    else if (valueText.Equals("Remove", StringComparison.OrdinalIgnoreCase))
                    {
                        if (array.Length < 6 || string.IsNullOrWhiteSpace(array[5]))
                        {
                            ProcessEditCommandInfo(msg);
                            return;
                        }

                        Route route = RouteManager.GetRoute(array[5]);
                        if (route == null)
                        {
                            msg.Mode = ChatMsgMode.ReturnMessage;
                            msg.ReturnMessage = $"Route '{array[5]}' does not exist. Cannot be disconnected from node.";
                            return;
                        }

                        node.RemoveRoute(route.RouteId, true);
                        node.RemoveRoute(route.RouteId, false);

                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Disconnected node '{node.NodeId}' from route '{route.RouteId}'.";
                        return;
                    }

                    else
                    {
                        ProcessEditCommandInfo(msg);
                        return;
                    }
                }

                else
                {
                    ProcessEditCommandInfo(msg);
                    return;
                }
            }

            else if (array[1].Equals("Route", StringComparison.OrdinalIgnoreCase) || array[1].Equals("Routes", StringComparison.OrdinalIgnoreCase))
            {
                if (!RouteManager.Routes.ContainsKey(id))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot edit route '{id}' - a route with this ID doesn't exist.";
                    return;
                }

                var route = RouteManager.Routes[id];

                // Set Active
                if (variable.Equals("Active", StringComparison.OrdinalIgnoreCase))
                {
                    bool value;
                    if (!bool.TryParse(valueText, out value))
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value.";
                        return;
                    }

                    route.Active = value;

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in route '{route.RouteId}' to '{valueText}'.";
                    return;
                }

                // Set PlanetRelative
                else if (variable.Equals("PlanetRelative", StringComparison.OrdinalIgnoreCase))
                {
                    bool value;
                    if (!bool.TryParse(valueText, out value))
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value.";
                        return;
                    }

                    if (route.Coordinates.Count < 1)
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot change a route's PlanetRelative setting if the route has no Coordinates.";
                        return;
                    }

                    if (route.PlanetRelative && !value)
                    {
                        route.PlanetName = "";
                        route.WorldCoordinates.Clear();
                        route.PlanetRelativeCoordinates.Clear();
                        route.SurfaceCoordinates.Clear();
                        for (int i = 0; i < route.Coordinates.Count; i++)
                            route.WorldCoordinates.Add(route.Coordinates[i]);
                    }
                    else if (!route.PlanetRelative && value)
                    {
                        var planet = PlanetManager.GetNearestPlanet(route.Coordinates[0]);
                        planet = planet != null && planet.IsPositionInRange(route.Coordinates[0]) ? planet : null;
                        if (planet == null)
                        {
                            msg.Mode = ChatMsgMode.ReturnMessage;
                            msg.ReturnMessage = $"Could not make route '{route.RouteId}' planet-relative because it is not near any planet.";
                            return;
                        }
                        else
                        {
                            route.PlanetName = planet.Planet.Generator.Id.SubtypeName;
                            route.WorldCoordinates.Clear();
                            route.PlanetRelativeCoordinates.Clear();
                            route.SurfaceCoordinates.Clear();
                            for (int i = 0; i < route.Coordinates.Count; i++)
                            {
                                var direction = planet.UpAtPosition(route.Coordinates[i]);
                                route.PlanetRelativeCoordinates.Add(new PlanetRelativeCoordinate()
                                {
                                    Direction = direction,
                                    Height = planet.AltitudeAtPosition(route.Coordinates[i], true),
                                });
                                route.SurfaceCoordinates.Add(planet.SurfaceCoordsAtPosition(planet.Center() + direction));
                            }
                        }
                    }

                    route.CalculateCost();

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in route '{route.RouteId}' to '{valueText}'.{(route.PlanetRelative ? $" (Planet: {route.PlanetName})" : "")}";
                    return;
                }

                // Set Bidirectional
                else if (variable.Equals("Bidirectional", StringComparison.OrdinalIgnoreCase))
                {
                    bool value;
                    if (!bool.TryParse(valueText, out value))
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value.";
                        return;
                    }

                    route.Bidirectional = value;
                    route.CalculateCost(); // Also invalidates cached paths

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in route '{route.RouteId}' to '{valueText}'.";
                    return;
                }

                // Set RequiresFlying
                else if (variable.Equals("RequiresFlying", StringComparison.OrdinalIgnoreCase))
                {
                    bool value;
                    if (!bool.TryParse(valueText, out value))
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value.";
                        return;
                    }

                    route.RequiresFlying = value;
                    route.CalculateCost(); // Also invalidates cached paths

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in route '{route.RouteId}' to '{valueText}'.";
                    return;
                }

                // Set LaneOffset
                else if (variable.Equals("LaneOffset", StringComparison.OrdinalIgnoreCase))
                {
                    int value;
                    if (!int.TryParse(valueText, out value) || value < 0)
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value. Must be 0 or higher.";
                        return;
                    }

                    route.LaneOffset = value;
                    route.ClearLanes();

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in route '{route.RouteId}' to '{valueText}'.";
                    return;
                }

                // Set RouteCoordinateTolerance
                else if (variable.Equals("RouteCoordinateTolerance", StringComparison.OrdinalIgnoreCase))
                {
                    int value;
                    if (!int.TryParse(valueText, out value) || value < 0)
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value. Must be 0 or higher.";
                        return;
                    }

                    route.RouteCoordinateTolerance = value;

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in route '{route.RouteId}' to '{valueText}'.";
                    return;
                }

                // Set LaneRotation
                else if (variable.Equals("LaneRotation", StringComparison.OrdinalIgnoreCase))
                {
                    int value;
                    if (!int.TryParse(valueText, out value) || value < 0 || value > 360)
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Cannot resolve '{variable} = {valueText}' to a valid value. Must be between 0 and 360.";
                        return;
                    }

                    route.LaneRotation = value;
                    route.ClearLanes();

                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Changed value of variable '{variable}' in route '{route.RouteId}' to '{valueText}'.{(route.PlanetRelative ? " It has no effect while the route is planet-relative." : "")}";
                    return;
                }

                // Set Tags
                else if (variable.Equals("Tags", StringComparison.OrdinalIgnoreCase))
                {
                    if (valueText.Equals("Clear", StringComparison.OrdinalIgnoreCase))
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Clearing all {route.Tags.Count()} tags saved to route '{route.RouteId}'.";
                        route.ClearTags();
                        return;
                    }

                    else if (valueText.Equals("Add", StringComparison.OrdinalIgnoreCase))
                    {
                        if (array.Length < 6 || string.IsNullOrWhiteSpace(array[5]))
                        {
                            ProcessEditCommandInfo(msg);
                            return;
                        }

                        var tags = array[5].Split(',')
                            .Select(t => t.Trim())
                            .Where(t => !string.IsNullOrWhiteSpace(t))
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToList();
                        foreach (var t in tags)
                            route.AddTag(t.Trim());

                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Added {tags.Count()} tags to route '{route.RouteId}'.";
                        return;
                    }

                    else if (valueText.Equals("Remove", StringComparison.OrdinalIgnoreCase))
                    {
                        if (array.Length < 6 || string.IsNullOrWhiteSpace(array[5]))
                        {
                            ProcessEditCommandInfo(msg);
                            return;
                        }

                        var tags = array[5].Split(',')
                            .Select(t => t.Trim())
                            .Where(t => !string.IsNullOrWhiteSpace(t))
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToList();
                        foreach (var t in tags)
                            route.RemoveTag(t.Trim());

                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Removed {tags.Count()} tags from route '{route.RouteId}'.";
                        return;
                    }
                }

                // Set Coordinates
                else if (variable.Equals("Coordinates", StringComparison.OrdinalIgnoreCase) || variable.Equals("Coords", StringComparison.OrdinalIgnoreCase))
                {
                    if (valueText.Equals("Clear", StringComparison.OrdinalIgnoreCase))
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Clearing all {route.Coordinates.Count} Coordinates saved to route '{route.RouteId}'.";

                        route.ClearAllCoordinates();
                        return;
                    }

                    PlayerEntity player = PlayerManager.GetPlayerWithIdentityId(msg.PlayerId);
                    int index = -1;
                    bool append = valueText.Equals("Next", StringComparison.OrdinalIgnoreCase) || valueText.Equals("N", StringComparison.OrdinalIgnoreCase);

                    bool succeeded = int.TryParse(valueText, out index);
                    if (append)
                        index = route.Coordinates.Count;
                    else if (succeeded && index == route.Coordinates.Count)
                        append = true;
                    else if (!succeeded || index < 0 || index >= route.Coordinates.Count)
                    {
                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Index '{valueText}' is not valid. Must be between 0 and {route.Coordinates.Count - 1}.";
                        return;
                    }

                    if (array.Length < 6 || string.IsNullOrWhiteSpace(array[5]))
                    {
                        ProcessEditCommandInfo(msg);
                        return;
                    }

                    string operation = array[5];
                    if (operation.Equals("Set", StringComparison.OrdinalIgnoreCase))
                    {
                        if (player == null)
                        {
                            msg.Mode = ChatMsgMode.ReturnMessage;
                            msg.ReturnMessage = "Cannot set coordinate - no active player character found.";
                            return;
                        }

                        if (route.PlanetRelative)
                        {
                            var planet = PlanetManager.GetPlanetWithName(route.PlanetName);
                            planet = planet != null && planet.IsPositionInRange(msg.PlayerPosition) ? planet : null;
                            if (planet == null)
                            {
                                msg.Mode = ChatMsgMode.ReturnMessage;
                                msg.ReturnMessage = $"Route '{route.RouteId}' is planet-relative but planet '{route.PlanetName}' cannot be found.";
                                return;
                            }
                        }

                        if (append)
                            route.AppendCoordinate(msg.PlayerPosition);
                        else
                            route.SetCoordinateAtIndex(index, msg.PlayerPosition);

                        route.UpdateVisualization(player);

                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Changed coordinate at index {index} of route '{route.RouteId}' to player position.";
                        return;
                    }

                    else if (operation.Equals("Clear", StringComparison.OrdinalIgnoreCase))
                    {
                        if (index != route.Coordinates.Count - 1)
                        {
                            msg.Mode = ChatMsgMode.ReturnMessage;
                            msg.ReturnMessage = $"Cannot clear anything but the highest index coordinate ({route.Coordinates.Count - 1}).";
                            return;
                        }

                        route.RemoveLastCoordinate();

                        msg.Mode = ChatMsgMode.ReturnMessage;
                        msg.ReturnMessage = $"Removed coordinate at index {index} of route '{route.RouteId}'.";
                        return;
                    }

                    else
                    {
                        ProcessEditCommandInfo(msg);
                        return;
                    }
                }

                else
                {
                    ProcessEditCommandInfo(msg);
                    return;
                }
            }

            else
            {
                ProcessEditCommandInfo(msg);
                return;
            }
        }

        public static void ProcessEditCommandInfo(ChatMessage msg, bool error = true)
        {
            msg.Mode = ChatMsgMode.ReturnMessage;
            if (error)
                msg.ReturnMessage = "Error: Invalid input. Usage instructions copied to clipboard.";
            else
                msg.ReturnMessage = "Usage instructions copied to clipboard.";

            var sb = new StringBuilder();

            sb.Append("::: /MES.RNAV.Edit Usage Instructions :::").AppendLine();
            sb.Append("Type one of the following commands into chat. Aside from IDs they are not case-sensitive.").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit                                                 ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Info                                            ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Nodes :::").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Node.[Node ID].Active.[Value]                   ").Append("Sets the the Active state of the node. Encounters cannot path through inactive nodes.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.Active.false").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Node.[Node ID].PlanetRelative.[Value]           ").Append("Sets the node to be relative to the closest planet (true) or relative to the worldspace (false).").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.PlanetRelative.false").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Node.[Node ID].Radius.[Value]                   ").Append("Sets the radius of the node in meters. The WaypointTolerance of an encounter is added to it to determine when the node counts as reached.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.Radius.20").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Node.[Node ID].NodeReservationDistance.[Value]  ").Append("Sets the distance in meters from the radius of a node at which encounters wait until the node is free.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.NodeReservationDistance.100").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Node.[Node ID].Tags.Clear                       ").Append("Removes all tags from the node.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.Tags.Clear").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Node.[Node ID].Tags.Add.[Tag1,Tag2,...]         ").Append("Adds the specified tag(s) to the node.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.Tags.Add.hidden").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.Tags.Add.hidden,pirate").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Node.[Node ID].Tags.Remove.[Tag1,Tag2,...]      ").Append("Removes the specified tag(s) from the node.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.Tags.Remove.hidden").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.Tags.Remove.hidden,pirate").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Node.[Node ID].Position.Set                     ").Append("Updates the position of the node to be on the current location of the player.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.Position.Set").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Node.[Node ID].Routes.Clear                     ").Append("Clears all routes connected to the specified node.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.Routes.Clear").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Node.[Node ID].Routes.Add.[Route ID]            ").Append("Connects the closest available endpoint of the specified route to the specified node.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.Routes.Add.Route_01").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Node.[Node ID].Routes.Remove.[Route ID]         ").Append("Disconnects the specified route from the specified node.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Node.Node_01.Routes.Remove.Route_01").AppendLine();
            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Routes :::").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].Active.[Value]                 ").Append("Sets the the Active state of the route. Encounters cannot path through inactive routes.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.Active.false").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].PlanetRelative.[Value]         ").Append("Sets the route to be relative to the closest planet (true) or relative to the worldspace (false).").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.PlanetRelative.false").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].Bidirectional.[Value]          ").Append("Sets whether encounters can traverse the route in both directions (true) or only from its start node to its end node (false).").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.Bidirectional.true").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].RequiresFlying.[Value]         ").Append("Sets whether only encounters that can navigate flying routes can traverse the route.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.RequiresFlying.true").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].LaneOffset.[Value]             ").Append("Sets the distance in meters of each lane from the center of a bidirectional route.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.LaneOffset.25").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].LaneRotation.[Value]           ").Append("Sets the rotation of the lanes around a worldspace route in degrees (0-360).").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.LaneRotation.90").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].RouteCoordinateTolerance.[Value] ").Append("Sets the distance in meters, added to the WaypointTolerance of an encounter, at which a coordinate counts as reached.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.RouteCoordinateTolerance.10").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].Tags.Clear                     ").Append("Removes all tags from the route.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.Tags.Clear").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].Tags.Add.[Tag1,Tag2,...]       ").Append("Adds the specified tag(s) to the route.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.Tags.Add.hidden").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.Tags.Add.hidden,pirate").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].Tags.Remove.[Tag1,Tag2,...]    ").Append("Removes the specified tag(s) from the route.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.Tags.Remove.hidden").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.Tags.Remove.hidden,pirate").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].Coordinates.Clear              ").Append("Removes all coordinates from the route.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.Coordinates.Clear     ").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].Coordinates.Next.Set        ").Append("Sets the next coordinate in a route to the player position.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.Coordinates.Next.Set  ").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].Coordinates.[index].Set        ").Append("Sets the coordinate at the given index to the player position.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.Coordinates.0.Set").AppendLine();
            sb.Append("- /MES.RNAV.Edit.Route.[Route ID].Coordinates.[index].Clear      ").Append("Removes the coordinate at the given index.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Edit.Route.Route_01.Coordinates.0.Clear").AppendLine();
            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Other Route Navigation Command Info :::").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"- /MES.RNAV.{e}").AppendLine();

            msg.ClipboardPayload = sb.ToString();
        }


        public static void ProcessDeleteCommand(ChatMessage msg, string[] array)
        {
            if (array.Length < 2 || string.IsNullOrWhiteSpace(array[1]) || array[1].Equals("Info", StringComparison.OrdinalIgnoreCase))
            {
                ProcessDeleteCommandInfo(msg, false);
                return;
            }

            if (array.Length < 3 || string.IsNullOrWhiteSpace(array[2]))
            {
                ProcessDeleteCommandInfo(msg);
                return;
            }

            string id = array[2];

            if (array[1].Equals("Node", StringComparison.OrdinalIgnoreCase) || array[1].Equals("Nodes", StringComparison.OrdinalIgnoreCase))
            {
                if (!NodeManager.Nodes.ContainsKey(id))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot delete node '{id}' - a node with this ID doesn't exist.";
                    return;
                }

                NodeManager.RemoveNode(id);
                foreach (var p in PlayerManager.Players)
                    NodeManager.UpdateVisualization(p);

                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Deleted node '{id}'. Important: If node remains in Nodes.xml it will re-appear on load or reset.";
            }

            else if (array[1].Equals("Route", StringComparison.OrdinalIgnoreCase) || array[1].Equals("Routes", StringComparison.OrdinalIgnoreCase))
            {
                if (!RouteManager.Routes.ContainsKey(id))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot delete route '{id}' - a route with this ID doesn't exist.";
                    return;
                }

                RouteManager.RemoveRoute(id);
                foreach (var p in PlayerManager.Players)
                    RouteManager.UpdateVisualization(p);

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
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Delete                      ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Delete.Info                 ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Delete.Node.[Node ID]       ").Append("Deletes the specified node. Important: If node is not also removed from Nodes.xml, it will re-appear on load or reset.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Delete.Node.Node_01").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Delete.Route.[Route ID]     ").Append("Deletes the specified route. Important: If route is not also removed from Routes.xml, it will re-appear on load or reset.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Delete.Route.Route_01").AppendLine();
            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Other Route Navigation Command Info :::").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"- /MES.RNAV.{e}").AppendLine();

            msg.ClipboardPayload = sb.ToString();
        }


        public static void ProcessExportCommand(ChatMessage msg, string[] array)
        {
            if (array.Length < 2 || string.IsNullOrWhiteSpace(array[1]) || array[1].Equals("Info", StringComparison.OrdinalIgnoreCase))
            {
                ProcessExportCommandInfo(msg, false);
                return;
            }

            if (array.Length < 3 || string.IsNullOrWhiteSpace(array[2]))
            {
                ProcessExportCommandInfo(msg);
                return;
            }

            string id = array[2];

            if (array[1].Equals("Node", StringComparison.OrdinalIgnoreCase) || array[1].Equals("Nodes", StringComparison.OrdinalIgnoreCase))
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

            else if (array[1].Equals("Route", StringComparison.OrdinalIgnoreCase) || array[1].Equals("Routes", StringComparison.OrdinalIgnoreCase))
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
            sb.AppendLine();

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
            sb.AppendLine();

            sb.Append("::: Other Route Navigation Command Info :::").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"- /MES.RNAV.{e}").AppendLine();

            msg.ClipboardPayload = sb.ToString();
        }


        public static void ProcessResetCommand(ChatMessage msg, string[] array)
        {
            if (array.Length < 2 || string.IsNullOrWhiteSpace(array[1]) || array[1].Equals("Info", StringComparison.OrdinalIgnoreCase))
            {
                ProcessResetCommandInfo(msg, false);
                return;
            }

            if (array[1].Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                Init();

                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Reloading all routes and nodes from XML files.";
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
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Reset                      ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Reset.Info                 ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Reset.All                  ").Append("Reloads all routes and nodes from XML files - all adjustments made while ingame are lost unless exported and then manually added to XML files first.").AppendLine();
            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Other Route Navigation Command Info :::").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"- /MES.RNAV.{e}").AppendLine();

            msg.ClipboardPayload = sb.ToString();
        }

        public static void ProcessDiagnoseCommand(ChatMessage msg, string[] array)
        {

            if (array.Length < 2 || string.IsNullOrWhiteSpace(array[1]) || array[1].Equals("Info", StringComparison.OrdinalIgnoreCase))
            {
                ProcessDiagnoseCommandInfo(msg, false);
                return;
            }

            if (array[1].Equals("All", StringComparison.OrdinalIgnoreCase))
            {
                int errors = 0;
                int issues = 0;

                var nodes = NodeManager.Nodes;
                var routes = RouteManager.Routes;

                var sbNodes = new StringBuilder();
                sbNodes.Append("::: Nodes :::").AppendLine();
                foreach (var node in nodes.Values)
                {
                    var currentCount = errors + issues;
                    sbNodes.Append($"- {node.NodeId}:").AppendLine();

                    foreach (var inc in node.IncomingRoutes)
                        if (inc.EndNode != node)
                        {
                            sbNodes.Append("  - Error:                    ").Append($"Node lists '{inc.RouteId}' as an incoming route but its EndNode is '{(inc.EndNode != null ? inc.EndNode.NodeId : "null")}'.").AppendLine();
                            errors++;
                        }

                    foreach (var outg in node.OutgoingRoutes)
                        if (outg.StartNode != node)
                        {
                            sbNodes.Append("  - Error:                    ").Append($"Node lists '{outg.RouteId}' as an incoming route but its StartNode is '{(outg.StartNode != null ? outg.StartNode.NodeId : "null")}'.").AppendLine();
                            errors++;
                        }

                    if (!node.Active)
                    {
                        sbNodes.Append("  - Possible Issue:           ").Append($"Node is inactive.").AppendLine();
                        issues++;
                    }

                    if (node.Radius < 25)
                    {
                        sbNodes.Append("  - Possible Issue:           ").Append($"Node radius is small ({node.Radius}).").AppendLine();
                        issues++;
                    }

                    if (node.IncomingRoutes.Count == 0 && node.OutgoingRoutes.Count > 0)
                    {
                        sbNodes.Append("  - Possible Issue:           ").Append($"Node has no incoming routes.").AppendLine();
                        issues++;
                    }

                    if (node.OutgoingRoutes.Count == 0 && node.IncomingRoutes.Count > 0)
                    {
                        sbNodes.Append("  - Possible Issue:           ").Append($"Node has no outgoing routes.").AppendLine();
                        issues++;
                    }

                    if (node.IncomingRoutes.Count + node.OutgoingRoutes.Count == 0)
                    {
                        sbNodes.Append("  - Possible Issue:           ").Append($"Node has no connected routes.").AppendLine();
                        issues++;
                    }

                    if (errors + issues == currentCount)
                        sbNodes.Append($"  - No problems found.").AppendLine();
                }

                var sbRoutes = new StringBuilder();
                sbRoutes.Append("::: Routes :::").AppendLine();
                foreach (var route in routes.Values)
                {
                    var currentCount = errors + issues;
                    sbRoutes.Append($"- {route.RouteId}:").AppendLine();

                    if (route.StartNode == null)
                    {
                        sbRoutes.Append("  - Error:                    ").Append($"Route has no StartNode.").AppendLine();
                        errors++;
                    }

                    if (route.EndNode == null)
                    {
                        sbRoutes.Append("  - Error:                    ").Append($"Route has no EndNode.").AppendLine();
                        errors++;
                    }

                    if (route.StartNode != null && !route.StartNode.OutgoingRoutes.Contains(route))
                    {
                        sbRoutes.Append("  - Error:                    ").Append("StartNode does not reference this route in its OutgoingRoutes list.").AppendLine();
                        errors++;
                    }

                    if (route.EndNode != null && !route.EndNode.IncomingRoutes.Contains(route))
                    {
                        sbRoutes.Append("  - Error:                    ").Append("EndNode does not reference this route in its IncomingRoutes list.").AppendLine();
                        errors++;
                    }

                    if (double.IsNaN(route.Cost) || double.IsInfinity(route.Cost) || route.Cost < 0)
                    {
                        sbRoutes.Append("  - Error:                    ").Append($"Route has no valid Cost.").AppendLine();
                        errors++;
                    }

                    if (route.RouteType == Files.RouteType.Standard && route.Coordinates.Count == 0)
                    {
                        sbRoutes.Append("  - Error:                    ").Append($"Route is of Standard type but has no coordinates.").AppendLine();
                        errors++;
                    }

                    if (route.RouteType == Files.RouteType.CoordinateTransition && route.Coordinates.Count > 0)
                    {
                        sbRoutes.Append("  - Error:                    ").Append($"Route is of CoordinateTransition type but has Coordinates defined.").AppendLine();
                        errors++;
                    }

                    if (route.RouteType == Files.RouteType.Standard && route.Coordinates == null)
                    {
                        sbRoutes.Append("  - Error:                    ").Append("Route is of Standard type but has null Coordinates collection.").AppendLine();
                        errors++;
                    }

                    if (!route.Active)
                    {
                        sbRoutes.Append("  - Possible Issue:           ").Append($"Route is inactive.").AppendLine();
                        issues++;
                    }

                    if (!route.Bidirectional)
                    {
                        sbRoutes.Append("  - Possible Issue:           ").Append($"Route is not bidirectional.").AppendLine();
                        issues++;
                    }

                    if (route.RequiresFlying)
                    {
                        sbRoutes.Append("  - Possible Issue:           ").Append($"Route requires encounters to have set [CanNavigateFlyingRoutes:true] in their Autopilot Profiles.").AppendLine();
                        issues++;
                    }

                    if (errors + issues == currentCount)
                        sbRoutes.Append($"  - No problems found.").AppendLine();
                }

                var sb = new StringBuilder();
                sb.Append("::: Route Navigation Diagnosis Information :::").AppendLine();
                sb.Append("- Total Errors:               ").Append(errors).AppendLine();
                sb.Append("- Total Possible Issues:      ").Append(issues).AppendLine();
                sb.AppendLine();
                sb.AppendLine();

                sb.Append("::: Route Navigation System Information :::").AppendLine();
                sb.Append("For a complete overview including full information on each node and route, use the /MES.RNAV command.").AppendLine();
                sb.AppendLine();

                sb.Append(Initialized ? "- Initialized:                true" : "!!!!! NOT INITIALIZED !!!!!").AppendLine();
                sb.Append("- Total Node Count:           ").Append(nodes.Count).AppendLine();
                sb.Append("- Total Route Count:          ").Append(routes.Count).AppendLine();
                sb.Append("- Total Cached Path Count:    ").Append(nodes.Sum(x => x.Value.Destinations.Values.Sum(paths => paths.Count))).AppendLine();
                sb.Append("- Current Graph Revision:     ").Append(PathManager.GraphRevision).AppendLine();
                sb.AppendLine();
                sb.AppendLine();

                sb.Append(sbNodes);
                sb.AppendLine();
                sb.AppendLine();
                sb.Append(sbRoutes);

                msg.ClipboardPayload = sb.ToString();
                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Diagnosis information pasted to clipboard. Found {errors} errors and {issues} possible issues.";
            }

            else
            {
                ProcessDiagnoseCommandInfo(msg);
            }
        }

        public static void ProcessDiagnoseCommandInfo(ChatMessage msg, bool error = true)
        {
            msg.Mode = ChatMsgMode.ReturnMessage;
            if (error)
                msg.ReturnMessage = "Error: Invalid input. Usage instructions copied to clipboard.";
            else
                msg.ReturnMessage = "Usage instructions copied to clipboard.";

            var sb = new StringBuilder();

            sb.Append("::: /MES.RNAV.Diagnose Usage Instructions :::").AppendLine();
            sb.Append("Type one of the following commands into chat. Aside from IDs they are not case-sensitive.").AppendLine();

            sb.Append("- /MES.RNAV.Diagnose                   ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Diagnose.Info              ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Diagnose.All               ").Append("Copy diagnosis information to clipboard.").AppendLine();
            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Other Route Navigation Command Info :::").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"- /MES.RNAV.{e}").AppendLine();

            msg.ClipboardPayload = sb.ToString();
        }


        public static void ProcessVisualizeCommand(ChatMessage msg, string[] array)
        {
            if (array.Length < 2 || string.IsNullOrWhiteSpace(array[1]) || array[1].Equals("Info", StringComparison.OrdinalIgnoreCase))
            {
                ProcessVisualizeCommandInfo(msg, false);
                return;
            }

            if (array.Length < 3 || string.IsNullOrWhiteSpace(array[2]))
            {
                ProcessVisualizeCommandInfo(msg);
                return;
            }

            string valueText = array[2];
            PlayerEntity player = PlayerManager.GetPlayerWithIdentityId(msg.PlayerId);

            if (player == null)
            {
                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = "Cannot change visualization - no active player character found.";
                return;
            }

            if (array[1].Equals("Node", StringComparison.OrdinalIgnoreCase) || array[1].Equals("Nodes", StringComparison.OrdinalIgnoreCase))
            {
                bool value;
                if (!bool.TryParse(valueText, out value))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot resolve '{array[1]} = {valueText}' to a valid value.";
                    return;
                }

                if (value)
                {
                    player.ProgressionData.RouteNavVisualization.RouteNavNodesVisualized = true;
                    NodeManager.UpdateVisualization(player);
                }
                else
                {
                    player.ProgressionData.RouteNavVisualization.RouteNavNodesVisualized = false;
                    NodeManager.UpdateVisualization(player);
                }

                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Set visualization for Nodes to: {value} .";
                return;
            }

            else if (array[1].Equals("Route", StringComparison.OrdinalIgnoreCase) || array[1].Equals("Routes", StringComparison.OrdinalIgnoreCase))
            {
                bool value;
                if (!bool.TryParse(valueText, out value))
                {
                    msg.Mode = ChatMsgMode.ReturnMessage;
                    msg.ReturnMessage = $"Cannot resolve '{array[1]} = {valueText}' to a valid value.";
                    return;
                }

                if (value)
                {
                    player.ProgressionData.RouteNavVisualization.RouteNavRoutesVisualized = true;
                    RouteManager.UpdateVisualization(player);
                }
                else
                {
                    player.ProgressionData.RouteNavVisualization.RouteNavRoutesVisualized = false;
                    RouteManager.UpdateVisualization(player);
                }

                msg.Mode = ChatMsgMode.ReturnMessage;
                msg.ReturnMessage = $"Set visualization for Routes to: {value} .";
                return;
            }

            else
            {
                ProcessVisualizeCommandInfo(msg);
            }
        }

        public static void ProcessVisualizeCommandInfo(ChatMessage msg, bool error = true)
        {
            msg.Mode = ChatMsgMode.ReturnMessage;
            if (error)
                msg.ReturnMessage = "Error: Invalid input. Usage instructions copied to clipboard.";
            else
                msg.ReturnMessage = "Usage instructions copied to clipboard.";

            var sb = new StringBuilder();

            sb.Append("::: /MES.RNAV.Visualize Usage Instructions :::").AppendLine();
            sb.Append("Type one of the following commands into chat. Aside from IDs they are not case-sensitive.").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Visualize                   ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.Append("- /MES.RNAV.Visualize.Info              ").Append("Copy usage instructions to clipboard.").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Visualize.Nodes.[value]     ").Append("Enables / disables the visualization of nodes for the player.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Visualize.Nodes.true").AppendLine();
            sb.AppendLine();

            sb.Append("- /MES.RNAV.Visualize.Routes.[value]   ").Append("Enables / disables the visualization of routes for the player.").AppendLine();
            sb.Append("  - Example: /MES.RNAV.Visualize.Routes.true").AppendLine();
            sb.AppendLine();
            sb.AppendLine();

            sb.Append("::: Other Route Navigation Command Info :::").AppendLine();
            foreach (var e in Enum.GetNames(typeof(ModeType)))
                if (e != "None")
                    sb.Append($"- /MES.RNAV.{e}").AppendLine();

            msg.ClipboardPayload = sb.ToString();
        }
    }
}
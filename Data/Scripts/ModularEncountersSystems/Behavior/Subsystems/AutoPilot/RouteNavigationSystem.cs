
using System.Linq;
using System.Text;

namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
{
    public class RouteNavigationSystem
    {
        public static bool Initialized { get; private set; }
        public RouteNavigationSystem()
        {
            Init();
        }

        public void Init()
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

        public static string GetRouteNavigationSystemOverview()
        {
            var sb = new StringBuilder();

            var nodes = NodeManager.Nodes;
            var routes = RouteManager.Routes;

            sb.Append("::: Route Navigation System :::").AppendLine();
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
    }
}
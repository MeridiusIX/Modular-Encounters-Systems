using ModularEncountersSystems.Behavior;
using ModularEncountersSystems.Behavior.Subsystems.AutoPilot;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.Spawning;
using ModularEncountersSystems.Watchers;
using ModularEncountersSystems.World;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;
using VRage.Game;
using VRage.Network;
using VRage.Utils;
using VRageMath;

namespace ModularEncountersSystems.Tasks
{
    public class RouteNavigationVisualizer : TaskItem, ITaskItem
    {
        internal readonly double _maxDistance = 10000;
        internal readonly float _nodeConnectionThicknessMin = 0.25f;
        internal readonly float _nodeConnectionThicknessMax = 25.0f;
        internal readonly float _routeConnectionThicknessMin = 0.25f;
        internal readonly float _routeConnectionThicknessMax = 25.0f;
        internal readonly float _waypointWireframeThicknessMin = 0.25f;
        internal readonly float _waypointWireframeThicknessMax = 15.0f;
        internal readonly MyStringId _lineMaterial = MyStringId.GetOrCompute("WeaponLaser");
        internal PlayerEntity _player;
        internal Dictionary<string, CachedNode> _cachedNodes;

        internal class CachedNode
        {
            internal long GraphRevision;
            internal bool PlanetRelative;
            internal MatrixD Matrix;
            internal List<Vector3D> IncomingRoutePointsA = new List<Vector3D>();
            internal List<Vector3D> IncomingRoutePointsB = new List<Vector3D>();
            internal List<Vector3D> OutgoingRoutePointsA = new List<Vector3D>();
            internal List<Vector3D> OutgoingRoutePointsB = new List<Vector3D>();
        }

        internal Dictionary<string, CachedRoute> _cachedRoutes;

        internal class CachedRoute
        {
            internal long GraphRevision;
            internal bool PlanetRelative;
            internal double RouteCoordinateTolerance;
            internal List<MatrixD> Matrices = new List<MatrixD>();
            internal List<Vector3D> NodeConnectionPointA = new List<Vector3D>();
            internal List<Vector3D> NodeConnectionPointB = new List<Vector3D>();
            internal List<Vector3D> CoordinatePointA = new List<Vector3D>();
            internal List<Vector3D> CoordinatePointB = new List<Vector3D>();
        }

        public RouteNavigationVisualizer(PlayerEntity player)
        {
            _isValid = true;
            _tickTrigger = 1;

            _player = player;

            _cachedNodes = new Dictionary<string, CachedNode>();
            _cachedRoutes = new Dictionary<string, CachedRoute>();
        }

        public override void Run()
        {
            if (MyAPIGateway.Utilities.IsDedicated)
            {
                _isValid = false;
                return;
            }

            var container = _player.ProgressionData.RouteNavVisualization;

            if (!container.RouteNavNodesVisualized && !container.RouteNavRoutesVisualized)
            {
                _isValid = false;
                return;
            }

            if (container.RouteNavNodesVisualized)
                VisualizeNodes();

            if (container.RouteNavRoutesVisualized)
                VisualizeRoutes();
        }

        private void VisualizeNodes()
        {
            var nodes = NodeManager.Nodes;
            foreach (var node in nodes.Values)
            {
                double distance = Vector3D.Distance(MyAPIGateway.Session.Camera.Position, node.Position);
                if (distance > _maxDistance)
                    continue;

                var cachedNode = GetCachedNode(node);

                var colorTmp = node.Active ? RouteNavigationSystem.NodeColor : RouteNavigationSystem.NodeColorInactive;
                var color = (VRageMath.Vector4)colorTmp;

                float t = MathHelper.Clamp((float)((distance - 10) / (_maxDistance - 10)), 0f, 1f);
                float thicknessConnection = MathHelper.Lerp(_nodeConnectionThicknessMin, _nodeConnectionThicknessMax, t);
                float thicknessWaypoint = MathHelper.Lerp(_waypointWireframeThicknessMin, _waypointWireframeThicknessMax, t);

                // Node Radius
                MatrixD nodeMatrix = cachedNode.Matrix;

                if (node.PlanetRelative)
                {
                    MySimpleObjectDraw.DrawTransparentCylinder(
                        worldMatrix: ref nodeMatrix,
                        radius1: (float)node.Radius,
                        radius2: (float)node.Radius,
                        length: (float)node.Height * 2.05f,
                        vctColor: ref color,
                        bWireFramed: true,
                        wireDivideRatio: 8,
                        thickness: thicknessWaypoint,
                        lineMaterial: _lineMaterial
                    );
                }
                else
                {
                    MySimpleObjectDraw.DrawTransparentSphere(
                        worldMatrix: ref nodeMatrix,
                        radius: (float)node.Radius,
                        color: ref colorTmp,
                        rasterization: MySimpleObjectRasterizer.Wireframe,
                        wireDivideRatio: 8,
                        faceMaterial: null,
                        lineMaterial: _lineMaterial,
                        lineThickness: thicknessWaypoint
                    );
                }

                // Route Connections: From outside of radius to middlepoint between coordinate and Position
                for (int i = 0; i < cachedNode.IncomingRoutePointsA.Count; i++)
                    MySimpleObjectDraw.DrawLine(cachedNode.IncomingRoutePointsA[i], cachedNode.IncomingRoutePointsB[i], _lineMaterial, ref color, thicknessConnection);

                for (int i = 0; i < cachedNode.OutgoingRoutePointsA.Count; i++)
                    MySimpleObjectDraw.DrawLine(cachedNode.OutgoingRoutePointsA[i], cachedNode.OutgoingRoutePointsB[i], _lineMaterial, ref color, thicknessConnection);
            }
        }

        private void VisualizeRoutes()
        {
            var routes = RouteManager.Routes;
            foreach (var route in routes.Values)
            {
                if (route.RouteType == RouteType.CoordinateTransition || route.Coordinates.Count == 0)
                    continue;

                var cachedRoute = GetCachedRoute(route);

                var distance = Vector3D.Distance(MyAPIGateway.Session.Camera.Position, route.Coordinates[route.GetClosestCoordinateIndex(MyAPIGateway.Session.Camera.Position)]);
                if (distance > _maxDistance)
                    continue;

                var colorTmp = route.Active ? RouteNavigationSystem.RouteColor : RouteNavigationSystem.RouteColorInactive;
                var color = (VRageMath.Vector4)colorTmp;

                float t = MathHelper.Clamp((float)((distance - 10) / (_maxDistance - 10)), 0f, 1f);
                float thicknessRoute = MathHelper.Lerp(_routeConnectionThicknessMin, _routeConnectionThicknessMax, t);
                float thicknessWaypoint = MathHelper.Lerp(_waypointWireframeThicknessMin, _waypointWireframeThicknessMax, t);

                // Coordinate markers
                for (int i = 0; i < cachedRoute.Matrices.Count; i++)
                {
                    MatrixD matrix = cachedRoute.Matrices[i];

                    if (route.PlanetRelative)
                    {
                        MySimpleObjectDraw.DrawTransparentCylinder(
                            worldMatrix: ref matrix,
                            radius1: (float)route.RouteCoordinateTolerance,
                            radius2: (float)route.RouteCoordinateTolerance,
                            length: (float)route.PlanetRelativeCoordinates[i].Height * 2.05f,
                            vctColor: ref color,
                            bWireFramed: true,
                            wireDivideRatio: 8,
                            thickness: thicknessWaypoint,
                            lineMaterial: _lineMaterial
                        );
                    }
                    else
                    {
                        MySimpleObjectDraw.DrawTransparentSphere(
                            worldMatrix: ref matrix,
                            radius: (float)route.RouteCoordinateTolerance,
                            color: ref colorTmp,
                            rasterization: MySimpleObjectRasterizer.Wireframe,
                            wireDivideRatio: 8,
                            faceMaterial: null,
                            lineMaterial: _lineMaterial,
                            lineThickness: thicknessWaypoint
                        );
                    }
                }

                // Coordinate connections
                for (int i = 0; i < cachedRoute.CoordinatePointA.Count; i++)
                    MySimpleObjectDraw.DrawLine(cachedRoute.CoordinatePointA[i], cachedRoute.CoordinatePointB[i], _lineMaterial, ref color, thicknessRoute);

                // Node connections
                for (int i = 0; i < cachedRoute.NodeConnectionPointA.Count; i++)
                    MySimpleObjectDraw.DrawLine(cachedRoute.NodeConnectionPointA[i], cachedRoute.NodeConnectionPointB[i], _lineMaterial, ref color, thicknessRoute);
            }
        }

        private CachedNode GetCachedNode(Node node)
        {
            CachedNode cachedNode;
            if (_cachedNodes.TryGetValue(node.NodeId, out cachedNode) &&
                cachedNode.GraphRevision == PathManager.GraphRevision &&
                cachedNode.PlanetRelative == node.PlanetRelative)
                return cachedNode;

            MatrixD matrix = node.PlanetRelative ? MatrixD.CreateWorld(Vector3D.Lerp(node.Position, node.SurfacePosition, 0.5), Vector3D.CalculatePerpendicularVector(node.Direction), node.Direction) : MatrixD.CreateTranslation(node.Position);

            cachedNode = new CachedNode()
            {
                GraphRevision = PathManager.GraphRevision,
                PlanetRelative = node.PlanetRelative,
                Matrix = matrix
            };

            foreach (var route in node.IncomingRoutes)
            {
                Vector3D target;
                if (route.RouteType == RouteType.Standard)
                {
                    if (route.Coordinates.Count == 0)
                        continue;
                    target = route.Coordinates[route.Coordinates.Count - 1];
                }
                else
                {
                    if (route.StartNode == null)
                        continue;
                    target = route.StartNode.Position;
                }

                Vector3D offset = target - node.Position;
                if (offset.LengthSquared() < 1e-6)
                    continue;

                Vector3D direction = Vector3D.Normalize(offset);
                cachedNode.IncomingRoutePointsA.Add(node.Position + direction * node.Radius);
                cachedNode.IncomingRoutePointsB.Add(Vector3D.Lerp(node.Position, target, 0.5));
            }

            foreach (var route in node.OutgoingRoutes)
            {
                Vector3D target;
                if (route.RouteType == RouteType.Standard)
                {
                    if (route.Coordinates.Count == 0)
                        continue;
                    target = route.Coordinates[0];
                }
                else
                {
                    if (route.EndNode == null)
                        continue;
                    target = route.EndNode.Position;
                }

                Vector3D offset = target - node.Position;
                if (offset.LengthSquared() < 1e-6)
                    continue;

                Vector3D direction = Vector3D.Normalize(offset);
                cachedNode.OutgoingRoutePointsA.Add(node.Position + direction * node.Radius);
                cachedNode.OutgoingRoutePointsB.Add(Vector3D.Lerp(node.Position, target, 0.5));
            }

            _cachedNodes[node.NodeId] = cachedNode;
            return cachedNode;
        }

        private CachedRoute GetCachedRoute(Behavior.Subsystems.AutoPilot.Route route)
        {
            CachedRoute cachedRoute;
            if (_cachedRoutes.TryGetValue(route.RouteId, out cachedRoute) &&
                cachedRoute.GraphRevision == PathManager.GraphRevision &&
                cachedRoute.PlanetRelative == route.PlanetRelative && cachedRoute.RouteCoordinateTolerance == route.RouteCoordinateTolerance)
                return cachedRoute;

            cachedRoute = new CachedRoute()
            {
                GraphRevision = PathManager.GraphRevision,
                PlanetRelative = route.PlanetRelative,
                RouteCoordinateTolerance = route.RouteCoordinateTolerance
            };

            for (int i = 0; i < route.Coordinates.Count; i++)
            {
                MatrixD matrix;

                if (route.PlanetRelative)
                    matrix = MatrixD.CreateWorld(Vector3D.Lerp(route.Coordinates[i], route.SurfaceCoordinates[i], 0.5), Vector3D.CalculatePerpendicularVector(route.PlanetRelativeCoordinates[i].Direction), route.PlanetRelativeCoordinates[i].Direction);
                else
                    matrix = MatrixD.CreateTranslation(route.Coordinates[i]);

                cachedRoute.Matrices.Add(matrix);

                // Coordinate connection to next index
                if (i < route.Coordinates.Count - 1)
                {
                    Vector3D offset = route.Coordinates[i + 1] - route.Coordinates[i];
                    if (offset.LengthSquared() >= 1e-6)
                    {
                        Vector3D direction = Vector3D.Normalize(offset);
                        cachedRoute.CoordinatePointA.Add(route.Coordinates[i] + direction * route.RouteCoordinateTolerance);
                        cachedRoute.CoordinatePointB.Add(route.Coordinates[i + 1] - direction * route.RouteCoordinateTolerance);
                    }
                }
            }

            // Connection to start node
            if (route.StartNode != null && route.Coordinates.Count > 0)
            {
                Vector3D offset = route.StartNode.Position - route.Coordinates[0];
                if (offset.LengthSquared() >= 1e-6)
                {
                    Vector3D direction = Vector3D.Normalize(offset);
                    cachedRoute.NodeConnectionPointA.Add(route.Coordinates[0] + direction * route.RouteCoordinateTolerance);
                    cachedRoute.NodeConnectionPointB.Add(Vector3D.Lerp(route.Coordinates[0], route.StartNode.Position, 0.5));
                }
            }

            // Connection to end node
            if (route.EndNode != null && route.Coordinates.Count > 0)
            {
                Vector3D offset = route.EndNode.Position - route.Coordinates[route.Coordinates.Count - 1];
                if (offset.LengthSquared() >= 1e-6)
                {
                    Vector3D direction = Vector3D.Normalize(offset);
                    cachedRoute.NodeConnectionPointA.Add(route.Coordinates[route.Coordinates.Count - 1] + direction * route.RouteCoordinateTolerance);
                    cachedRoute.NodeConnectionPointB.Add(Vector3D.Lerp(route.Coordinates[route.Coordinates.Count - 1], route.EndNode.Position, 0.5));
                }
            }

            _cachedRoutes[route.RouteId] = cachedRoute;
            return cachedRoute;
        }
    }
}

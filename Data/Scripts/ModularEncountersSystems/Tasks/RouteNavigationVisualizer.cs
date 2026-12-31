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
        internal readonly int _nodeCircleSegments = 48;
        internal readonly float _routeConnectionThicknessMin = 0.25f;
        internal readonly float _routeConnectionThicknessMax = 25.0f;
        internal readonly float _waypointWireframeThicknessMin = 0.25f;
        internal readonly float _waypointWireframeThicknessMax = 15.0f;
        internal readonly MyStringId _lineMaterial = MyStringId.GetOrCompute("WeaponLaser");

        // Lanes, only drawn for the closest route. The distance also applies to the reservation circles of nodes
        internal readonly double _laneMaxDistance = 2000;
        internal readonly double _laneLineLength = 100; // Lines are split up so that their thickness can increase with the distance
        internal readonly double _laneDotSpacing = 200;
        internal readonly double _laneDotSpeed = 50;
        internal readonly float _laneDotRadiusMin = 1.0f;
        internal readonly float _laneDotRadiusMax = 7.0f;
        internal readonly MyStringId _laneDotMaterial = MyStringId.GetOrCompute("WhiteDot");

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

        internal CachedLane _cachedLaneToEnd;
        internal CachedLane _cachedLaneToStart;

        internal class CachedLane
        {
            internal List<LanePoint> Lane; // Replaced by the route whenever its lanes change
            internal List<Vector3D> Points = new List<Vector3D>();
            internal List<double> Distances = new List<double>(); // Distance of each point from the first one along the lane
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
            {
                VisualizeRoutes();
                VisualizeLanes();
            }
        }

        private void VisualizeNodes()
        {
            var nodes = NodeManager.Nodes;
            foreach (var node in nodes.Values)
            {
                if (!node.Resolved)
                    continue;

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

                if (distance <= _laneMaxDistance)
                    DrawReservationCircle(node, color);

                // Route Connections: From outside of radius to middlepoint between coordinate and Position
                for (int i = 0; i < cachedNode.IncomingRoutePointsA.Count; i++)
                    MySimpleObjectDraw.DrawLine(cachedNode.IncomingRoutePointsA[i], cachedNode.IncomingRoutePointsB[i], _lineMaterial, ref color, thicknessConnection);

                for (int i = 0; i < cachedNode.OutgoingRoutePointsA.Count; i++)
                    MySimpleObjectDraw.DrawLine(cachedNode.OutgoingRoutePointsA[i], cachedNode.OutgoingRoutePointsB[i], _lineMaterial, ref color, thicknessConnection);
            }
        }

        /// <summary>
        /// Draws the distance at which encounters wait for the node, parallel to the surface or facing the camera in space.
        /// </summary>
        private void DrawReservationCircle(Node node, VRageMath.Vector4 color)
        {
            Vector3D camera = MyAPIGateway.Session.Camera.Position;
            Vector3D axis = node.PlanetRelative ? node.Direction : camera - node.Position;
            if (axis.LengthSquared() < 0.01)
                return;

            axis = Vector3D.Normalize(axis);
            Vector3D x = Vector3D.CalculatePerpendicularVector(axis);
            Vector3D y = Vector3D.Cross(axis, x);
            double radius = node.Radius + node.NodeReservationDistance;
            Vector3D start = node.Position + x * radius;

            for (int i = 1; i <= _nodeCircleSegments; i++)
            {
                double angle = MathHelper.TwoPi * i / _nodeCircleSegments;
                Vector3D end = node.Position + (x * Math.Cos(angle) + y * Math.Sin(angle)) * radius;
                float t = MathHelper.Clamp((float)(Vector3D.Distance(camera, (start + end) / 2) / _maxDistance), 0f, 1f);

                MySimpleObjectDraw.DrawLine(start, end, _lineMaterial, ref color, MathHelper.Lerp(_nodeConnectionThicknessMin, _nodeConnectionThicknessMax, t));
                start = end;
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

        /// <summary>
        /// Draws the lanes of the route closest to the camera, with dots moving along them in the direction of travel.
        /// </summary>
        private void VisualizeLanes()
        {
            Vector3D camera = MyAPIGateway.Session.Camera.Position;
            Behavior.Subsystems.AutoPilot.Route route = GetClosestRoute(camera);
            if (route == null)
                return;

            var color = (VRageMath.Vector4)(route.Active ? RouteNavigationSystem.RouteColor : RouteNavigationSystem.RouteColorInactive);

            // The lane of a one-way route is identical to the line that is already drawn for the route.
            bool drawLines = route.Bidirectional || route.RouteType == RouteType.CoordinateTransition || route.Coordinates.Count == 0;

            _cachedLaneToEnd = GetCachedLane(_cachedLaneToEnd, route.GetLane(route.EndNode));
            DrawLane(_cachedLaneToEnd, camera, color, drawLines, route.Active);

            if (!route.Bidirectional)
                return;

            _cachedLaneToStart = GetCachedLane(_cachedLaneToStart, route.GetLane(route.StartNode));
            DrawLane(_cachedLaneToStart, camera, color, drawLines, route.Active);
        }

        private void DrawLane(CachedLane lane, Vector3D camera, VRageMath.Vector4 color, bool drawLines, bool moving)
        {
            if (lane.Points.Count < 2)
                return;

            double totalDistance = lane.Distances[lane.Distances.Count - 1];
            double firstDot = moving
                ? MyAPIGateway.Session.GameplayFrameCounter / 60.0 * _laneDotSpeed % _laneDotSpacing
                : Math.Min(_laneDotSpacing, totalDistance) / 2;

            for (int i = 0; i < lane.Points.Count - 1; i++)
            {
                double length = lane.Distances[i + 1] - lane.Distances[i];
                if (length < 0.01)
                    continue;

                Vector3D direction = (lane.Points[i + 1] - lane.Points[i]) / length;

                // The part of the segment that is within range of the camera
                double closest = Vector3D.Dot(camera - lane.Points[i], direction);
                double distanceSquared = Vector3D.DistanceSquared(camera, lane.Points[i] + direction * closest);
                if (distanceSquared >= _laneMaxDistance * _laneMaxDistance)
                    continue;

                double range = Math.Sqrt(_laneMaxDistance * _laneMaxDistance - distanceSquared);
                double from = Math.Max(0, closest - range);
                double to = Math.Min(length, closest + range);
                if (from >= to)
                    continue;

                if (drawLines)
                {
                    int lineCount = (int)Math.Ceiling((to - from) / _laneLineLength);
                    for (int j = 0; j < lineCount; j++)
                    {
                        Vector3D start = lane.Points[i] + direction * MathHelper.Lerp(from, to, (double)j / lineCount);
                        Vector3D end = lane.Points[i] + direction * MathHelper.Lerp(from, to, (double)(j + 1) / lineCount);
                        float t = MathHelper.Clamp((float)(Vector3D.Distance(camera, (start + end) / 2) / _maxDistance), 0f, 1f);

                        MySimpleObjectDraw.DrawLine(start, end, _lineMaterial, ref color, MathHelper.Lerp(_routeConnectionThicknessMin, _routeConnectionThicknessMax, t));
                    }
                }

                double dot = firstDot + Math.Ceiling((lane.Distances[i] + from - firstDot) / _laneDotSpacing) * _laneDotSpacing;
                for (; dot < lane.Distances[i] + to; dot += _laneDotSpacing)
                    DrawLaneDot(lane.Points[i] + direction * (dot - lane.Distances[i]), camera);
            }
        }

        private void DrawLaneDot(Vector3D position, Vector3D camera)
        {
            float t = MathHelper.Clamp((float)(Vector3D.Distance(camera, position) / _laneMaxDistance), 0f, 1f);
            float radius = MathHelper.Lerp(_laneDotRadiusMin, _laneDotRadiusMax, t);

            MyTransparentGeometry.AddPointBillboard(_laneDotMaterial, VRageMath.Vector4.One, position, radius, 0);
        }

        private Behavior.Subsystems.AutoPilot.Route GetClosestRoute(Vector3D position)
        {
            Behavior.Subsystems.AutoPilot.Route closestRoute = null;
            double closestDistance = _laneMaxDistance;

            foreach (var route in RouteManager.Routes.Values)
            {
                if (!route.Resolved || route.StartNode == null || route.EndNode == null || !route.StartNode.Resolved || !route.EndNode.Resolved)
                    continue;

                Vector3D previous = route.StartNode.Position;
                for (int i = 0; i <= route.Coordinates.Count; i++)
                {
                    Vector3D next = i < route.Coordinates.Count ? route.Coordinates[i] : route.EndNode.Position;
                    double distance = GetDistanceToSegment(position, previous, next);
                    if (distance < closestDistance)
                    {
                        closestDistance = distance;
                        closestRoute = route;
                    }

                    previous = next;
                }
            }

            return closestRoute;
        }

        private double GetDistanceToSegment(Vector3D position, Vector3D start, Vector3D end)
        {
            Vector3D segment = end - start;
            double t = Vector3D.Dot(position - start, segment);
            if (t <= 0)
                return Vector3D.Distance(position, start);

            double lengthSquared = segment.LengthSquared();
            if (t >= lengthSquared)
                return Vector3D.Distance(position, end);

            return Vector3D.Distance(position, start + segment * (t / lengthSquared));
        }

        /// <summary>
        /// Only contains the part between the exit point and the entry point of the lane, outside of the reservation distance of both nodes.
        /// </summary>
        private CachedLane GetCachedLane(CachedLane cachedLane, List<LanePoint> lane)
        {
            if (cachedLane != null && cachedLane.Lane == lane)
                return cachedLane;

            cachedLane = new CachedLane()
            {
                Lane = lane
            };

            int exitPointIndex = lane.FindIndex(point => point.CoordinateIndex < 0);
            int entryPointIndex = lane.FindLastIndex(point => point.CoordinateIndex < 0);
            if (exitPointIndex == -1)
                return cachedLane;

            double distance = 0;
            for (int i = exitPointIndex; i <= entryPointIndex; i++)
            {
                if (i > exitPointIndex)
                    distance += Vector3D.Distance(lane[i - 1].Position, lane[i].Position);

                cachedLane.Points.Add(lane[i].Position);
                cachedLane.Distances.Add(distance);
            }

            return cachedLane;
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
                if (route.RouteType == RouteType.Standard && route.Coordinates.Count > 0)
                    target = route.Coordinates[route.Coordinates.Count - 1];
                else
                {
                    if (!route.Resolved || route.StartNode == null || !route.StartNode.Resolved)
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
                if (route.RouteType == RouteType.Standard && route.Coordinates.Count > 0)
                    target = route.Coordinates[0];
                else
                {
                    if (!route.Resolved || route.EndNode == null || !route.EndNode.Resolved)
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
            if (route.StartNode != null && route.StartNode.Resolved && route.Coordinates.Count > 0)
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
            if (route.EndNode != null && route.EndNode.Resolved && route.Coordinates.Count > 0)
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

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
        internal PlayerEntity _player;
        internal double RouteCoordinateTolerance
        {
            get { return RouteNavigationSystem.RouteCoordinateTolerance; }
        }

        public RouteNavigationVisualizer(PlayerEntity player)
        {
            _isValid = true;
            _tickTrigger = 1;

            _player = player;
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

        public void VisualizeNodes()
        {
            var nodes = NodeManager.Nodes;
            foreach (var node in nodes.Values)
            {
                double distance = Vector3D.Distance(_player.GetPosition(), node.Position);
                if (distance > _maxDistance)
                    continue;

                var colorTmp = node.Active ? RouteNavigationSystem.NodeColor : RouteNavigationSystem.NodeColorInactive;
                var color = (VRageMath.Vector4)colorTmp;

                float t = MathHelper.Clamp((float)((distance - 10) / (_maxDistance - 10)), 0f, 1f);
                float thicknessConnection = MathHelper.Lerp(_nodeConnectionThicknessMin, _nodeConnectionThicknessMax, t);
                float thicknessWaypoint = MathHelper.Lerp(_waypointWireframeThicknessMin, _waypointWireframeThicknessMax, t);

                // Node Radius
                if (node.PlanetRelative)
                {
                    var position = Vector3D.Lerp(node.Position, node.SurfacePosition, 0.5);
                    MatrixD sphereMatrix = MatrixD.CreateWorld(position, Vector3D.CalculatePerpendicularVector(node.Direction), node.Direction);
                    MySimpleObjectDraw.DrawTransparentCylinder(
                        worldMatrix: ref sphereMatrix,
                        radius1: (float)node.Radius,
                        radius2: (float)node.Radius,
                        length: (float)node.Height * 2.05f,
                        vctColor: ref color,
                        bWireFramed: true,
                        wireDivideRatio: 8,
                        thickness: thicknessWaypoint,
                        lineMaterial: MyStringId.GetOrCompute("WeaponLaser")
                    );
                }
                else
                {
                    MatrixD sphereMatrix = MatrixD.CreateTranslation(node.Position);
                    MySimpleObjectDraw.DrawTransparentSphere(
                        worldMatrix: ref sphereMatrix,
                        radius: (float)node.Radius,
                        color: ref colorTmp,
                        rasterization: MySimpleObjectRasterizer.Wireframe,
                        wireDivideRatio: 8,
                        faceMaterial: null,
                        lineMaterial: MyStringId.GetOrCompute("WeaponLaser"),
                        lineThickness: thicknessWaypoint
                    );
                }

                // Route Connections: From outside of radius to middlepoint between coordinate and Position
                foreach (var inc in node.IncomingRoutes)
                {
                    Vector3D target = Vector3D.Zero;
                    if (inc.RouteType == RouteType.Standard)
                    {
                        if (inc.Coordinates.Count > 0)
                            target = inc.Coordinates[inc.Coordinates.Count - 1];
                    }
                    else
                    {
                        if (inc.StartNode != null)
                            target = inc.StartNode.Position;
                        else
                            continue;
                    }

                    Vector3D direction = Vector3D.Normalize(target - node.Position);
                    Vector3D start = node.Position + direction * node.Radius;
                    Vector3D pos = Vector3D.Lerp(node.Position, target, 0.5);

                    MySimpleObjectDraw.DrawLine(start, pos, MyStringId.GetOrCompute("WeaponLaser"), ref color, thicknessConnection);
                }

                foreach (var outg in node.OutgoingRoutes)
                {
                    Vector3D target = Vector3D.Zero;
                    if (outg.RouteType == RouteType.Standard)
                    {
                        if (outg.Coordinates.Count > 0)
                            target = outg.Coordinates[0];
                    }
                    else
                    {
                        if (outg.EndNode != null)
                            target = outg.EndNode.Position;
                        else
                            continue;
                    }

                    Vector3D direction = Vector3D.Normalize(target - node.Position);
                    Vector3D start = node.Position + direction * node.Radius;
                    Vector3D pos = Vector3D.Lerp(node.Position, target, 0.5);

                    MySimpleObjectDraw.DrawLine(start, pos, MyStringId.GetOrCompute("WeaponLaser"), ref color, thicknessConnection);
                }
            }
        }

        public void VisualizeRoutes()
        {
            var routes = RouteManager.Routes;
            foreach (var route in routes.Values)
            {
                if (route.RouteType == RouteType.CoordinateTransition)
                    continue;

                var distance = Vector3D.Distance(_player.GetPosition(), route.Coordinates[route.GetClosestCoordinateIndex(_player.GetPosition())]);
                if (distance > _maxDistance)
                    continue;

                var colorTmp = route.Active ? RouteNavigationSystem.RouteColor : RouteNavigationSystem.RouteColorInactive;
                var color = (VRageMath.Vector4)colorTmp;

                float t = MathHelper.Clamp((float)((distance - 10) / (_maxDistance - 10)), 0f, 1f);
                float thicknessRoute = MathHelper.Lerp(_routeConnectionThicknessMin, _routeConnectionThicknessMax, t);
                float thicknessWaypoint = MathHelper.Lerp(_waypointWireframeThicknessMin, _waypointWireframeThicknessMax, t);

                for (int i = 0; i < route.Coordinates.Count; i++)
                {
                    // Coord Tolerance
                    if (route.PlanetRelative)
                    {
                        var position = Vector3D.Lerp(route.Coordinates[i], route.SurfaceCoordinates[i], 0.5);
                        MatrixD sphereMatrix = MatrixD.CreateWorld(position, Vector3D.CalculatePerpendicularVector(route.PlanetRelativeCoordinates[i].Direction), route.PlanetRelativeCoordinates[i].Direction);
                        MySimpleObjectDraw.DrawTransparentCylinder(
                            worldMatrix: ref sphereMatrix,
                            radius1: (float)RouteCoordinateTolerance,
                            radius2: (float)RouteCoordinateTolerance,
                            length: (float)route.PlanetRelativeCoordinates[i].Height * 2.05f,
                            vctColor: ref color,
                            bWireFramed: true,
                            wireDivideRatio: 8,
                            thickness: thicknessWaypoint,
                            lineMaterial: MyStringId.GetOrCompute("WeaponLaser")
                        );
                    }
                    else
                    {
                        MatrixD sphereMatrix = MatrixD.CreateTranslation(route.Coordinates[i]);
                        MySimpleObjectDraw.DrawTransparentSphere(
                            worldMatrix: ref sphereMatrix,
                            radius: (float)RouteCoordinateTolerance,
                            color: ref colorTmp,
                            rasterization: MySimpleObjectRasterizer.Wireframe,
                            wireDivideRatio: 8,
                            faceMaterial: null,
                            lineMaterial: MyStringId.GetOrCompute("WeaponLaser"),
                            lineThickness: thicknessWaypoint
                        );
                    }

                    // Coord connection to next index
                    if (route.Coordinates.Count > i + 1)
                    {
                        Vector3D direction = Vector3D.Normalize(route.Coordinates[i + 1] - route.Coordinates[i]);
                        Vector3D start = route.Coordinates[i] + direction * RouteNavigationSystem.RouteCoordinateTolerance;
                        Vector3D end = route.Coordinates[i + 1] - direction * RouteNavigationSystem.RouteCoordinateTolerance;

                        MySimpleObjectDraw.DrawLine(start, end, MyStringId.GetOrCompute("WeaponLaser"), ref color, thicknessRoute);
                    }
                }

                // Coord connection to Nodes (halfway)
                if (route.StartNode != null)
                {
                    Vector3D direction = Vector3D.Normalize(route.StartNode.Position - route.Coordinates[0]);
                    Vector3D start = route.Coordinates[0] + direction * RouteNavigationSystem.RouteCoordinateTolerance;
                    Vector3D pos = Vector3D.Lerp(route.Coordinates[0], route.StartNode.Position, 0.5);

                    MySimpleObjectDraw.DrawLine(start, pos, MyStringId.GetOrCompute("WeaponLaser"), ref color, thicknessRoute);
                }
                if (route.EndNode != null)
                {
                    Vector3D direction = Vector3D.Normalize(route.EndNode.Position - route.Coordinates[route.Coordinates.Count - 1]);
                    Vector3D start = route.Coordinates[route.Coordinates.Count - 1] + direction * RouteNavigationSystem.RouteCoordinateTolerance;
                    Vector3D pos = Vector3D.Lerp(route.Coordinates[route.Coordinates.Count - 1], route.EndNode.Position, 0.5);

                    MySimpleObjectDraw.DrawLine(start, pos, MyStringId.GetOrCompute("WeaponLaser"), ref color, thicknessRoute);
                }
            }
        }
    }
}

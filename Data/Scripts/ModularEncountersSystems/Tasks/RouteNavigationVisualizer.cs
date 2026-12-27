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
        internal double _maxDistance = 2000;
        internal float _nodeConnectionThicknessMin = 0.1f;
        internal float _nodeConnectionThicknessMax = 50.0f;
        internal float _routeConnectionThicknessMin = 0.1f;
        internal float _routeConnectionThicknessMax = 50.0f;
        internal PlayerEntity _player;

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
                float thickness = MathHelper.Lerp(_nodeConnectionThicknessMin, _nodeConnectionThicknessMax, t);

                // Node Radius
                if (node.PlanetRelative)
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
                        lineThickness: thickness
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
                        lineThickness: thickness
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
                        target = inc.StartNode.Position;

                    Vector3D direction = Vector3D.Normalize(target - node.Position);
                    Vector3D start = node.Position + direction * node.Radius;
                    Vector3D pos = Vector3D.Lerp(node.Position, target, 0.5);

                    MySimpleObjectDraw.DrawLine(start, pos, MyStringId.GetOrCompute("WeaponLaser"), ref color, thickness);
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
                        target = outg.EndNode.Position;

                    Vector3D direction = Vector3D.Normalize(target - node.Position);
                    Vector3D start = node.Position + direction * node.Radius;
                    Vector3D pos = Vector3D.Lerp(node.Position, target, 0.5);

                    MySimpleObjectDraw.DrawLine(start, pos, MyStringId.GetOrCompute("WeaponLaser"), ref color, thickness);
                }
            }
        }

        public void VisualizeRoutes()
        {
            var routes = RouteManager.Routes;
            foreach (var route in routes.Values)
            {
                if (route.RouteType == RouteType.CoordinateTransition)
                    return;

                var distance = Vector3D.Distance(_player.GetPosition(), route.Coordinates[route.GetClosestCoordinateIndex(_player.GetPosition())]);
                if (distance > _maxDistance)
                    continue;

                var colorTmp = route.Active ? RouteNavigationSystem.RouteColor : RouteNavigationSystem.RouteColorInactive;
                var color = (VRageMath.Vector4)colorTmp;

                float t = MathHelper.Clamp((float)((distance - 10) / (_maxDistance - 10)), 0f, 1f);
                float thickness = MathHelper.Lerp(_routeConnectionThicknessMin, _routeConnectionThicknessMax, t);

                for (int i = 0; i < route.Coordinates.Count; i++)
                {
                    // Coord Tolerance
                    if (route.PlanetRelative)
                    {

                    }
                    else
                    {

                    }

                    // Coord connection to next index
                    if (route.Coordinates.Count > i + 1)
                        MySimpleObjectDraw.DrawLine(route.Coordinates[i], route.Coordinates[i + 1], MyStringId.GetOrCompute("WeaponLaser"), ref color, thickness);
                }

                // Coord connection to Nodes (halfway)
                if (route.StartNode != null)
                {
                    var pos = Vector3D.Lerp(route.Coordinates[0], route.StartNode.Position, 0.5);
                    MySimpleObjectDraw.DrawLine(route.Coordinates[0], pos, MyStringId.GetOrCompute("WeaponLaser"), ref color, thickness);
                }
                if (route.EndNode != null)
                {
                    var pos = Vector3D.Lerp(route.Coordinates[route.Coordinates.Count - 1], route.EndNode.Position, 0.5);
                    MySimpleObjectDraw.DrawLine(route.Coordinates[route.Coordinates.Count - 1], pos, MyStringId.GetOrCompute("WeaponLaser"), ref color, thickness);
                }
            }
        }
    }
}

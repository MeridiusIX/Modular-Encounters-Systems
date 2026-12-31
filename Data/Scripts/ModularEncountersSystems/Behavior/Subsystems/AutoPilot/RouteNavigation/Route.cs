using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Logging;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.ModAPI;
using VRageMath;

namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
{
    public class PlanetRelativeCoordinate
    {
        public Vector3D Direction;
        public double Height;
    }

    public class Route : IPathDependency
    {
        public string RouteId;

        private bool _active = true;
        public bool Active
        {
            get { return _active; }
            set
            {
                if (_active == value)
                    return;

                _active = value;

                PathManager.IncrementGraphRevision();

                if (!_active)
                    InvalidateDependentPaths();

                foreach (var p in PlayerManager.Players)
                    UpdateVisualization(p);
            }
        }
        /// <summary>
        /// False if the coordinates could not be determined, for example because the planet is not in the world. Encounters ignore it in that case.
        /// </summary>
        public bool Resolved { get; private set; } = true;

        public RouteType RouteType;
        public double Cost;
        public bool Bidirectional;
        public bool RequiresFlying;
        public double LaneOffset = 25;
        public double LaneRotation;
        public double RouteCoordinateTolerance = 10;
        public bool PlanetRelative
        {
            get { return !string.IsNullOrWhiteSpace(PlanetName); }
        }
        public string PlanetName;

        public List<Vector3D> Coordinates = new List<Vector3D>();
        public List<Vector3D> SurfaceCoordinates = new List<Vector3D>();
        public List<PlanetRelativeCoordinate> PlanetRelativeCoordinates = new List<PlanetRelativeCoordinate>();
        public List<Vector3D> WorldCoordinates = new List<Vector3D>();

        private HashSet<string> _tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public IEnumerable<string> Tags
        {
            get { return _tags; }
        }

        public Node StartNode;
        public Node EndNode;

        private HashSet<ShortestPath> _dependentPaths = new HashSet<ShortestPath>();

        private List<LanePoint> _laneToEnd;
        private List<LanePoint> _laneToStart;

        public Route(string routeId)
        {
            RouteId = routeId;
            RouteType = RouteType.CoordinateTransition;
            Bidirectional = true;
            RequiresFlying = true;
            PlanetName = "";
        }

        public Route(RouteDefinition definition)
        {
            RouteId = definition.RouteId;
            _active = definition.Active;
            RouteType = definition.Type;
            Bidirectional = definition.Bidirectional;
            RequiresFlying = definition.RequiresFlying;
            LaneOffset = definition.LaneOffset;
            LaneRotation = definition.LaneRotation;
            RouteCoordinateTolerance = definition.RouteCoordinateTolerance;
            PlanetName = definition.PlanetName ?? "";
            _tags = new HashSet<string>(definition.Tags ?? new List<string>(), StringComparer.OrdinalIgnoreCase);

            if (definition.PlanetRelativeCoordinates != null)
                foreach (var coordinate in definition.PlanetRelativeCoordinates)
                    PlanetRelativeCoordinates.Add(new PlanetRelativeCoordinate()
                    {
                        Direction = new Vector3D(coordinate.X, coordinate.Y, coordinate.Z),
                        Height = coordinate.Height
                    });

            if (definition.WorldCoordinates != null)
                foreach (var coordinate in definition.WorldCoordinates)
                    WorldCoordinates.Add(new Vector3D(coordinate.X, coordinate.Y, coordinate.Z));
        }

        /// <summary>
        /// Calculates absolute Coordinates from Worldspace and Planet-relative ones. Actual in-world locations stay the same.
        /// </summary>
        public bool CalculateCoordinates()
        {
            Resolved = false;
            Coordinates.Clear();
            SurfaceCoordinates.Clear();

            if (PlanetRelative)
            {
                if (WorldCoordinates.Count != 0)
                {
                    SpawnLogger.Write($"'{RouteId}' is a planetary route but defines WorldCoordinates.", SpawnerDebugEnum.Error);
                    return false;
                }

                PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
                if (planet == null)
                {
                    SpawnLogger.Write($"Could not find planet defined in {RouteId}. Cannot normalize coordinates.", SpawnerDebugEnum.Error);
                    return false;
                }

                foreach (var c in PlanetRelativeCoordinates)
                {
                    var surfaceCoord = planet.SurfaceCoordsAtPosition(planet.Center() + c.Direction);
                    Coordinates.Add(planet.SurfaceCoordsAtPosition(planet.Center() + c.Direction, true) + c.Direction * c.Height); // Height is measured from the terrain, even underwater
                    SurfaceCoordinates.Add(surfaceCoord);
                }
            }
            else
            {
                if (PlanetRelativeCoordinates.Count != 0)
                {
                    SpawnLogger.Write($"'{RouteId}' is a worldspace route but defines PlanetRelativeCoordinates.", SpawnerDebugEnum.Error);
                    return false;
                }

                foreach (var c in WorldCoordinates)
                    Coordinates.Add(c);
            }

            Resolved = true;

            foreach (var p in PlayerManager.Players)
                UpdateVisualization(p);

            return true;
        }

        public bool IsWithinDistanceOfIndex(Vector3D position, int index, double tolerance)
        {
            if (PlanetRelative)
            {
                if (index < 0 || index >= SurfaceCoordinates.Count)
                    return false;

                PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
                if (planet == null)
                    return false;

                Vector3D surfacePos = planet.SurfaceCoordsAtPosition(planet.Center() + planet.UpAtPosition(position));
                return Vector3D.Distance(surfacePos, SurfaceCoordinates[index]) <= tolerance;
            }

            if (index < 0 || index >= Coordinates.Count)
                return false;

            return Vector3D.Distance(position, Coordinates[index]) <= tolerance;
        }

        public bool IsWithinDistance(Vector3D position, LanePoint point, double tolerance)
        {
            if (!PlanetRelative)
                return Vector3D.Distance(position, point.Position) <= tolerance;

            PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
            if (planet == null)
                return false;

            Vector3D surfacePos = planet.SurfaceCoordsAtPosition(planet.Center() + planet.UpAtPosition(position));
            return Vector3D.Distance(surfacePos, point.SurfacePosition) <= tolerance;
        }

        /// <summary>
        /// The points to travel along to get to the specified endpoint of this route.
        /// </summary>
        public List<LanePoint> GetLane(Node endpoint)
        {
            if (endpoint == StartNode)
                return _laneToStart ?? (_laneToStart = LaneBuilder.Build(this, true));

            return _laneToEnd ?? (_laneToEnd = LaneBuilder.Build(this, false));
        }

        public double GetNavigationDistance(Vector3D target, int index, bool isSurfacePos = false)
        {
            if (Coordinates.Count <= index && RouteType == RouteType.Standard)
                return -1;

            if (!PlanetRelative)
                return Vector3D.Distance(Coordinates[index], target);

            if (PlanetRelative && isSurfacePos)
                return Vector3D.Distance(SurfaceCoordinates[index], target);

            PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
            if (planet == null)
                return Vector3D.Distance(Coordinates[index], target);

            Vector3D targetSurfacePosition = planet.SurfaceCoordsAtPosition(planet.Center() + planet.UpAtPosition(target));
            return Vector3D.Distance(SurfaceCoordinates[index], targetSurfacePosition);
        }

        public Node GetNextNode(Node currentNode)
        {
            if (StartNode == currentNode)
                return EndNode;

            if (Bidirectional && EndNode == currentNode)
                return StartNode;

            return null;
        }

        public int GetClosestCoordinateIndex(Vector3D position)
        {
            if (Coordinates.Count < 1)
                return -1;

            int index = -1;

            double distance = double.MaxValue;
            for (int i = 0; i < Coordinates.Count; i++)
            {
                double distanceTemp = Vector3D.Distance(Coordinates[i], position);
                if (distanceTemp < distance)
                {
                    distance = distanceTemp;
                    index = i;
                }
            }

            return index;
        }

        public bool AppendCoordinate(Vector3D position)
        {
            if (PlanetRelative)
            {
                PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
                if (planet == null)
                    return false;

                Coordinates.Add(position);
                var direction = planet.UpAtPosition(position);
                PlanetRelativeCoordinates.Add(new PlanetRelativeCoordinate()
                {
                    Direction = direction,
                    Height = planet.AltitudeAtPosition(position, true),
                });
                SurfaceCoordinates.Add(planet.SurfaceCoordsAtPosition(planet.Center() + direction));
            }
            else
            {
                Coordinates.Add(position);
                WorldCoordinates.Add(position);
            }

            RouteType = RouteType.Standard;

            CalculateCost();
            return true;
        }

        public bool RemoveLastCoordinate()
        {
            if (Coordinates.Count == 0)
                return false;

            var index = Coordinates.Count - 1;

            Coordinates.RemoveAt(index);

            if (PlanetRelative)
            {
                PlanetRelativeCoordinates.RemoveAt(index);
                SurfaceCoordinates.RemoveAt(index);
            }
            else
                WorldCoordinates.RemoveAt(index);

            if (Coordinates.Count == 0)
                RouteType = RouteType.CoordinateTransition;

            CalculateCost();
            return true;
        }

        public bool SetCoordinateAtIndex(int index, Vector3D position)
        {
            if (index < 0 || index >= Coordinates.Count)
                return false;

            if (PlanetRelative)
            {
                PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
                if (planet == null)
                    return false;

                Coordinates[index] = position;
                var direction = planet.UpAtPosition(position);
                PlanetRelativeCoordinates[index] = new PlanetRelativeCoordinate()
                {
                    Direction = direction,
                    Height = planet.AltitudeAtPosition(position, true),
                };
                SurfaceCoordinates[index] = planet.SurfaceCoordsAtPosition(planet.Center() + direction);
            }
            else
            {
                Coordinates[index] = position;
                WorldCoordinates[index] = position;
            }

            CalculateCost();
            return true;
        }

        public void ClearAllCoordinates()
        {
            Coordinates.Clear();
            PlanetRelativeCoordinates.Clear();
            SurfaceCoordinates.Clear();
            WorldCoordinates.Clear();

            RouteType = RouteType.CoordinateTransition;

            CalculateCoordinates();
            CalculateCost();
        }

        private void OnRouteChanged(bool increment = true)
        {
            if (increment)
                PathManager.IncrementGraphRevision();
            InvalidateDependentPaths();

            foreach (var p in PlayerManager.Players)
                UpdateVisualization(p);
        }

        /// <summary>
        /// Position of a node used for the cost of a planet-relative route. Worldspace nodes have no surface position.
        /// </summary>
        private Vector3D GetNavigationPosition(Node node)
        {
            return node.PlanetRelative ? node.SurfacePosition : node.Position;
        }

        /// <summary>
        /// Discards the stored lanes. They are rebuilt when they are next needed.
        /// </summary>
        public void ClearLanes()
        {
            _laneToStart = null;
            _laneToEnd = null;
        }

        public bool CalculateCost(bool increment = true)
        {
            ClearLanes();

            if (StartNode == null || EndNode == null)
            {
                OnRouteChanged(increment);
                return false;
            }

            if (RouteType == RouteType.CoordinateTransition)
            {
                Cost = PlanetRelative ? Vector3D.Distance(GetNavigationPosition(StartNode), GetNavigationPosition(EndNode)) : Vector3D.Distance(StartNode.Position, EndNode.Position);
                OnRouteChanged(increment);
                return true;
            }

            if (Coordinates == null)
                return false;

            double cost = 0;
            Vector3D previousPosition = StartNode.Position;
            Vector3D previousSurfacePosition = PlanetRelative ? GetNavigationPosition(StartNode) : Vector3D.Zero;

            for (int i = 0; i < Coordinates.Count; i++)
            {
                cost += PlanetRelative ? GetNavigationDistance(previousSurfacePosition, i, true) : GetNavigationDistance(previousPosition, i);
                previousPosition = Coordinates[i];
                previousSurfacePosition = PlanetRelative ? SurfaceCoordinates[i] : Vector3D.Zero;
            }

            cost += PlanetRelative ? Vector3D.Distance(GetNavigationPosition(EndNode), previousSurfacePosition) : Vector3D.Distance(EndNode.Position, previousPosition);
            Cost = cost;

            OnRouteChanged(increment);
            return true;
        }

        public double CalculateCostFromIndexToEnd(int index, bool invertDirection = false)
        {
            if (index < 0 || index >= Coordinates.Count || StartNode == null || EndNode == null)
                return -1;

            double cost = 0;
            Vector3D previousPosition = Coordinates[index];
            Vector3D previousSurfacePosition = PlanetRelative ? SurfaceCoordinates[index] : Vector3D.Zero;

            if (invertDirection)
            {
                if (!Bidirectional)
                    return -1;

                for (int i = index - 1; i >= 0; i--)
                {
                    cost += PlanetRelative ? GetNavigationDistance(previousSurfacePosition, i, true) : GetNavigationDistance(previousPosition, i);
                    previousPosition = Coordinates[i];
                    previousSurfacePosition = PlanetRelative ? SurfaceCoordinates[i] : Vector3D.Zero;
                }

                cost += PlanetRelative ? Vector3D.Distance(GetNavigationPosition(StartNode), previousSurfacePosition) : Vector3D.Distance(StartNode.Position, previousPosition);
            }
            else
            {
                for (int i = index + 1; i < Coordinates.Count; i++)
                {
                    cost += PlanetRelative ? GetNavigationDistance(previousSurfacePosition, i, true) : GetNavigationDistance(previousPosition, i);
                    previousPosition = Coordinates[i];
                    previousSurfacePosition = PlanetRelative ? SurfaceCoordinates[i] : Vector3D.Zero;
                }

                cost += PlanetRelative ? Vector3D.Distance(GetNavigationPosition(EndNode), previousSurfacePosition) : Vector3D.Distance(EndNode.Position, previousPosition);
            }

            return cost;
        }

        public void RegisterPath(ShortestPath path)
        {
            _dependentPaths.Add(path);
        }

        public void UnregisterPath(ShortestPath path)
        {
            _dependentPaths.Remove(path);
        }

        public void InvalidateDependentPaths()
        {
            foreach (var path in _dependentPaths.ToList())
                path.Invalidate();
        }

        public bool HasTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
                return false;

            return _tags.Contains(tag);
        }

        public bool AddTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
                return false;

            if (!_tags.Add(tag))
                return false;

            OnTagsChanged();
            return true;
        }

        public bool RemoveTag(string tag)
        {
            if (string.IsNullOrWhiteSpace(tag))
                return false;

            if (!_tags.Remove(tag))
                return false;

            OnTagsChanged();
            return true;
        }

        public void ClearTags()
        {
            if (_tags.Count == 0)
                return;

            _tags.Clear();
            OnTagsChanged();
        }

        private void OnTagsChanged()
        {
            PathManager.IncrementGraphRevision();
            InvalidateDependentPaths();
        }

        public bool ConnectToClosestAvailableEndpoint(Node node)
        {
            if (node == null || (StartNode != null && EndNode != null))
                return false;

            if (node == StartNode || node == EndNode)
                return false;

            if (RouteType == RouteType.CoordinateTransition)
            {
                if (StartNode == null)
                {
                    if (node.AddRoute(RouteId, false))
                        return true;
                }
                else if (EndNode == null)
                {
                    if (node.AddRoute(RouteId, true))
                        return true;
                }
                else
                    return false;
            }

            if (Coordinates == null || Coordinates.Count == 0)
                return false;

            double distanceStart = Vector3D.Distance(Coordinates[0], node.Position);
            double distanceEnd = Vector3D.Distance(Coordinates[Coordinates.Count - 1], node.Position);

            if (StartNode == null && (EndNode != null || distanceStart <= distanceEnd))
            {
                if (node.AddRoute(RouteId, false))
                    return true;
            }

            else if (EndNode == null)
            {
                if (node.AddRoute(RouteId, true))
                    return true;
            }

            return false;
        }

        public void GetRouteOverview(StringBuilder sb, string indent = "")
        {
            sb.Append($"{indent}- {RouteId} ({(Active ? "Active" : "Inactive")}{(Resolved ? "" : ", Unresolved")})").AppendLine();
            sb.Append($"{indent}  - Start Node:               ").Append(StartNode != null ? StartNode.NodeId : "N/A").AppendLine();
            sb.Append($"{indent}  - End Node:                 ").Append(EndNode != null ? EndNode.NodeId : "N/A").AppendLine();
            sb.Append($"{indent}  - Route Type:               ").Append(RouteType).AppendLine();
            sb.Append($"{indent}  - Cost:                     ").Append(Math.Round(Cost, 0)).AppendLine();
            sb.Append($"{indent}  - Bidirectional:            ").Append(Bidirectional).AppendLine();
            sb.Append($"{indent}  - RequiresFlying:           ").Append(RequiresFlying).AppendLine();
            sb.Append($"{indent}  - Lane Offset:              ").Append($"{LaneOffset}m").AppendLine();
            sb.Append($"{indent}  - Lane Rotation:            ").Append(PlanetRelative ? "N/A" : $"{LaneRotation} degrees").AppendLine();
            sb.Append($"{indent}  - Coordinate Tolerance:     ").Append($"{RouteCoordinateTolerance}m").AppendLine();
            sb.Append($"{indent}  - Planet-Relative:          ").Append(PlanetRelative).AppendLine();
            sb.Append($"{indent}  - Tags:                     ").Append(string.Join(", ", _tags)).AppendLine();

            sb.Append($"{indent}  - Coordinates ({Coordinates.Count}):").AppendLine();
            for (int i = 0; i < Coordinates.Count; i++)
                sb.Append($"{indent}    - {VectorHelper.GetGPS($"Index - {i}", Coordinates[i])}").AppendLine();

            sb.AppendLine();
        }

        public void UpdateVisualization(PlayerEntity player)
        {
            var routeNavDataContainer = player.ProgressionData.RouteNavVisualization;

            if (routeNavDataContainer.Routes.ContainsKey(RouteId) && routeNavDataContainer.Routes[RouteId] != null)
            {
                foreach (var gps in routeNavDataContainer.Routes[RouteId])
                    MyVisualScriptLogicProvider.RemoveGPS(gps, player.Player.IdentityId);

                routeNavDataContainer.Routes[RouteId].Clear();
                routeNavDataContainer.Routes.Remove(RouteId);
            }

            if (!routeNavDataContainer.RouteNavRoutesVisualized)
                return;

            routeNavDataContainer.Routes[RouteId] = new List<string>();

            var color = Active ? RouteNavigationSystem.RouteColor : RouteNavigationSystem.RouteColorInactive;

            var description = new StringBuilder();
            description.Append("*** DO NOT RENAME ***").AppendLine().AppendLine();
            description.Append("/MES.RNAV.Visualize.Routes.false to turn off.").AppendLine().AppendLine();
            //GetRouteOverview(description);

            for (int i = 0; i < Coordinates.Count; i++)
            {
                var name = $"ROUTE: {RouteId} - {i} ({(Active ? "Active" : "Inactive")})";

                MyVisualScriptLogicProvider.AddGPS(name, description.ToString(), Coordinates[i], color, 0, player.Player.IdentityId);
                routeNavDataContainer.Routes[RouteId].Add(name);
            }
        }
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Logging;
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
            }
        }
        public RouteType RouteType;
        public double Cost;
        public bool Bidirectional;
        public bool RequiresFlying;

        public bool PlanetRelative;
        public string PlanetName;

        public List<Vector3D> Coordinates = new List<Vector3D>();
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

        public Route(string routeId)
        {
            RouteId = routeId;
            RouteType = RouteType.CoordinateTransition;
            Bidirectional = true;
            RequiresFlying = false;
            PlanetName = "";
        }

        public Route(RouteDefinition definition)
        {
            RouteId = definition.RouteId;
            Active = definition.Active;
            RouteType = definition.Type;
            Bidirectional = definition.Bidirectional;
            RequiresFlying = definition.RequiresFlying;
            PlanetName = definition.PlanetName ?? "";
            PlanetRelative = PlanetName != "";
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

        public bool CalculateCoordinates()
        {
            Coordinates.Clear();

            if (!PlanetRelative)
            {
                if (WorldCoordinates.Count != 0)
                {
                    SpawnLogger.Write($"'{RouteId}' is a planetary route (PlanetName not empty) but defines WorldCoordinates.", SpawnerDebugEnum.Error);
                    return false;
                }

                PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
                if (planet == null)
                {
                    SpawnLogger.Write($"Could not find planet defined in {RouteId}. Cannot normalize coordinates.", SpawnerDebugEnum.Error);
                    return false;
                }

                foreach (var c in PlanetRelativeCoordinates)
                    Coordinates.Add(planet.SurfaceCoordsAtPosition(planet.Center() + c.Direction) + c.Direction * c.Height);
            }
            else
            {
                if (PlanetRelativeCoordinates.Count != 0)
                {
                    SpawnLogger.Write($"'{RouteId}' is a worldspace route (PlanetName is empty) but defines PlanetRelativeCoordinates.", SpawnerDebugEnum.Error);
                    return false;
                }

                foreach (var c in WorldCoordinates)
                    Coordinates.Add(c);
            }

            return true;
        }

        public Node GetNextNode(Node currentNode)
        {
            if (StartNode == currentNode)
                return EndNode;

            if (Bidirectional && EndNode == currentNode)
                return StartNode;

            return null;
        }

        public double CalculateCostFromIndexToEnd(int index, bool invertDirection = false)
        {
            double cost = 0;
            Vector3D previousPosition = Coordinates[index];

            if (invertDirection)
            {
                if (!Bidirectional)
                    return -1;

                for (int i = index - 1; i >= 0; i--)
                {
                    cost += Vector3D.Distance(previousPosition, Coordinates[i]);
                    previousPosition = Coordinates[i];
                }
                cost += Vector3D.Distance(previousPosition, StartNode.Position);
            }
            else
            {
                for (int i = index + 1; i < Coordinates.Count; i++)
                {
                    cost += Vector3D.Distance(previousPosition, Coordinates[i]);
                    previousPosition = Coordinates[i];
                }
                cost += Vector3D.Distance(previousPosition, EndNode.Position);
            }

            return cost;
        }

        public int GetNextCoordinateIndex(int currentIndex, Node endpoint)
        {
            if (endpoint == EndNode)
            {
                int next = currentIndex + 1;
                return next < Coordinates.Count ? next : -1;
            }

            if (endpoint == StartNode && Bidirectional)
            {
                int next = currentIndex - 1;
                return next >= 0 ? next : -1;
            }

            return -1;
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

        public void GetRouteOverview(StringBuilder sb)
        {
            sb.Append($"- {RouteId} ({(Active ? "Active" : "Inactive")})").AppendLine();
            sb.Append($"  - Start Node:               ").Append(StartNode.NodeId).AppendLine();
            sb.Append($"  - End Node:                 ").Append(EndNode.NodeId).AppendLine();
            sb.Append($"  - Route Type:               ").Append(RouteType).AppendLine();
            sb.Append($"  - Cost:                     ").Append(Cost).AppendLine();
            sb.Append($"  - Bidirectional:            ").Append(Bidirectional).AppendLine();
            sb.Append($"  - RequiresFlying:           ").Append(RequiresFlying).AppendLine();
            sb.Append($"  - Planet-Relative:          ").Append(PlanetRelative).AppendLine();
            sb.Append($"  - Tags:                     ").Append(string.Join(", ", _tags)).AppendLine();

            sb.Append($"  - Coordinates ({Coordinates.Count}):").AppendLine();
            for (int i = 0; i < Coordinates.Count; i++)
                sb.Append($"    - {VectorHelper.GetGPS($"Index: {i}", Coordinates[i])}").AppendLine();
        }
    }
}
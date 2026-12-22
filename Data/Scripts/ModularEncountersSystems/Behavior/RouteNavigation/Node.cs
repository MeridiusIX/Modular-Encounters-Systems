using System;
using System.Collections.Generic;
using System.Linq;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.Logging;
using VRageMath;

namespace ModularEncountersSystems.Behavior
{
    public class Node : IPathDependency
    {
        public string NodeId;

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
        public double Radius;

        public string PlanetName;

        public Vector3D Position;
        private Vector3D _direction;
        private double _height;
        private Vector3D _worldCoordinate;

        public List<string> IncomingRouteIds = new List<string>();
        public List<Route> IncomingRoutes = new List<Route>();

        public List<string> OutgoingRouteIds = new List<string>();
        public List<Route> OutgoingRoutes = new List<Route>();

        public Dictionary<Node, Dictionary<string, ShortestPath>> Destinations = new Dictionary<Node, Dictionary<string, ShortestPath>>();

        private HashSet<string> _tags = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        public IEnumerable<string> Tags
        {
            get { return _tags; }
        }

        private HashSet<ShortestPath> _dependentPaths = new HashSet<ShortestPath>();

        public Node(NodeDefinition definition)
        {
            NodeId = definition.NodeId;
            Active = definition.Active;
            Radius = definition.Radius;

            PlanetName = definition.PlanetName ?? "";
            _height = definition.Height;

            if (definition.Direction != null)
                _direction = new Vector3D(definition.Direction.X, definition.Direction.Y, definition.Direction.Z);

            if (definition.WorldCoordinate != null)
                _worldCoordinate = new Vector3D(definition.WorldCoordinate.X, definition.WorldCoordinate.Y, definition.WorldCoordinate.Z);

            IncomingRouteIds = definition.IncomingRoutes ?? new List<string>();
            OutgoingRouteIds = definition.OutgoingRoutes ?? new List<string>();

            _tags = new HashSet<string>(definition.Tags ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
        }

        public bool CalculatePosition()
        {
            Position = Vector3D.Zero;

            if (string.IsNullOrEmpty(PlanetName))
            {
                if (_worldCoordinate != null)
                {
                    SpawnLogger.Write($"'{NodeId}' is a planetary node (PlanetName not empty) but defines a WorldCoordinate.", SpawnerDebugEnum.Error);
                    return false;
                }

                PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
                if (planet == null)
                {
                    SpawnLogger.Write($"Could not find planet defined in {NodeId}. Cannot normalize coordinate.", SpawnerDebugEnum.Error);
                    return false;
                }

                Position = planet.SurfaceCoordsAtPosition(planet.Center() + _direction) + _direction * _height;
            }
            else
            {
                if (_direction != null || _height != 0)
                {
                    SpawnLogger.Write($"'{NodeId}' is a worldspace node (PlanetName is empty) but defines Direction and / or Height.", SpawnerDebugEnum.Error);
                    return false;
                }

                Position = _worldCoordinate;
            }

            return true;
        }

        public void RegisterPath(ShortestPath path)
        {
            _dependentPaths.Add(path);
        }

        public void UnregisterPath(ShortestPath path)
        {
            _dependentPaths.Remove(path);
        }

        public void RemoveCachedPath(ShortestPath path)
        {
            Dictionary<string, ShortestPath> paths;

            if (!Destinations.TryGetValue(path.Endpoint, out paths))
                return;

            ShortestPath cachedPath;

            if (paths.TryGetValue(path.CacheKey, out cachedPath) && cachedPath == path)
            {
                paths.Remove(path.CacheKey);

                if (paths.Count == 0)
                    Destinations.Remove(path.Endpoint);
            }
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
    }
}
using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Logging;
using Sandbox.Game;
using Sandbox.ModAPI;
using VRageMath;

namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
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

                foreach (var p in PlayerManager.Players)
                    UpdateVisualization(p);
            }
        }
        /// <summary>
        /// False if the position could not be determined, for example because the planet is not in the world. Encounters ignore it in that case.
        /// </summary>
        public bool Resolved { get; private set; } = true;

        public double Radius;
        public double NodeReservationDistance = 100;

        public bool PlanetRelative
        {
            get { return !string.IsNullOrWhiteSpace(PlanetName); }
        }
        public string PlanetName;

        public Vector3D Position;
        public Vector3D SurfacePosition;
        public Vector3D Direction;
        public double Height;
        public Vector3D WorldCoordinate;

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

        private List<NodeReservation> _reservations = new List<NodeReservation>();

        public Node(string nodeId)
        {
            NodeId = nodeId;
            Radius = 20;
            PlanetName = "";
        }

        public Node(NodeDefinition definition)
        {
            NodeId = definition.NodeId;
            _active = definition.Active;
            Radius = definition.Radius;
            NodeReservationDistance = definition.NodeReservationDistance;

            PlanetName = definition.PlanetName ?? "";
            Height = definition.Height;

            if (definition.Direction != null)
                Direction = new Vector3D(definition.Direction.X, definition.Direction.Y, definition.Direction.Z);

            if (definition.WorldCoordinate != null)
                WorldCoordinate = new Vector3D(definition.WorldCoordinate.X, definition.WorldCoordinate.Y, definition.WorldCoordinate.Z);

            IncomingRouteIds = definition.IncomingRoutes ?? new List<string>();
            OutgoingRouteIds = definition.OutgoingRoutes ?? new List<string>();

            _tags = new HashSet<string>(definition.Tags ?? new List<string>(), StringComparer.OrdinalIgnoreCase);
        }

        public bool CalculatePosition()
        {
            Resolved = false;
            Position = Vector3D.Zero;
            SurfacePosition = Vector3D.Zero;

            if (PlanetRelative)
            {
                if (WorldCoordinate != Vector3D.Zero)
                {
                    SpawnLogger.Write($"'{NodeId}' is a planetary node but defines a WorldCoordinate.", SpawnerDebugEnum.Error, true);
                    return false;
                }

                PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
                if (planet == null)
                {
                    SpawnLogger.Write($"Could not find planet defined in {NodeId}. Cannot normalize coordinate.", SpawnerDebugEnum.Error, true);
                    return false;
                }

                var surfaceCoord = planet.SurfaceCoordsAtPosition(planet.Center() + Direction);
                Position = planet.SurfaceCoordsAtPosition(planet.Center() + Direction, true) + Direction * Height; // Height is measured from the terrain, even underwater
                SurfacePosition = surfaceCoord;
            }
            else
            {
                if (Direction != Vector3D.Zero || Height != 0)
                {
                    SpawnLogger.Write($"'{NodeId}' is a worldspace node but defines Direction and/or Height.", SpawnerDebugEnum.Error, true);
                    return false;
                }

                Position = WorldCoordinate;
            }

            Resolved = true;

            foreach (var p in PlayerManager.Players)
                UpdateVisualization(p);

            return true;
        }

        public bool IsWithinDistance(Vector3D position, double tolerance)
        {
            if (PlanetRelative)
            {
                PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
                if (planet == null)
                    return false;

                var surfacePos = planet.SurfaceCoordsAtPosition(planet.Center() + planet.UpAtPosition(position));
                return Vector3D.Distance(surfacePos, SurfacePosition) <= tolerance;
            }

            return Vector3D.Distance(position, Position) <= tolerance;
        }

        public double GetNavigationDistance(Vector3D target, bool isSurfacePos = false)
        {
            if (!PlanetRelative)
                return Vector3D.Distance(Position, target);

            if (PlanetRelative && isSurfacePos)
                return Vector3D.Distance(SurfacePosition, target);

            PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
            if (planet == null)
                return Vector3D.Distance(Position, target);

            Vector3D targetSurfacePosition = planet.SurfaceCoordsAtPosition(planet.Center() + planet.UpAtPosition(target));
            return Vector3D.Distance(SurfacePosition, targetSurfacePosition);
        }

        public List<bool> ResolveRoutes()
        {
            IncomingRoutes.Clear();
            OutgoingRoutes.Clear();

            List<bool> results = new List<bool>();

            foreach (var inc in IncomingRouteIds)
            {
                var route = RouteManager.GetRoute(inc);
                if (route != null)
                {
                    IncomingRoutes.Add(route);
                    results.Add(true);
                }
                else
                    results.Add(false);
            }

            foreach (var outg in OutgoingRouteIds)
            {
                var route = RouteManager.GetRoute(outg);
                if (route != null)
                {
                    OutgoingRoutes.Add(route);
                    results.Add(true);
                }
                else
                    results.Add(false);
            }

            return results;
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

        public bool ConvertToPlanetRelative()
        {
            var planet = PlanetManager.GetNearestPlanet(Position);
            if (planet == null)
                return false;

            PlanetName = planet.Planet.Generator.Id.SubtypeName;
            Direction = planet.UpAtPosition(Position);
            Height = planet.AltitudeAtPosition(Position, true);
            SurfacePosition = planet.SurfaceCoordsAtPosition(planet.Center() + Direction);
            WorldCoordinate = Vector3D.Zero;

            return true;
        }

        public void ConvertToWorldspace()
        {
            PlanetName = "";
            WorldCoordinate = Position;
            Direction = Vector3D.Zero;
            Height = 0;
            SurfacePosition = Vector3D.Zero;
        }

        public bool SetPosition(Vector3D position)
        {
            if (Position == position)
                return true;

            if (PlanetRelative)
            {
                PlanetEntity planet = PlanetManager.GetPlanetWithName(PlanetName);
                if (planet == null)
                    return false;

                Position = position;
                Direction = planet.UpAtPosition(position);
                Height = planet.AltitudeAtPosition(position, true);
                SurfacePosition = planet.SurfaceCoordsAtPosition(planet.Center() + Direction);
            }
            else
            {
                Position = position;
                WorldCoordinate = position;
            }

            Resolved = true;
            RecalculateConnectedRouteCosts();

            foreach (var p in PlayerManager.Players)
                UpdateVisualization(p);

            return true;
        }

        public bool AddRoute(string routeId, bool incoming = true)
        {
            if (string.IsNullOrWhiteSpace(routeId))
                return false;

            Route route = RouteManager.GetRoute(routeId);
            if (route == null)
                return false;

            if (route.StartNode == this || route.EndNode == this)
                return false;

            if (IncomingRouteIds.Contains(routeId) || OutgoingRouteIds.Contains(routeId))
                return false;

            if (incoming)
            {
                IncomingRouteIds.Add(routeId);
                IncomingRoutes.Add(route);
                route.EndNode = this;
                route.CalculateCost(false);
            }
            else
            {
                OutgoingRouteIds.Add(routeId);
                OutgoingRoutes.Add(route);
                route.StartNode = this;
                route.CalculateCost(false);
            }

            OnRoutesChanged();
            return true;
        }

        public bool RemoveRoute(string routeId, bool incoming = true, bool increment = true)
        {
            Route route = RouteManager.GetRoute(routeId);
            if (route == null)
                return false;

            bool removed;

            if (incoming)
            {
                removed = IncomingRouteIds.Remove(routeId);
                removed |= IncomingRoutes.Remove(route);

                if (route.EndNode == this)
                {
                    route.EndNode = null;
                    route.CalculateCost(increment ? true : removed);
                }
            }
            else
            {
                removed = OutgoingRouteIds.Remove(routeId);
                removed |= OutgoingRoutes.Remove(route);

                if (route.StartNode == this)
                {
                    route.StartNode = null;
                    route.CalculateCost(increment ? true : removed);
                }
            }

            if (removed)
                OnRoutesChanged(increment);

            return removed;
        }

        public void ClearRoutes(bool incoming)
        {
            if (incoming)
            {
                if (IncomingRoutes.Count == 0 && IncomingRouteIds.Count == 0)
                    return;

                foreach (Route route in IncomingRoutes.ToList())
                    RemoveRoute(route.RouteId, true, false);

                IncomingRouteIds.Clear();
                IncomingRoutes.Clear();
            }
            else
            {
                if (OutgoingRoutes.Count == 0 && OutgoingRouteIds.Count == 0)
                    return;

                foreach (Route route in OutgoingRoutes.ToList())
                    RemoveRoute(route.RouteId, false, false);

                OutgoingRouteIds.Clear();
                OutgoingRoutes.Clear();
            }

            OnRoutesChanged();
        }

        public void RecalculateConnectedRouteCosts()
        {
            foreach (var inc in IncomingRoutes)
                inc.CalculateCost(false);
            foreach (var outg in OutgoingRoutes)
                outg.CalculateCost(false);

            OnRoutesChanged(true);
        }

        /// <summary>
        /// Adds an encounter to the reservations of this node. Encounters already at the node go before those with priority, which go before all others.
        /// </summary>
        public NodeReservation AddReservation(IBehavior behavior, bool priority, bool arrived)
        {
            UpdateReservations();

            var reservation = new NodeReservation(this, behavior, priority, arrived);
            int index = 0;

            if (_reservations.Count > 0)
            {
                // Only an encounter that is already at the node takes it from one that is still on its way.
                if (arrived && !_reservations[0].Arrived)
                    _reservations[0].GrantedTime = null;
                else
                    index = 1;
            }

            while (index < _reservations.Count && _reservations[index].Rank <= reservation.Rank)
                index++;

            _reservations.Insert(index, reservation);
            UpdateReservations();

            return reservation;
        }

        public void RemoveReservation(NodeReservation reservation)
        {
            _reservations.Remove(reservation);
            UpdateReservations();
        }

        public bool HasReservation(NodeReservation reservation)
        {
            return _reservations.Contains(reservation);
        }

        public bool IsHeldBy(NodeReservation reservation)
        {
            UpdateReservations();
            return _reservations.Count > 0 && _reservations[0] == reservation;
        }

        public string GetReservationStatus(NodeReservation reservation)
        {
            int index = _reservations.IndexOf(reservation);
            if (index < 0)
                return "None";

            string status = index > 0 ? $"Waiting ({index} of {_reservations.Count - 1})" : reservation.LeavingTime != null ? "Leaving" : reservation.Arrived ? "At Node" : "Approaching";
            return reservation.Priority ? status + ", Priority" : status;
        }

        private void UpdateReservations()
        {
            _reservations.RemoveAll(r => r.Behavior.IsClosed() || !r.Behavior.IsAIReady());

            DateTime now = MyAPIGateway.Session.GameDateTime;
            if (_reservations.Count > 1 && _reservations[0].HasTimedOut(now))
            {
                BehaviorLogger.Write($"{_reservations[0].Behavior.CurrentGrid?.GridName}: Lost node '{NodeId}' after taking too long.", BehaviorDebugEnum.AutoPilot);
                _reservations.RemoveAt(0);
            }

            if (_reservations.Count > 0 && _reservations[0].GrantedTime == null)
                _reservations[0].GrantedTime = now;
        }

        public void ClearConnectedLanes()
        {
            foreach (var inc in IncomingRoutes)
                inc.ClearLanes();
            foreach (var outg in OutgoingRoutes)
                outg.ClearLanes();
        }

        private void OnRoutesChanged(bool increment = true)
        {
            if (increment)
                PathManager.IncrementGraphRevision();
            InvalidateDependentPaths();
        }

        public void GetNodeOverview(StringBuilder sb, string indent = "")
        {
            sb.Append($"{indent}- {NodeId} ({(Active ? "Active" : "Inactive")}{(Resolved ? "" : ", Unresolved")})").AppendLine();
            sb.Append($"{indent}  - Radius:                   ").Append($"{Radius}m").AppendLine();
            sb.Append($"{indent}  - Reservation Distance:     ").Append($"{NodeReservationDistance}m").AppendLine();
            sb.Append($"{indent}  - Resolved Position:        ").Append(VectorHelper.GetGPS(NodeId, Position)).AppendLine();
            sb.Append($"{indent}  - Planet-Relative:          ").Append(PlanetName != "" ? PlanetName : "No").AppendLine();
            sb.Append($"{indent}  - Tags:                     ").Append(string.Join(", ", _tags)).AppendLine();

            if (IncomingRoutes.Count > 0)
                sb.Append($"{indent}  - Incoming Routes:          ").Append(string.Join(", ", IncomingRoutes.Select(route => route.Active ? route.RouteId : $"{route.RouteId} (Inactive)"))).AppendLine();

            if (OutgoingRoutes.Count > 0)
                sb.Append($"{indent}  - Outgoing Routes:          ").Append(string.Join(", ", OutgoingRoutes.Select(route => route.Active ? route.RouteId : $"{route.RouteId} (Inactive)"))).AppendLine();

            UpdateReservations();
            sb.Append($"{indent}  - Reservations ({_reservations.Count}):").AppendLine();
            foreach (var reservation in _reservations)
                sb.Append($"{indent}    - {reservation.Behavior.CurrentGrid?.GridName} ({GetReservationStatus(reservation)})").AppendLine();

            sb.Append($"{indent}  - Destinations ({Destinations.Count}):").AppendLine();
            foreach (var dest in Destinations)
                sb.Append($"{indent}    - {dest.Key.NodeId} ({dest.Value.Count} Paths)").AppendLine();

            sb.AppendLine();
        }

        public void UpdateVisualization(PlayerEntity player)
        {
            var routeNavDataContainer = player.ProgressionData.RouteNavVisualization;

            if (routeNavDataContainer.Nodes.ContainsKey(NodeId))
            {
                MyVisualScriptLogicProvider.RemoveGPS(routeNavDataContainer.Nodes[NodeId], player.Player.IdentityId);
                routeNavDataContainer.Nodes.Remove(NodeId);
            }

            if (!routeNavDataContainer.RouteNavNodesVisualized || !Resolved)
                return;

            var color = Active ? RouteNavigationSystem.NodeColor : RouteNavigationSystem.NodeColorInactive;
            var name = $"NODE: {NodeId} ({(Active ? "Active" : "Inactive")})";

            var description = new StringBuilder();
            description.Append("*** DO NOT RENAME ***").AppendLine().AppendLine();
            description.Append("/MES.RNAV.Visualize.Nodes.false to turn off.").AppendLine().AppendLine();
            //GetNodeOverview(description);

            MyVisualScriptLogicProvider.AddGPSObjective(name, description.ToString(), Position, color, 0, player.Player.IdentityId);

            routeNavDataContainer.Nodes[NodeId] = name;
        }
    }
}
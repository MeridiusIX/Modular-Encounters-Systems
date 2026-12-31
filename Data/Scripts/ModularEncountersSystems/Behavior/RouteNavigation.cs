using ModularEncountersSystems.Behavior.Subsystems.AutoPilot;
using ModularEncountersSystems.Core;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Logging;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Text;
using VRageMath;
using static ModularEncountersSystems.Behavior.Subsystems.AutoPilot.PathManager;

namespace ModularEncountersSystems.Behavior
{
    public class RouteNavigation : IBehaviorSubClass
    {
        private enum NavigationStage
        {
            Uninitialized,
            NoDestination,
            ApproachingNetwork,
            FollowingRoute,
            FollowingPath,
            AtDestination
        }

        private IBehavior _behavior;
        private BehaviorSubclass _subClass;
        private string _defaultWeaponProfile;

        private NavigationStage _stage;

        private Node _currentNode;
        private bool _approachingNode;
        private Node _destinationNode;
        private Node _nextDestinationNode;

        private Route _entryRoute;
        private int _entryCoordinateIndex;
        private Node _entryEndpoint;

        private ShortestPath _currentPath;
        private Route _currentRoute;

        private List<LanePoint> _lane;
        private int _laneIndex;

        private NodeReservation _reservation; // The node the encounter holds or waits for
        private bool _waitingForNode;

        private DateTime _waitTime;

        private DateTime _noDestinationTimeout;

        private DateTime _destinationReachedTime;
        private const double RetreatDelaySeconds = 10;

        public BehaviorSubclass SubClass
        {
            get { return _subClass; }
            set { _subClass = value; }
        }

        public string DefaultWeaponProfile
        {
            get { return _defaultWeaponProfile; }
        }
        public double MinAltitude
        {
            get { return _behavior.AutoPilot.State.MinAltitudeOverride != -1 ? _behavior.AutoPilot.State.MinAltitudeOverride : _behavior.AutoPilot.Data.MinimumPlanetAltitude; }
        }
        public double IdealAltitude
        {
            get { return _behavior.AutoPilot.Data.IdealPlanetAltitude; }
        }

        // MES Logic Tags
        public string DestinationNodeId
        {
            get
            {
                return !string.IsNullOrWhiteSpace(_behavior.AutoPilot.State.DestinationNodeIdOverride) ? _behavior.AutoPilot.State.DestinationNodeIdOverride : TextVariableHelper.ProcessTextVariables(_behavior.CurrentGrid.Npc.DestinationNodeId, _behavior.CurrentGrid.Npc);
            }
        }
        public string NextDestinationNodeId
        {
            get
            {
                return !string.IsNullOrWhiteSpace(_behavior.AutoPilot.State.NextDestinationNodeIdOverride) ? _behavior.AutoPilot.State.NextDestinationNodeIdOverride : TextVariableHelper.ProcessTextVariables(_behavior.CurrentGrid.Npc.NextDestinationNodeId, _behavior.CurrentGrid.Npc);
            }
        }
        public string SpawnNodeId { get { return _behavior.CurrentGrid.Npc.SpawnNodeId; } }
        public bool CanNavigateFlyingRoutes { get { return _behavior.AutoPilot.State.CanNavigateFlyingRoutesOverride.Active ? _behavior.AutoPilot.State.CanNavigateFlyingRoutesOverride.Value : _behavior.AutoPilot.Data.CanNavigateFlyingRoutes; } }
        public bool HasNodePriority { get { return _behavior.AutoPilot.Data.HasNodePriority; } }
        public List<string> RequiredTags
        {
            get
            {
                List<string> tags = _behavior.AutoPilot.State.RequiredRouteNavigationTagsOverride.Active
                    ? _behavior.AutoPilot.State.RequiredRouteNavigationTagsOverride.Value
                    : _behavior.AutoPilot.Data.RequiredTags;

                return tags ?? new List<string>();
            }
        }
        public List<string> ExcludedTags
        {
            get
            {
                List<string> tags = _behavior.AutoPilot.State.ExcludedRouteNavigationTagsOverride.Active
                    ? _behavior.AutoPilot.State.ExcludedRouteNavigationTagsOverride.Value
                    : _behavior.AutoPilot.Data.ExcludedTags;

                return tags ?? new List<string>();
            }
        }

        public RouteNavigation(IBehavior behavior)
        {
            _subClass = BehaviorSubclass.RouteNavigation;
            _behavior = behavior;

            _defaultWeaponProfile = "MES-Weapons-GenericStandard";

            _stage = NavigationStage.Uninitialized;
            _waitTime = MyAPIGateway.Session.GameDateTime;
        }

        /// <summary>
        /// The central behavior loop.
        /// </summary>
        public void ProcessBehavior()
        {
            if (!MES_SessionCore.IsServer)
                return;

            UpdateNodeReservation();

            if (_behavior.Mode != BehaviorMode.Retreat && _behavior.BehaviorSettings.DoRetreat)
            {
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.Retreat);
                _behavior.AutoPilot.ActivateAutoPilot(
                    _behavior.RemoteControl.GetPosition(),
                    NewAutoPilotMode.RotateToWaypoint |
                    NewAutoPilotMode.LevelWithGravity |
                    NewAutoPilotMode.ThrustForward
                );

                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Initiating retreat.", BehaviorDebugEnum.AutoPilot);
                return;
            }

            if (_behavior.Mode == BehaviorMode.Retreat)
            {
                if (_behavior.Despawn.NearestPlayer?.Player?.Controller?.ControlledEntity?.Entity != null)
                {
                    _behavior.AutoPilot.SetInitialWaypoint(VectorHelper.GetDirectionAwayFromTarget(_behavior.RemoteControl.GetPosition(), _behavior.Despawn.NearestPlayer.GetPosition()) * 1000 + _behavior.RemoteControl.GetPosition());
                    return;
                }
            }

            if (_behavior.Mode == BehaviorMode.Init)
            {
                InitializeNavigation();
                return;
            }

            // The behavior mode is saved with the world but the navigation stage is not. Rejoin the network from the current position after loading.
            if (_stage == NavigationStage.Uninitialized && _behavior.Mode != BehaviorMode.Retreat)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Resuming Route Navigation from current position.", BehaviorDebugEnum.AutoPilot);
                InitializeNavigation();
                return;
            }

            if (_behavior.Mode == BehaviorMode.Idle && _stage == NavigationStage.NoDestination && _destinationNode == null && !_behavior.BehaviorActionA)
            {
                if (NodeManager.GetNode(DestinationNodeId) != null)
                {
                    InitializeNavigation();
                    return;
                }

                TimeSpan elapsed = MyAPIGateway.Session.GameDateTime - _noDestinationTimeout;
                if (elapsed.TotalSeconds > 60)
                {
                    BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Destination could not be resolved within 60 seconds. Initiating retreat.", BehaviorDebugEnum.AutoPilot);
                    _behavior.ChangeCoreBehaviorMode(BehaviorMode.Retreat);
                    _behavior.AutoPilot.ActivateAutoPilot(
                        _behavior.RemoteControl.GetPosition(),
                        NewAutoPilotMode.RotateToWaypoint |
                        NewAutoPilotMode.LevelWithGravity |
                        NewAutoPilotMode.ThrustForward
                    );
                    return;
                }

                return;
            }

            // Resetting the network replaces all nodes.
            if (_destinationNode != null && (_destinationNode.NodeId != DestinationNodeId || NodeManager.GetNode(DestinationNodeId) != _destinationNode))
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Detected change in destination. Re-initializing.", BehaviorDebugEnum.AutoPilot);
                InitializeNavigation();
                return;
            }

            // Wait at the final destination before retreating, in case a new destination is set in the meantime.
            if (_behavior.Mode == BehaviorMode.Idle && _stage == NavigationStage.AtDestination && !_behavior.BehaviorActionA)
            {
                if (TrySetNextDestination())
                    return;

                TimeSpan elapsed = MyAPIGateway.Session.GameDateTime - _destinationReachedTime;
                if (elapsed.TotalSeconds < RetreatDelaySeconds)
                    return;

                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: No new destination set within {RetreatDelaySeconds} seconds. Initiating retreat.", BehaviorDebugEnum.AutoPilot);
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.Retreat);
                _behavior.AutoPilot.ActivateAutoPilot(
                    _behavior.RemoteControl.GetPosition(),
                    NewAutoPilotMode.RotateToWaypoint |
                    NewAutoPilotMode.LevelWithGravity |
                    NewAutoPilotMode.ThrustForward
                );
                return;
            }

            if ((_behavior.Mode == BehaviorMode.ApproachTarget || _behavior.Mode == BehaviorMode.EngageTarget) && !_behavior.AutoPilot.Targeting.HasTarget())
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Lost target. Returning to the network.", BehaviorDebugEnum.AutoPilot);
                InitializeNavigation();
                return;
            }

            if (_behavior.Mode == BehaviorMode.ApproachWaypoint)
            {
                ProcessWaypointApproach();
            }

            if (_behavior.Mode == BehaviorMode.ApproachTarget)
            {
                bool inRange = false;

                if (!_behavior.AutoPilot.InGravity() && _behavior.AutoPilot.DistanceToTargetWaypoint < _behavior.AutoPilot.Data.EngageDistanceSpace)
                    inRange = true;

                if (_behavior.AutoPilot.InGravity() && _behavior.AutoPilot.DistanceToTargetWaypoint < _behavior.AutoPilot.Data.EngageDistancePlanet)
                    inRange = true;

                if (!inRange)
                    return;

                _behavior.AutoPilot.ActivateAutoPilot(
                    _behavior.RemoteControl.GetPosition(),
                    NewAutoPilotMode.RotateToTarget |
                    NewAutoPilotMode.LevelWithGravity |
                    NewAutoPilotMode.WaypointFromTarget
                );

                _behavior.ChangeCoreBehaviorMode(BehaviorMode.EngageTarget);
                _behavior.BehaviorTriggerA = true;

                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Approaching target.", BehaviorDebugEnum.AutoPilot);
            }

            if (_behavior.Mode == BehaviorMode.EngageTarget)
            {
                bool outOfRange = false;

                if (!_behavior.AutoPilot.InGravity() && _behavior.AutoPilot.DistanceToTargetWaypoint > _behavior.AutoPilot.Data.DisengageDistanceSpace)
                    outOfRange = true;

                if (_behavior.AutoPilot.InGravity() && _behavior.AutoPilot.DistanceToTargetWaypoint > _behavior.AutoPilot.Data.DisengageDistancePlanet)
                    outOfRange = true;

                if (!outOfRange)
                    return;

                _behavior.AutoPilot.ActivateAutoPilot(
                    _behavior.RemoteControl.GetPosition(),
                    NewAutoPilotMode.RotateToWaypoint |
                    NewAutoPilotMode.LevelWithGravity |
                    NewAutoPilotMode.ThrustForward |
                    NewAutoPilotMode.WaypointFromTarget
                );

                _behavior.ChangeCoreBehaviorMode(BehaviorMode.ApproachTarget);
                _behavior.BehaviorTriggerB = true;

                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Engaging target.", BehaviorDebugEnum.AutoPilot);
            }

            if (_behavior.Mode == BehaviorMode.WaitAtWaypoint)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Waiting at waypoint.", BehaviorDebugEnum.AutoPilot);
                TimeSpan elapsed = MyAPIGateway.Session.GameDateTime - _waitTime;

                if (elapsed.TotalSeconds < _behavior.AutoPilot.Data.WaypointWaitTimeTrigger)
                    return;

                _behavior.BehaviorTriggerD = true;

                ResumeNavigationStage();
            }

            if (_behavior.BehaviorActionA && _behavior.Mode != BehaviorMode.Retreat)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: BehaviorActionA detected.", BehaviorDebugEnum.AutoPilot);
                _behavior.BehaviorActionA = false;
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.WaitAtWaypoint);
                _behavior.AutoPilot.ActivateAutoPilot(_behavior.RemoteControl.GetPosition(), NewAutoPilotMode.LevelWithGravity);
                _waitTime = MyAPIGateway.Session.GameDateTime;
                _noDestinationTimeout = MyAPIGateway.Session.GameDateTime;
                _behavior.BehaviorTriggerC = true;
            }
        }

        /// <summary>
        /// Continues with the current navigation stage after an interruption.
        /// </summary>
        private void ResumeNavigationStage()
        {
            _waitingForNode = false;
            _behavior.ChangeCoreBehaviorMode(BehaviorMode.ApproachWaypoint);

            switch (_stage)
            {
                case NavigationStage.NoDestination:
                case NavigationStage.AtDestination:
                    _behavior.ChangeCoreBehaviorMode(BehaviorMode.Idle);
                    break;

                case NavigationStage.ApproachingNetwork:
                    if (_entryRoute != null)
                        ActivateWaypoint(GetAdjustedWaypointPosition(_entryRoute, _entryCoordinateIndex));
                    else
                        ActivateWaypoint(GetAdjustedWaypointPosition(_currentNode));
                    break;

                case NavigationStage.FollowingRoute:
                    if (_approachingNode)
                        ActivateWaypoint(GetAdjustedWaypointPosition(_entryEndpoint));
                    else
                        ActivateWaypoint(GetAdjustedWaypointPosition(_entryRoute, _lane[_laneIndex]));
                    break;

                case NavigationStage.FollowingPath:
                    if (_approachingNode)
                        ActivateWaypoint(GetAdjustedWaypointPosition(_entryEndpoint));
                    else if (_currentRoute != null)
                        ActivateWaypoint(GetAdjustedWaypointPosition(_currentRoute, _lane[_laneIndex]));
                    else
                        AdvanceAlongPath();
                    break;
            }
        }

        /// <summary>
        /// The initialization of the behavior. Processes the destination and spawn nodes, the entrypoint if the encounter did not spawn on a node.
        /// </summary>
        /// <param name="startNode">The node the encounter is currently at. If null, it first flies to the spawn node or the closest network entry point.</param>
        private void InitializeNavigation(Node startNode = null)
        {
            BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Initializing Route Navigation.", BehaviorDebugEnum.AutoPilot);

            if (startNode == null)
                LeaveReservedNode();

            _currentNode = null;
            _destinationNode = null;
            _approachingNode = false;
            _entryRoute = null;
            _entryEndpoint = null;
            _currentPath = null;
            _currentRoute = null;
            _lane = null;
            _laneIndex = -1;
            _entryCoordinateIndex = -1;
            _stage = NavigationStage.Uninitialized;

            _destinationNode = NodeManager.GetNode(DestinationNodeId);
            if (_destinationNode != null)
            {
                _behavior.CurrentGrid.Npc.DestinationNodeId = _destinationNode?.NodeId; // This is done in case the destination is a variable
            }

            // If the behavior is initialized before the destination has been set, hold.
            else
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: No defined destination at initialization.", BehaviorDebugEnum.AutoPilot);
                _stage = NavigationStage.NoDestination;
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.Idle);
                _noDestinationTimeout = MyAPIGateway.Session.GameDateTime;
                return;
            }

            _nextDestinationNode = NodeManager.GetNode(NextDestinationNodeId);
            if (_nextDestinationNode != null)
                _behavior.CurrentGrid.Npc.NextDestinationNodeId = _nextDestinationNode?.NodeId != null ? _nextDestinationNode.NodeId : "";

            BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Set destination to '{_destinationNode?.NodeId}' and next destination to '{_nextDestinationNode?.NodeId}'.", BehaviorDebugEnum.AutoPilot);

            PathRequest request = CreatePathRequest();

            _behavior.CurrentGrid.Npc.Update();

            if (startNode != null)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Starting pathing from node '{startNode.NodeId}'.", BehaviorDebugEnum.AutoPilot);
                BeginPathFromNode(startNode, request);
                return;
            }

            // An explicitly configured spawn node takes priority over finding the closest network entry point.
            if (!_behavior.CurrentGrid.Npc.JoinedRouteNetwork && !string.IsNullOrWhiteSpace(SpawnNodeId))
            {
                _currentNode = NodeManager.GetNode(SpawnNodeId);

                if (_currentNode != null)
                {
                    _stage = NavigationStage.ApproachingNetwork;

                    BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Approaching spawn node '{_currentNode.NodeId}'.", BehaviorDebugEnum.AutoPilot);
                    ActivateWaypoint(GetAdjustedWaypointPosition(_currentNode));
                    return;
                }

                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Spawn node '{SpawnNodeId}' does not exist. Using the closest network entry point instead.", BehaviorDebugEnum.Error, true);
            }

            // The encounter did not spawn on a configured node. Find the closest eligible node or actual route coordinate.
            NetworkEntryPoint entry = GetClosestNetworkEntryPoint(_behavior.RemoteControl.GetPosition(), request);

            if (entry == null)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Could not find an eligible Route Navigation network entry point. Initiating retreat.", BehaviorDebugEnum.AutoPilot);
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.Retreat);
                return;
            }

            if (entry.IsNode)
            {
                _currentNode = entry.Node;
                _stage = NavigationStage.ApproachingNetwork;

                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Found entry point to network: Node '{entry.Node.NodeId}'.", BehaviorDebugEnum.AutoPilot);
                ActivateWaypoint(GetAdjustedWaypointPosition(entry.Node));
                return;
            }

            if (entry.IsRoute)
            {
                _entryRoute = entry.Route;
                _entryCoordinateIndex = entry.CoordinateIndex;
                _stage = NavigationStage.ApproachingNetwork;

                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Found entry point to network: Route '{entry.Route.RouteId}' at index '{_entryCoordinateIndex}' (Total: {entry.Route.Coordinates.Count}).", BehaviorDebugEnum.AutoPilot);

                ActivateWaypoint(GetAdjustedWaypointPosition(entry.Route, entry.CoordinateIndex));
                return;
            }

            BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: The selected network entry point is invalid.", BehaviorDebugEnum.AutoPilot);
        }

        /// <summary>
        /// Handles what happens when an encounter approaches a waypoint (coordinate on a route or position of node).
        /// </summary>
        private void ProcessWaypointApproach()
        {
            Vector3D position = _behavior.RemoteControl.GetPosition();

            bool reached = HasReachedCurrentWaypoint(position);

            Node node = GetNodeToReserve(position, reached);
            if (node != null)
            {
                if (!TryReserveNode(node, position))
                {
                    reached = false;

                    if (!_waitingForNode)
                    {
                        _waitingForNode = true;
                        _behavior.AutoPilot.ActivateAutoPilot(position, NewAutoPilotMode.LevelWithGravity);
                        BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Waiting for node '{node.NodeId}'.", BehaviorDebugEnum.AutoPilot);
                    }
                }
                else if (_waitingForNode)
                {
                    BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Node '{node.NodeId}' is free.", BehaviorDebugEnum.AutoPilot);
                    ResumeNavigationStage();

                    // The encounter may have drifted away from the entry point while waiting. It doesn't need to return to it.
                    reached = _stage != NavigationStage.ApproachingNetwork && !_approachingNode && _laneIndex == GetEntryPointIndex();
                }
            }

            if (reached)
            {
                // The node is free for others once the encounter has reached the exit point of the lane.
                if (_reservation?.LeavingTime != null && _stage != NavigationStage.ApproachingNetwork && !_approachingNode && _lane[_laneIndex].CoordinateIndex < 0)
                    ReleaseNode();

                if (node != null && (_approachingNode || _stage == NavigationStage.ApproachingNetwork))
                    _reservation.Arrived = true;

                switch (_stage)
                {
                    // An encounter not currently traversing the network reaches the point where it joins the network.
                    case NavigationStage.ApproachingNetwork:
                        JoinNetwork();
                        break;

                    // An encounter traversing a route reaches a coordinate and proceeds to the next coordinate of the route.
                    case NavigationStage.FollowingRoute:
                        if (_approachingNode)
                        {
                            _approachingNode = false;
                            _currentNode = _entryEndpoint;
                            _entryRoute = null;
                            _laneIndex = -1;
                            BeginPathFromNode(_currentNode, CreatePathRequest());
                        }
                        else
                            ActivateNextRouteCoordinate();

                        break;

                    // An encounter traversing the network reaches a node and proceeds to the next step of its path.
                    case NavigationStage.FollowingPath:
                        if (_approachingNode)
                            ReachNextPathNode();
                        else
                            ActivateNextPathCoordinate();

                        break;
                }
            }

            if (_behavior.Mode == BehaviorMode.ApproachWaypoint && _behavior.AutoPilot.Targeting.HasTarget())
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Found target.", BehaviorDebugEnum.AutoPilot);
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.ApproachTarget);
                _behavior.AutoPilot.ActivateAutoPilot(position,
                    NewAutoPilotMode.RotateToWaypoint |
                    NewAutoPilotMode.LevelWithGravity |
                    NewAutoPilotMode.ThrustForward |
                    NewAutoPilotMode.WaypointFromTarget
                );
            }
        }

        /// <summary>
        /// The node the encounter must hold to continue, or null if it is not close to one yet.
        /// </summary>
        private Node GetNodeToReserve(Vector3D position, bool reached)
        {
            if (_waitingForNode && _reservation != null)
                return _reservation.Node;

            if (_stage == NavigationStage.ApproachingNetwork)
            {
                if (_entryRoute != null || _currentNode == null)
                    return null;

                double distance = _currentNode.Radius + Math.Max(_currentNode.NodeReservationDistance, _behavior.AutoPilot.Data.WaypointTolerance);
                return _currentNode.IsWithinDistance(position, distance) ? _currentNode : null;
            }

            if (_approachingNode)
                return _entryEndpoint;

            if (_lane == null)
                return null;

            int entryPointIndex = GetEntryPointIndex();
            return _laneIndex > entryPointIndex || (_laneIndex == entryPointIndex && reached) ? _entryEndpoint : null;
        }

        /// <summary>
        /// Requests the node if necessary. An encounter only ever has a reservation for one node, so that two can't block each other.
        /// </summary>
        private bool TryReserveNode(Node node, Vector3D position)
        {
            if (_reservation != null && (_reservation.Node != node || (_waitingForNode && _reservation.Priority != HasNodePriority)))
                ReleaseNode();

            bool atNode = node.IsWithinDistance(position, node.Radius);

            if (_reservation == null || !node.HasReservation(_reservation))
                _reservation = node.AddReservation(_behavior, HasNodePriority, atNode);

            // The encounter returns to a node it was about to leave.
            if (_reservation.LeavingTime != null)
            {
                _reservation.LeavingTime = null;
                _reservation.GrantedTime = MyAPIGateway.Session.GameDateTime;
                _reservation.Arrived = atNode;
            }

            return node.IsHeldBy(_reservation);
        }

        private void ReleaseNode()
        {
            _reservation?.Node.RemoveReservation(_reservation);
            _reservation = null;
        }

        /// <summary>
        /// The encounter no longer needs the node. If it holds it, others have to wait until it is out of the way.
        /// </summary>
        private void LeaveReservedNode()
        {
            _waitingForNode = false;

            if (_reservation == null)
                return;

            if (!_reservation.Node.IsHeldBy(_reservation))
                ReleaseNode();
            else if (_reservation.LeavingTime == null)
                _reservation.LeavingTime = MyAPIGateway.Session.GameDateTime;
        }

        private void UpdateNodeReservation()
        {
            if (_behavior.Mode == BehaviorMode.Retreat || _behavior.Mode == BehaviorMode.ApproachTarget || _behavior.Mode == BehaviorMode.EngageTarget)
                LeaveReservedNode();

            if (_reservation?.LeavingTime == null)
                return;

            Node node = _reservation.Node;
            if (!node.IsWithinDistance(_behavior.RemoteControl.GetPosition(), node.Radius + node.NodeReservationDistance))
                ReleaseNode();
        }

        /// <summary>
        /// The entry point is the last one of the lane that isn't a coordinate. Short routes only have that one.
        /// </summary>
        private int GetEntryPointIndex()
        {
            return _lane.FindLastIndex(point => point.CoordinateIndex < 0);
        }

        /// <summary>
        /// Centralized check to see if encounter has reached waypoint - implements mechanic where distance to planet-relative waypoints ignores height.
        /// </summary>
        private bool HasReachedCurrentWaypoint(Vector3D position)
        {
            double tolerance = _behavior.AutoPilot.Data.WaypointTolerance;

            switch (_stage)
            {
                case NavigationStage.ApproachingNetwork:
                    if (_entryRoute != null)
                        return _entryRoute.IsWithinDistanceOfIndex(position, _entryCoordinateIndex, tolerance + _entryRoute.RouteCoordinateTolerance);

                    if (_currentNode != null)
                        return _currentNode.IsWithinDistance(position, _currentNode.Radius + tolerance);

                    break;

                case NavigationStage.FollowingRoute:
                    if (_approachingNode && _entryEndpoint != null)
                        return _entryEndpoint.IsWithinDistance(position, _entryEndpoint.Radius + tolerance);

                    if (_entryRoute != null)
                        return _entryRoute.IsWithinDistance(position, _lane[_laneIndex], tolerance + _entryRoute.RouteCoordinateTolerance);

                    break;

                case NavigationStage.FollowingPath:
                    if (_approachingNode && _entryEndpoint != null)
                        return _entryEndpoint.IsWithinDistance(position, _entryEndpoint.Radius + tolerance);

                    if (_currentRoute == null)
                        return false;

                    return _currentRoute.IsWithinDistance(position, _lane[_laneIndex], tolerance + _currentRoute.RouteCoordinateTolerance);
            }

            return false;
        }

        /// <summary>
        /// Obtains a waypoint vector for the encounter respecting its MinAltitude and IdealAltitude autopilot settings.
        /// </summary>
        private Vector3D GetAdjustedWaypointPosition(Node node)
        {
            if (!node.PlanetRelative)
                return node.Position;

            PlanetEntity planet = PlanetManager.GetPlanetWithName(node.PlanetName);
            if (planet == null)
                return node.Position;

            return GetAdjustedPlanetRelativePosition(planet, node.Direction, planet.AltitudeAtPosition(node.Position));
        }

        /// <summary>
        /// Obtains a waypoint vector for the encounter respecting its MinAltitude and IdealAltitude autopilot settings.
        /// </summary>
        private Vector3D GetAdjustedWaypointPosition(Route route, int index)
        {
            if (route.Coordinates == null || index < 0 || index >= route.Coordinates.Count)
                return _behavior.RemoteControl.GetPosition();

            if (!route.PlanetRelative)
                return route.Coordinates[index];

            PlanetEntity planet = PlanetManager.GetPlanetWithName(route.PlanetName);
            if (planet == null || route.PlanetRelativeCoordinates == null || index >= route.PlanetRelativeCoordinates.Count)
                return route.Coordinates[index];

            return GetAdjustedPlanetRelativePosition(planet, route.PlanetRelativeCoordinates[index].Direction, planet.AltitudeAtPosition(route.Coordinates[index]));
        }

        /// <summary>
        /// Obtains a waypoint vector for the encounter respecting its MinAltitude and IdealAltitude autopilot settings.
        /// </summary>
        private Vector3D GetAdjustedWaypointPosition(Route route, LanePoint point)
        {
            PlanetEntity planet = route.PlanetRelative ? PlanetManager.GetPlanetWithName(route.PlanetName) : null;
            if (planet == null)
                return point.Position;

            return GetAdjustedPlanetRelativePosition(planet, point.Direction, point.Altitude);
        }

        private Vector3D GetAdjustedPlanetRelativePosition(PlanetEntity planet, Vector3D direction, double altitude)
        {
            double adjustedAltitude = Math.Max(MinAltitude, Math.Min(altitude, IdealAltitude));
            return planet.SurfaceCoordsAtPosition(planet.Center() + direction) + direction * adjustedAltitude;
        }

        /// <summary>
        /// Functionality to let an encounter not currently traversing the network, join the network.
        /// </summary>
        private void JoinNetwork()
        {
            // The spawn node only applies until the encounter has joined the network.
            _behavior.CurrentGrid.Npc.JoinedRouteNetwork = true;
            _behavior.CurrentGrid.Npc.Update();

            PathRequest request = CreatePathRequest();
            if (_entryRoute == null)
            {
                _behavior.BehaviorTriggerF = true;
                BeginPathFromNode(_currentNode, request);
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Joining the network at node '{_currentNode.NodeId}'.", BehaviorDebugEnum.AutoPilot);
                return;
            }

            // The encounter has reached an actual coordinate on a route. It must travel to an endpoint before normal pathfinding resumes.
            _entryEndpoint = SelectRouteEntryEndpoint(request);

            // If no valid entry point exists
            if (_entryEndpoint == null)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Could not determine a valid endpoint node for the entry route. Initiating retreat.", BehaviorDebugEnum.Error, true);
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.Retreat);
                return;
            }

            _approachingNode = false;
            _lane = _entryRoute.GetLane(_entryEndpoint);
            _laneIndex = _lane.FindIndex(point => point.CoordinateIndex == _entryCoordinateIndex);
            _stage = NavigationStage.FollowingRoute;

            _behavior.BehaviorTriggerF = true;
            BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Joining the network at route '{_entryRoute.RouteId}'.", BehaviorDebugEnum.AutoPilot);
            ActivateNextRouteCoordinate();
        }

        /// <summary>
        /// When the encounter (not yet traversing the network) reaches an entrypoint at a route's coordinate, this analyzes in which direction the route should be traversed to get to the first node.
        /// </summary>
        private Node SelectRouteEntryEndpoint(PathRequest request)
        {
            if (!_entryRoute.Bidirectional)
            {
                ShortestPath path = GetPath(_entryRoute.EndNode, request);
                return path != null && path.Valid ? _entryRoute.EndNode : null;
            }

            ShortestPath pathFromStartNode = GetPath(_entryRoute.StartNode, request);
            ShortestPath pathFromEndNode = GetPath(_entryRoute.EndNode, request);

            double costToEnd = double.MaxValue;
            double costToStart = double.MaxValue;

            if (pathFromEndNode != null && pathFromEndNode.Valid)
            {
                double entryCost = _entryRoute.CalculateCostFromIndexToEnd(_entryCoordinateIndex, false);
                if (entryCost >= 0)
                    costToEnd = entryCost + pathFromEndNode.Cost;
            }

            if (pathFromStartNode != null && pathFromStartNode.Valid)
            {
                double entryCost = _entryRoute.CalculateCostFromIndexToEnd(_entryCoordinateIndex, true);
                if (entryCost >= 0)
                    costToStart = entryCost + pathFromStartNode.Cost;
            }

            if (costToEnd == double.MaxValue && costToStart == double.MaxValue)
                return null;

            return costToStart < costToEnd ? _entryRoute.StartNode : _entryRoute.EndNode;
        }

        /// <summary>
        /// Functionality to activate the next coordinate on a route when joining a network on a route coordinate until reaching the first node.
        /// </summary>
        private void ActivateNextRouteCoordinate()
        {
            List<Vector3D> coordinates = _entryRoute.Coordinates;

            // Only actual route coordinates count, not the additional points of the lane.
            if (_laneIndex >= 0 && _lane[_laneIndex].CoordinateIndex >= 0)
                _behavior.BehaviorTriggerG = true;

            if (coordinates == null || coordinates.Count == 0)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Entry route '{_entryRoute.RouteId}' has no resolved coordinates. Attempting to re-initialize navigation.", BehaviorDebugEnum.Error, true);
                InitializeNavigation();
                return;
            }

            _laneIndex++;

            if (_laneIndex >= _lane.Count)
            {
                _approachingNode = true;
                ActivateWaypoint(GetAdjustedWaypointPosition(_entryEndpoint));
                return;
            }

            BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Traversing route '{_entryRoute.RouteId}' to {GetLanePointDescription(_entryRoute)} after joining network on route coordinate.", BehaviorDebugEnum.AutoPilot);

            ActivateWaypoint(GetAdjustedWaypointPosition(_entryRoute, _lane[_laneIndex]));
        }

        /// <summary>
        /// Describes the current lane point for the log.
        /// </summary>
        private string GetLanePointDescription(Route route)
        {
            string lanePoint = $"lane point {_laneIndex + 1} of {_lane.Count}";
            int coordinateIndex = _lane[_laneIndex].CoordinateIndex;

            if (coordinateIndex >= 0)
                return $"coordinate '{coordinateIndex}' (Total: {route.Coordinates.Count}, {lanePoint})";

            return $"{(_laneIndex == GetEntryPointIndex() ? "entry" : "exit")} point ({lanePoint})";
        }

        /// <summary>
        /// Encounter is at a node and requests the path to its destination.
        /// </summary>
        private void BeginPathFromNode(Node startNode, PathRequest request)
        {
            if (startNode == null)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Cannot calculate a path from a null node. Attempting to re-initialize navigation.", BehaviorDebugEnum.Error, true);
                InitializeNavigation();
                return;
            }

            _currentNode = startNode;

            if (ReachDestinationCheck())
                return;

            _currentPath = PathManager.GetPath(_currentNode, request);

            if (_currentPath == null || !_currentPath.Valid)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: No valid path exists to the destination node '{_destinationNode.NodeId}'. Initiating retreat.", BehaviorDebugEnum.AutoPilot);
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.Retreat);
                return;
            }

            _stage = NavigationStage.FollowingPath;
            AdvanceAlongPath();
        }

        /// <summary>
        /// The encounter has reached a node and selects the next route in its path.
        /// </summary>
        private void AdvanceAlongPath()
        {
            _behavior.BehaviorTriggerH = true;

            _currentPath = PathManager.GetPath(_currentNode, CreatePathRequest());

            if (_currentPath == null || !_currentPath.Valid)
            {
                // Recalculate if the cached path became invalid.
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Unable to find a valid path from '{_currentNode.NodeId}' to '{_destinationNode.NodeId}'.", BehaviorDebugEnum.Error, true);
                InitializeNavigation();
                return;
            }

            // The path contains the routes to take to the destination. GetNextNode returns the next route to follow from the current node.
            Route nextRoute = _currentPath.GetNextRoute(_currentNode);

            if (nextRoute == null)
            {
                if (ReachDestinationCheck())
                    return;

                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: The path did not provide a next route. Attempting to re-initialize navigation.", BehaviorDebugEnum.Error, true);
                InitializeNavigation();
                return;
            }

            _currentRoute = nextRoute;
            _approachingNode = false;

            Node nextNode = _currentRoute.GetNextNode(_currentNode);

            if (nextNode == null)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: The next route '{_entryRoute?.RouteId}' is not connected to the current node '{_currentNode.NodeId}'. Attempting to re-initialize navigation.", BehaviorDebugEnum.Error, true);
                InitializeNavigation();
                return;
            }

            LeaveReservedNode();

            _entryEndpoint = nextNode;

            _lane = _currentRoute.GetLane(nextNode);
            _laneIndex = -1;

            _stage = NavigationStage.FollowingPath;

            ActivateNextPathCoordinate();
        }

        /// <summary>
        /// The encounter starts traversing the new route in its path.
        /// </summary>
        private void ActivateNextPathCoordinate()
        {
            if (_currentRoute == null)
                return;

            if (_currentRoute.RouteType != Files.RouteType.CoordinateTransition && _currentRoute.Coordinates.Count == 0)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Route '{_currentRoute.RouteId}' has no coordinates but is not of type CoordinateTransition. Initiating retreat.", BehaviorDebugEnum.Error, true);
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.Retreat);
                return;
            }

            _laneIndex++;

            if (_laneIndex >= _lane.Count)
            {
                _approachingNode = true;
                ActivateWaypoint(GetAdjustedWaypointPosition(_entryEndpoint));
                return;
            }

            BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Traversing route '{_currentRoute.RouteId}' to {GetLanePointDescription(_currentRoute)}.", BehaviorDebugEnum.AutoPilot);

            ActivateWaypoint(GetAdjustedWaypointPosition(_currentRoute, _lane[_laneIndex]));
        }

        /// <summary>
        /// The encounter reaches the next node on its path after traversing a route.
        /// </summary>
        private void ReachNextPathNode()
        {
            _approachingNode = false;
            _currentNode = _entryEndpoint;
            _currentRoute = null;
            _laneIndex = -1;

            BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Reached node '{_currentNode.NodeId}' on path to '{_destinationNode.NodeId}'.", BehaviorDebugEnum.AutoPilot);

            if (ReachDestinationCheck())
                return;

            AdvanceAlongPath();
        }

        /// <summary>
        /// Handling for if the encounter has reached its destination.
        /// </summary>
        private bool ReachDestinationCheck()
        {
            if (_currentNode == _destinationNode)
            {
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Reached destination '{_destinationNode.NodeId}'.", BehaviorDebugEnum.AutoPilot);
                _behavior.BehaviorTriggerE = true;

                if (TrySetNextDestination())
                    return true;

                _stage = NavigationStage.AtDestination;
                _destinationReachedTime = MyAPIGateway.Session.GameDateTime;
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.Idle);
                _behavior.AutoPilot.ActivateAutoPilot(_behavior.RemoteControl.GetPosition(), NewAutoPilotMode.LevelWithGravity);
                BehaviorLogger.Write($"{_behavior.CurrentGrid.GridName}: Next Destination is null, retreating in {RetreatDelaySeconds} seconds.", BehaviorDebugEnum.AutoPilot);
                return true;
            }

            return false;
        }

        /// <summary>
        /// Activates the given position (route coordinate or node position) as the current waypoint of the encounter.
        /// </summary>
        private void ActivateWaypoint(Vector3D position)
        {
            _behavior.ChangeCoreBehaviorMode(BehaviorMode.ApproachWaypoint);

            _behavior.AutoPilot.ActivateAutoPilot(
                position,
                NewAutoPilotMode.RotateToWaypoint |
                NewAutoPilotMode.LevelWithGravity |
                NewAutoPilotMode.ThrustForward |
                NewAutoPilotMode.WaypointFromTarget
            );
        }

        private PathRequest CreatePathRequest()
        {
            return new PathRequest
            {
                Destination = _destinationNode,
                Conditions = new TravelConditions()
                {
                    CanNavigateFlyingRoutes = CanNavigateFlyingRoutes,
                    RequiredTags = RequiredTags,
                    ExcludedTags = ExcludedTags
                }
            };
        }

        /// <summary>
        /// Attempts to set the NextDestinationNode as the current DestinationNode once the current DestinationNode has been reached.
        /// </summary>
        private bool TrySetNextDestination()
        {
            if (_nextDestinationNode == null || _nextDestinationNode.NodeId != NextDestinationNodeId)
            {
                _nextDestinationNode = NodeManager.GetNode(NextDestinationNodeId);

                if (_nextDestinationNode == null)
                    return false;

                _behavior.CurrentGrid.Npc.NextDestinationNodeId = _nextDestinationNode?.NodeId != null ? _nextDestinationNode.NodeId : "";
            }

            if (_nextDestinationNode == _destinationNode)
                return false;

            Node reachedNode = _destinationNode;

            _behavior.CurrentGrid.Npc.DestinationNodeId = _nextDestinationNode.NodeId;
            _behavior.CurrentGrid.Npc.NextDestinationNodeId = "";
            _behavior.AutoPilot.State.DestinationNodeIdOverride = "";
            _behavior.AutoPilot.State.NextDestinationNodeIdOverride = "";

            InitializeNavigation(reachedNode);
            return true;
        }

        public void SetDefaultTags()
        {
            _behavior.AutoPilot.Data = ProfileManager.GetAutopilotProfile("RAI-Generic-Autopilot-RouteNavigation");

            _behavior.Despawn.UseNoTargetTimer = false;

            if (string.IsNullOrWhiteSpace(_behavior.BehaviorSettings.WeaponsSystemProfile))
                _behavior.BehaviorSettings.WeaponsSystemProfile = _defaultWeaponProfile;
        }

        public void InitTags()
        {

        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();

            sb.Append("::: Route Navigation Behavior :::").AppendLine();

            sb.Append("- Destination Node:           ").Append(_destinationNode == null ? "N/A" : _destinationNode.NodeId).AppendLine();
            sb.Append("- Spawn Node:                 ").Append(SpawnNodeId == "" ? "N/A" : SpawnNodeId).AppendLine();
            sb.Append("- CanNavigateFlyingRoutes:    ").Append(CanNavigateFlyingRoutes).AppendLine();
            sb.Append("- Stage:                      ").Append(_stage).AppendLine();
            sb.Append("- Current Node:               ").Append(_currentNode == null ? "N/A" : _currentNode.NodeId).AppendLine();
            sb.Append("- Node Reservation:           ").Append(_reservation == null ? "N/A" : $"{_reservation.Node.NodeId} ({_reservation.Node.GetReservationStatus(_reservation)})").AppendLine();
            sb.Append("- HasNodePriority:            ").Append(HasNodePriority).AppendLine();
            sb.Append("- Current Route:              ").Append(_currentRoute == null ? "N/A" : _currentRoute.RouteId).AppendLine();
            sb.Append("- Required Tags:              ").Append(string.Join(", ", RequiredTags)).AppendLine();
            sb.Append("- Excluded Tags:              ").Append(string.Join(", ", ExcludedTags)).AppendLine();
            sb.Append("- Current Path:").AppendLine();

            if (_currentPath != null)
                _currentPath.GetPathOverview(sb, "  ");
            else
                sb.Append("  N/A").AppendLine();

            sb.AppendLine();

            return sb.ToString();
        }
    }
}
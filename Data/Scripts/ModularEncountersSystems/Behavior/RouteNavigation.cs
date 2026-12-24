using ModularEncountersSystems.Behavior.Subsystems.AutoPilot;
using ModularEncountersSystems.Core;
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
        private Node _destinationNode;

        private Route _entryRoute;
        private int _entryCoordinateIndex;
        private Node _entryEndpoint;

        private ShortestPath _currentPath;
        private Route _currentRoute;

        private int _routeCoordinateIndex;

        private DateTime _waitTime;

        public BehaviorSubclass SubClass
        {
            get { return _subClass; }
            set { _subClass = value; }
        }

        public string DefaultWeaponProfile
        {
            get { return _defaultWeaponProfile; }
        }

        // MES Logic Tags
        private string _destinationNodeId;
        public string DestinationNodeId { get { return _behavior.AutoPilot.State.DestinationNodeIdOverride != "" ? _behavior.AutoPilot.State.DestinationNodeIdOverride : _destinationNodeId; } }
        public string SpawnNodeId { get { return _behavior.AutoPilot.State.SpawnNodeId; } }
        public bool CanNavigateFlyingRoutes { get { return _behavior.AutoPilot.State.CanNavigateFlyingRoutesOverride.Active ? (bool)_behavior.AutoPilot.State.CanNavigateFlyingRoutesOverride.Value : _behavior.AutoPilot.Data.CanNavigateFlyingRoutes; } }
        public List<string> RequiredTags { get { return _behavior.AutoPilot.State.RequiredRouteNavigationTagsOverride.Active ? (List<string>)_behavior.AutoPilot.State.RequiredRouteNavigationTagsOverride.Value : _behavior.AutoPilot.Data.RequiredTags; } }
        public List<string> ExcludedTags { get { return _behavior.AutoPilot.State.ExcludedRouteNavigationTagsOverride.Active ? (List<string>)_behavior.AutoPilot.State.ExcludedRouteNavigationTagsOverride.Value : _behavior.AutoPilot.Data.ExcludedTags; } }

        public RouteNavigation(IBehavior behavior)
        {
            _subClass = BehaviorSubclass.RouteNavigation;
            _behavior = behavior;

            _destinationNodeId = "";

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

            if (_behavior.Mode != BehaviorMode.Retreat && _behavior.BehaviorSettings.DoRetreat)
            {
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.Retreat);
                _behavior.AutoPilot.ActivateAutoPilot(
                    _behavior.RemoteControl.GetPosition(),
                    NewAutoPilotMode.RotateToWaypoint |
                    NewAutoPilotMode.LevelWithGravity |
                    NewAutoPilotMode.ThrustForward
                );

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

                _behavior.ChangeCoreBehaviorMode(
                    BehaviorMode.ApproachTarget
                );

                _behavior.BehaviorTriggerB = true;
            }

            if (_behavior.Mode == BehaviorMode.WaitAtWaypoint)
            {
                TimeSpan elapsed = MyAPIGateway.Session.GameDateTime - _waitTime;

                if (elapsed.TotalSeconds < _behavior.AutoPilot.Data.WaypointWaitTimeTrigger)
                    return;

                _behavior.BehaviorTriggerD = true;

                // Resume the current navigation stage.
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.ApproachWaypoint);

                switch (_stage)
                {
                    case NavigationStage.FollowingRoute:
                        ActivateNextRouteCoordinate();
                        break;

                    case NavigationStage.FollowingPath:
                        if (_currentRoute != null)
                            ActivateNextPathCoordinate();
                        else
                            AdvanceAlongPath();

                        break;
                }
            }

            if (_behavior.BehaviorActionA)
            {
                _behavior.BehaviorActionA = false;
                _behavior.ChangeCoreBehaviorMode(BehaviorMode.WaitAtWaypoint);
                _behavior.AutoPilot.ActivateAutoPilot(_behavior.RemoteControl.GetPosition(), NewAutoPilotMode.LevelWithGravity); // TODO: Check if LevelWithGravity should be set like this
                _waitTime = MyAPIGateway.Session.GameDateTime;
                _behavior.BehaviorTriggerC = true;
            }
        }

        /// <summary>
        /// The initialization of the behavior. Processes the destination and spawn nodes, the entrypoint if the encounter did not spawn on a node.
        /// </summary>
        private void InitializeNavigation()
        {
            PathRequest request = CreatePathRequest();

            _destinationNode = NodeManager.GetNode(DestinationNodeId);

            // If the behavior is initialized before the destination has been set, hold.
            if (_destinationNode == null)
                return;

            // An explicitly configured spawn node takes priority over finding the closest network entry point.
            if (!string.IsNullOrWhiteSpace(SpawnNodeId))
            {
                _currentNode = NodeManager.GetNode(SpawnNodeId);

                if (_currentNode == null)
                    return;

                BeginPathFromNode(_currentNode, request);
                return;
            }

            // The encounter did not spawn on a configured node. Find the closest eligible node or actual route coordinate.
            NetworkEntryPoint entry = GetClosestNetworkEntryPoint(_behavior.RemoteControl.GetPosition(), request);

            if (entry == null)
            {
                BehaviorLogger.Write("Could not find an eligible RouteNav network entry point.", BehaviorDebugEnum.AutoPilot);
                return;
            }

            if (entry.IsNode)
            {
                _currentNode = entry.Node;
                _stage = NavigationStage.ApproachingNetwork;

                ActivateWaypoint(entry.Position);
                return;
            }

            if (entry.IsRoute)
            {
                _entryRoute = entry.Route;
                _entryCoordinateIndex = entry.CoordinateIndex;

                _stage = NavigationStage.ApproachingNetwork;

                ActivateWaypoint(entry.Position);
                return;
            }

            BehaviorLogger.Write("The selected network entry point is invalid.", BehaviorDebugEnum.AutoPilot);
        }

        /// <summary>
        /// Handles what happens when an encounter approaches a waypoint (coordinate on a route or position of node).
        /// </summary>
        private void ProcessWaypointApproach()
        {
            Vector3D position = _behavior.RemoteControl.GetPosition();

            // TODO: Possibly tune this distance.
            double arrivalDistance = 150 + _behavior.AutoPilot.Data.WaypointTolerance;

            if (Vector3D.Distance(_behavior.AutoPilot.State.CurrentWaypoint, position) <= arrivalDistance)
            {
                switch (_stage)
                {
                    // An encounter not currently traversing the network reaches the point where it joins the network.
                    case NavigationStage.ApproachingNetwork:
                        JoinNetwork();
                        break;

                    // An encounter traversing a route reaches a coordinate and proceeds to the next coordinate of the route.
                    case NavigationStage.FollowingRoute:
                        ActivateNextRouteCoordinate();
                        break;

                    // An encounter traversing the network reaches a node and proceeds to the next step of its path.
                    case NavigationStage.FollowingPath:
                        AdvanceAlongPath();
                        break;
                }
            }

            if (_behavior.AutoPilot.Targeting.HasTarget())
            {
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
        /// Functionality to let an encounter not currently traversing the network, join the network.
        /// </summary>
        private void JoinNetwork()
        {
            PathRequest request = CreatePathRequest();
            if (_entryRoute == null)
            {
                // TODO: Not sure this makes sense - there would probably be no currentNode
                BeginPathFromNode(_currentNode, request);
                return;
            }

            // TODO: What if the closest point is actually a node and note a place on a route? Or is this covered already?

            // The encounter has reached an actual coordinate on a route. It must travel to an endpoint before normal pathfinding resumes.
            SelectRouteEntryEndpoint(request);

            if (_entryEndpoint == null)
            {
                // TODO: Ensure just returning here (and in other places where nullchecks fail) actually has some out where it eventually engages Retreat or goes to a random node or sth.
                BehaviorLogger.Write("Could not determine a valid endpoint for the entry route.", BehaviorDebugEnum.AutoPilot);
                return;
            }

            _routeCoordinateIndex = _entryCoordinateIndex;
            _stage = NavigationStage.FollowingRoute;

            ActivateNextRouteCoordinate();
        }

        /// <summary>
        /// When the encounter (not yet traversing the network) reaches an entrypoint at a route's coordinate, this analyzes in which direction the route should be traversed to get to the first node.
        /// </summary>
        private void SelectRouteEntryEndpoint(PathRequest request)
        {
            if (!_entryRoute.Bidirectional)
            {
                ShortestPath path = GetPath(_entryRoute.EndNode, CreatePathRequest());
                _entryEndpoint = path != null && path.Valid ? _entryRoute.EndNode : null;
                return;
            }

            ShortestPath pathFromEndNode = GetPath(_entryRoute.EndNode, request);
            ShortestPath pathFromStartNode = GetPath(_entryRoute.StartNode, request);

            double costToEnd = double.MaxValue;
            double costToStart = double.MaxValue;

            if (pathFromEndNode != null && pathFromEndNode.Valid)
                costToEnd = _entryRoute.CalculateCostFromIndexToEnd(_entryCoordinateIndex, false) + pathFromEndNode.Cost;

            if (pathFromStartNode != null && pathFromStartNode.Valid)
                costToStart = _entryRoute.CalculateCostFromIndexToEnd(_entryCoordinateIndex, true) + pathFromStartNode.Cost;

            if (costToEnd == double.MaxValue && costToStart == double.MaxValue)
            {
                // TODO: Figure out a backup plan so it doesn't get stuck here indefinitely.
                _entryEndpoint = null;
                return;
            }

            _entryEndpoint = costToStart < costToEnd ? _entryRoute.StartNode : _entryRoute.EndNode;
        }

        /// <summary>
        /// Functionality to activate the next coordinate on a route as the current waypoint of the encounter.
        /// </summary>
        private void ActivateNextRouteCoordinate()
        {
            List<Vector3D> coordinates = _entryRoute.Coordinates;

            if (coordinates == null || coordinates.Count == 0)
            {
                // TODO: This is probably a hard error since that should never be the case. Except for transfer routes?
                BehaviorLogger.Write("Entry route has no resolved coordinates.", BehaviorDebugEnum.Error);
                return;
            }

            int nextIndex = _entryRoute.GetNextCoordinateIndex(_routeCoordinateIndex, _entryEndpoint);

            if (nextIndex < 0)
            {
                // Reached the route endpoint.
                _currentNode = _entryEndpoint;
                _entryRoute = null;

                BeginPathFromNode(_currentNode, CreatePathRequest());
                return;
            }

            _routeCoordinateIndex = nextIndex;

            ActivateWaypoint(coordinates[nextIndex]);
        }

        /// <summary>
        /// Encounter is at a node and now begins pathing to its destination.
        /// </summary>
        private void BeginPathFromNode(Node startNode, PathRequest request)
        {
            if (startNode == null)
            {
                // TODO: Figure out what should happen here
                BehaviorLogger.Write("Cannot calculate a path from a null node.", BehaviorDebugEnum.Error);
                return;
            }

            _currentNode = startNode;

            if (_currentNode == _destinationNode)
            {
                // TODO: Is this hooked up to anything? What should happen when the destination is reached?
                _stage = NavigationStage.AtDestination;
                return;
            }

            _currentPath = PathManager.GetPath(_currentNode, request);

            if (_currentPath == null || !_currentPath.Valid)
            {
                // TODO: Figure out what should happen here
                BehaviorLogger.Write("No valid path exists to the destination node.", BehaviorDebugEnum.AutoPilot);
                return;
            }

            _stage = NavigationStage.FollowingPath;

            AdvanceAlongPath();
        }

        /// <summary>
        /// The encounter has reached a node after traversing a route and selects the next route in its path.
        /// </summary>
        private void AdvanceAlongPath()
        {
            if (_currentPath == null || !_currentPath.Valid)
            {
                // Recalculate if the cached path became invalid.
                BeginPathFromNode(_currentNode, CreatePathRequest());
                return;
            }

            // The path contains the routes to take to the destination. GetNextNode returns the next route to follow from the current node.
            Route nextRoute = _currentPath.GetNextRoute(_currentNode);

            if (nextRoute == null)
            {
                if (_currentNode == _destinationNode)
                {
                    // TODO: What happens now?
                    _stage = NavigationStage.AtDestination;
                    return;
                }

                // TODO: What happens now?
                BehaviorLogger.Write("The path did not provide a next route.", BehaviorDebugEnum.AutoPilot);
                return;
            }

            _currentRoute = nextRoute;

            Node nextNode = _currentRoute.GetNextNode(_currentNode);

            if (nextNode == null)
            {
                // TODO: What happens now?
                BehaviorLogger.Write("The next route is not connected to the current node.", BehaviorDebugEnum.AutoPilot);
                return;
            }

            _entryEndpoint = nextNode;
            _routeCoordinateIndex = -1;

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

            List<Vector3D> coordinates = _currentRoute.Coordinates;

            // A route with no waypoints connects its nodes directly.
            if (coordinates == null || coordinates.Count == 0)
            {
                if (_currentRoute.RouteType == Files.RouteType.CoordinateTransition)
                {
                    ReachNextPathNode();
                    return;
                }
                else
                {
                    BehaviorLogger.Write("Route has no coordinates but is not of type CoordinateTransition.", BehaviorDebugEnum.AutoPilot);
                    return;
                }
            }

            _routeCoordinateIndex++;

            if (_routeCoordinateIndex >= coordinates.Count)
            {
                ReachNextPathNode();
                return;
            }

            ActivateWaypoint(coordinates[_routeCoordinateIndex]);
        }

        /// <summary>
        /// The encounter reaches the next node on its path after traversing a route.
        /// </summary>
        private void ReachNextPathNode()
        {
            _currentNode = _entryEndpoint;
            _currentRoute = null;
            _routeCoordinateIndex = -1;

            if (_currentNode == _destinationNode)
            {
                _stage = NavigationStage.AtDestination;
                return;
            }

            AdvanceAlongPath();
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

        public void SetDefaultTags()
        {
            _behavior.AutoPilot.Data = ProfileManager.GetAutopilotProfile("RAI-Generic-Autopilot-RouteNavigation");

            _behavior.Despawn.UseNoTargetTimer = false;

            if (string.IsNullOrWhiteSpace(_behavior.BehaviorSettings.WeaponsSystemProfile))
                _behavior.BehaviorSettings.WeaponsSystemProfile = _defaultWeaponProfile;
        }

        public void InitTags()
        {
            if (string.IsNullOrWhiteSpace(_behavior.RemoteControl?.CustomData) == false)
            {
                var descSplit = _behavior.RemoteControl.CustomData.Split('\n');

                foreach (var tag in descSplit)
                {
                    if (tag.Contains("[DestinationNodeId:") == true) { TagParse.TagStringCheck(tag, ref _destinationNodeId); }
                }
            }
        }

        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();

            sb.Append("::: Route Navigation Behavior :::").AppendLine();

            sb.Append(" - Stage:             ").Append(_stage).AppendLine();
            sb.Append(" - Current Node:      ").Append(_currentNode == null ? "None" : _currentNode.NodeId).AppendLine();
            sb.Append(" - Destination Node:  ").Append(_destinationNode == null ? "None" : _destinationNode.NodeId).AppendLine();
            sb.Append(" - Current Route:     ").Append(_currentRoute == null ? "None" : _currentRoute.RouteId).AppendLine();

            return sb.ToString();
        }
    }
}
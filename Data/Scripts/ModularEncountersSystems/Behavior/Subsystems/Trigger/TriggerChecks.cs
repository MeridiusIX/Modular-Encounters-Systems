using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Zones;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Text;
using VRageMath;

namespace ModularEncountersSystems.Behavior.Subsystems.Trigger {

	public partial class TriggerSystem {

		//PlayerNear
		public bool CheckPlayerNear(TriggerProfile trigger) {

			return IsPlayerNearby(trigger);
		}


		public bool CheckPlayerNearPlayerCondition(TriggerProfile trigger)
		{
			return IsPlayerNearbyWithPlayerConditon(trigger);
		}





		//PlayerFar
		public bool CheckPlayerFar(TriggerProfile trigger) {
			return IsPlayerNearby(trigger, true);
		}

		public bool CheckPlayerFarPlayerCondition(TriggerProfile trigger)
		{
			return IsPlayerNearbyWithPlayerConditon(trigger, true);

		}




		//TargetNear
		public bool CheckTargetNear(TriggerProfile trigger) {

			return _behavior.AutoPilot.Targeting.HasTarget() && Vector3D.Distance(RemoteControl.GetPosition(), _behavior.AutoPilot.Targeting.TargetLastKnownCoords) < trigger.TargetDistance;

		}

		//TargetFar
		public bool CheckTargetFar(TriggerProfile trigger) {

			bool hasTarget = _behavior.AutoPilot.Targeting.HasTarget();
			return (hasTarget && Vector3D.Distance(RemoteControl.GetPosition(), _behavior.AutoPilot.Targeting.TargetLastKnownCoords) > trigger.TargetDistance) || (!hasTarget && trigger.AllowTargetFarWithoutTarget);

		}

        //DespawnNear
        public bool CheckDespawnNear(TriggerProfile trigger)
        {

            return _behavior.BehaviorSettings.DespawnCoords != Vector3D.Zero && Vector3D.Distance(RemoteControl.GetPosition(), _behavior.BehaviorSettings.DespawnCoords) < trigger.TargetDistance;

        }

		//DespawnFar
		public bool CheckDespawnFar(TriggerProfile trigger) {

			return _behavior.BehaviorSettings.DespawnCoords != Vector3D.Zero && Vector3D.Distance(RemoteControl.GetPosition(), _behavior.BehaviorSettings.DespawnCoords) > trigger.TargetDistance;

		}

        //WaypointNear
        public bool CheckWaypointNear(TriggerProfile trigger)
        {

            double distance;
            return TryGetWaypointDistance(out distance) && distance < trigger.TargetDistance;

        }

		//WaypointFar
		public bool CheckWaypointFar(TriggerProfile trigger) {

			double distance;
			return TryGetWaypointDistance(out distance) && distance > trigger.TargetDistance;

		}

		//Distance to the current CargoShip waypoint. False if there is none.
		private bool TryGetWaypointDistance(out double distance) {

			distance = 0;
			var waypoints = _behavior.AutoPilot.State.CargoShipWaypoints;

			if (waypoints.Count == 0)
				return false;

			var coords = waypoints[0].GetCoords();

			if (coords == Vector3D.Zero)
				return false;

			distance = Vector3D.Distance(RemoteControl.GetPosition(), coords);
			return true;

		}

		//TurretTarget
		public bool CheckTurretTarget(TriggerProfile trigger) {

			var turretTarget = _autopilot.Weapons.GetTurretTarget();

			if (turretTarget != 0) {

				trigger.DetectedEntityId = turretTarget;
				return true;

			}

			return false;

		}

		//NoWeapon
		public bool CheckNoWeapon(TriggerProfile trigger) {

			return !_autopilot.Weapons.HasWorkingWeapons();

		}

		//NoTarget
		public bool CheckNoTarget(TriggerProfile trigger) {

			return !_autopilot.Targeting.HasTarget();

		}

		//HasTarget
		public bool CheckHasTarget(TriggerProfile trigger) {

			return _autopilot.Targeting.HasTarget();

		}

		//AcquiredTarget
		public bool CheckAcquiredTarget(TriggerProfile trigger) {

			return _autopilot.Targeting.TargetAcquired;

		}

		//LostTarget
		public bool CheckLostTarget(TriggerProfile trigger) {

			return _autopilot.Targeting.TargetLost;

		}

		//SwitchedTarget
		public bool CheckSwitchedTarget(TriggerProfile trigger) {

			return _autopilot.Targeting.TargetSwitched;

		}

		//ChangedTarget
		public bool CheckChangedTarget(TriggerProfile trigger) {

			return _autopilot.Targeting.TargetChanged;

		}

		//TargetInSafezone
		public bool CheckTargetInSafezone(TriggerProfile trigger) {

			return _autopilot.Targeting.HasTarget() && _autopilot.Targeting.Target.InSafeZone();

		}

		//BehaviorTriggerA
		public bool CheckBehaviorTriggerA(TriggerProfile trigger) {

			return _behavior.BehaviorTriggerA;

		}

		//BehaviorTriggerB
		public bool CheckBehaviorTriggerB(TriggerProfile trigger) {

			return _behavior.BehaviorTriggerB;

		}

		//BehaviorTriggerC
		public bool CheckBehaviorTriggerC(TriggerProfile trigger) {

			return _behavior.BehaviorTriggerC;

		}

		//BehaviorTriggerD
		public bool CheckBehaviorTriggerD(TriggerProfile trigger) {

			return _behavior.BehaviorTriggerD;

		}

		//BehaviorTriggerE
		public bool CheckBehaviorTriggerE(TriggerProfile trigger) {

			return _behavior.BehaviorTriggerE;

		}

		//BehaviorTriggerF
		public bool CheckBehaviorTriggerF(TriggerProfile trigger) {

			return _behavior.BehaviorTriggerF;

		}

		//BehaviorTriggerG
		public bool CheckBehaviorTriggerG(TriggerProfile trigger) {

			return _behavior.BehaviorTriggerG;

		}

		//PaymentSuccess
		public bool CheckPaymentSuccess(TriggerProfile trigger) {

			return PaymentSuccessTriggered;

		}

		//PaymentFailure
		public bool CheckPaymentFailure(TriggerProfile trigger) {

			return PaymentFailureTriggered;

		}


        //PaymentSuccess
        public bool CheckAntennaThoughtBubblePercentageReachedMin(TriggerProfile trigger)
        {

            return AntennaThoughtBubblePercentageReachedMinTriggered;

        }

        //PaymentFailure
        public bool CheckAntennaThoughtBubblePercentageReachedMax(TriggerProfile trigger)
        {

            return AntennaThoughtBubblePercentageReachedMaxTriggered;

        }



        //PlayerKnownLocation
        public bool CheckPlayerKnownLocation(TriggerProfile trigger) {

			return KnownPlayerLocationManager.IsPositionInKnownPlayerLocation(RemoteControl.GetPosition(), true, _behavior.Owner.Faction?.Tag);

		}

		//SensorActive
		public bool CheckSensorActive(TriggerProfile trigger) {

			return _behavior.Grid.SensorCheck(trigger.SensorName);

		}

		//SensorIdle
		public bool CheckSensorIdle(TriggerProfile trigger) {

			return _behavior.Grid.SensorCheck(trigger.SensorName, false);

		}

		//Weather
		public bool CheckWeather(TriggerProfile trigger) {

			var weather = MyAPIGateway.Session.WeatherEffects.GetWeather(RemoteControl.GetPosition());
			return !string.IsNullOrWhiteSpace(weather) && trigger.WeatherTypes.Contains(weather);

		}

		//JumpRequested
		public bool JumpRequested(TriggerProfile trigger) {

			var dist = Vector3D.Distance(trigger.JumpStart, _behavior.RemoteControl.GetPosition());
			return dist < trigger.TargetDistance;

		}

		//JumpCompleted
		public bool JumpCompleted(TriggerProfile trigger) {

			var dist = Vector3D.Distance(trigger.JumpStart, _behavior.RemoteControl.GetPosition());
			return dist < trigger.TargetDistance;

		}

        //Position
        public bool Position(TriggerProfile trigger)
        {

            var dist = Vector3D.Distance(trigger.GlobalPosition, _behavior.RemoteControl.GetPosition());
            return dist < trigger.TargetDistance;

        }

        //InsideZone
        public bool InsideZone(TriggerProfile trigger) {

			return ZoneManager.InsideZoneWithName(RemoteControl.GetPosition(), IdsReplacer.ReplaceId(_behavior?.CurrentGrid?.Npc ?? null, trigger.ZoneName));

        }

        //InsideActiveZone
        public bool InsideActiveZone(TriggerProfile trigger) {

			return ZoneManager.InsideZoneWithName(RemoteControl.GetPosition(), IdsReplacer.ReplaceId(_behavior?.CurrentGrid?.Npc ?? null, trigger.ZoneName), true);

		}

		//OutsideZone
		public bool OutsideZone(TriggerProfile trigger) {

			return !ZoneManager.InsideZoneWithName(RemoteControl.GetPosition(), IdsReplacer.ReplaceId(_behavior?.CurrentGrid?.Npc ?? null, trigger.ZoneName));

		}

		//OutsideZone
		public bool OutsideActiveZone(TriggerProfile trigger) {

			return !ZoneManager.InsideZoneWithName(RemoteControl.GetPosition(), IdsReplacer.ReplaceId(_behavior?.CurrentGrid?.Npc ?? null, trigger.ZoneName), true);

		}

		//CheckSession
		public bool CheckSession(TriggerProfile trigger) {

			return !trigger.SessionTriggerActivated;

		}

		//CheckActiveWeaponsPercentage
		public bool CheckActiveWeaponsPercentage(TriggerProfile trigger) {

			float count = _behavior.AutoPilot.Weapons.GetActiveWeaponCount();

			if (count == 0)
				return false;

			return ((count / _behavior.BehaviorSettings.InitialWeaponCount) * 100) >= trigger.PercentageOfWeaponsRemaining;

		}

		//CheckActiveTurretsPercentage
		public bool CheckActiveTurretsPercentage(TriggerProfile trigger) {

			float count = _behavior.AutoPilot.Weapons.GetActiveTurretCount();

			if (count == 0)
				return false;

			return ((count / _behavior.BehaviorSettings.InitialTurretCount) * 100) >= trigger.PercentageOfWeaponsRemaining;

		}

		//CheckActiveGunsPercentage
		public bool CheckActiveGunsPercentage(TriggerProfile trigger) {

			float count = _behavior.AutoPilot.Weapons.GetActiveGunCount();

			if (count == 0)
				return false;

			return ((count / _behavior.BehaviorSettings.InitialGunCount) * 100) >= trigger.PercentageOfWeaponsRemaining;

		}

		//CheckHealthPercentage
		public bool CheckHealthPercentage(TriggerProfile trigger) {

			if (_behavior.CurrentGrid == null || !_behavior.CurrentGrid.ActiveEntity())
				return false;

			var health = _behavior.CurrentGrid.GetCurrentHealth();

			if (health == 0)
				return false;

			return ((health / _behavior.BehaviorSettings.InitialGridIntegrity) * 100) >= trigger.PercentageOfHealthRemaining;

		}

	}

}

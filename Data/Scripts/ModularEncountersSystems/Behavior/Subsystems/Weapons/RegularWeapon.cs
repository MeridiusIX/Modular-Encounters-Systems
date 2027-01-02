using ModularEncountersSystems.Helpers;
using Sandbox.Definitions;
using Sandbox.Game.Entities;
using Sandbox.Game.Weapons;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Text;
using VRage.ModAPI;
using VRage.Game;
using VRageMath;
using Sandbox.Game.Gui;
using ModularEncountersSystems.Behavior.Subsystems.AutoPilot;
using ModularEncountersSystems.Logging;
using VRage.Game.ModAPI;

namespace ModularEncountersSystems.Behavior.Subsystems.Weapons {
	public class RegularWeapon : BaseWeapon, IWeapon{

		internal IMyUserControllableGun _staticGun;
		internal IMyLargeTurretBase _turret;

		internal IMyGunObject<MyGunBase> _gunBase;
		internal MyWeaponDefinition _weaponDefinition;

		public RegularWeapon(IMyTerminalBlock block, IMyRemoteControl remoteControl, IBehavior behavior) : base(block, remoteControl, behavior) {

			if (!_isValid)
				return;

			GetWeaponDefinition(_block);

			if (_weaponDefinition == null) {

				BehaviorLogger.Write(_block.CustomName + " Weapon Definition Not Found", BehaviorDebugEnum.Weapon);
				_isValid = false;
				return;

			}

			foreach (var ammoData in _weaponDefinition.WeaponAmmoDatas) {

				if (ammoData == null)
					continue;

				if (ammoData.RateOfFire > 0)
					_rateOfFire = ammoData.RateOfFire;

			}

			if (_block as IMyLargeTurretBase != null) {

				_isTurret = true;
				_turret = _block as IMyLargeTurretBase;
				_gunBase = _turret as IMyGunObject<MyGunBase>;

			} else if (_block as IMyUserControllableGun != null) {

				_isStatic = true;
				_staticGun = _block as IMyUserControllableGun;
				_gunBase = _staticGun as IMyGunObject<MyGunBase>;

			} else {

				BehaviorLogger.Write(_block.CustomName + " Is Neither Gun Or Turret?", BehaviorDebugEnum.BehaviorSetup);
				_isValid = false;
				return;

			}

			//Get Rate of Fire
			//Determine If Barrage Capable

		}

		public virtual void GetWeaponDefinition(IMyTerminalBlock weapon) {

			MyWeaponBlockDefinition weaponBlockDef;

			if (!DefinitionHelper.WeaponBlockReferences.TryGetValue(weapon.SlimBlock.BlockDefinition.Id, out weaponBlockDef)) {

				BehaviorLogger.Write("No Weapon Definition Found For: " + weapon.SlimBlock.BlockDefinition.Id.ToString(), BehaviorDebugEnum.BehaviorSetup);
				return;

			}

			MyWeaponDefinition weaponDef;

			if (!MyDefinitionManager.Static.TryGetWeaponDefinition(weaponBlockDef.WeaponDefinitionId, out weaponDef)) {

				BehaviorLogger.Write("Weapon Def Null", BehaviorDebugEnum.BehaviorSetup);
				return;

			}

			_weaponDefinition = weaponDef;

		}

		public bool HasAmmo() {

			bool gotAmmoDetails = false;

			if (_currentAmmoMagazine == new MyDefinitionId()) {

				gotAmmoDetails = true;
				GetAmmoDetails();

			}

			if (MyAPIGateway.Session.CreativeMode)
				return true;

			if (_inventory == null || _gunBase == null)
				return false;

			if (_gunBase.GunBase.CurrentAmmo == 0 && !HasUsableMagazine()) {

				if (_weaponSystem.Data.UseAmmoReplenish && _ammoRefills < _weaponSystem.Data.MaxAmmoReplenishments && _isNPCOwned) {

					_pendingAmmoRefill = true;

				} else {

					return false;

				}

			}

			_ammoAmount = _gunBase.GunBase.CurrentAmmo;

			if(!gotAmmoDetails)
				GetAmmoDetails();

			return true;

		}

		private bool HasUsableMagazine() {

			var selectedAmmo = (_block as IMyUserControllableGun)?.SelectedAmmoType;

			if (selectedAmmo != null)
				return _inventory.GetItemAmount(selectedAmmo.Value) >= 1;

			if (_weaponDefinition.AmmoMagazinesId == null)
				return !_inventory.Empty();

			foreach (var magazineId in _weaponDefinition.AmmoMagazinesId) {

				if (_inventory.GetItemAmount(magazineId) >= 1)
					return true;

			}

			return false;

		}

		private void GetAmmoDetails() {

			if (_inventory == null || _gunBase == null)
				return;

			//Ammo Selected In Terminal Takes Priority Over Loaded Ammo
			var ammoMagazine = (_block as IMyUserControllableGun)?.SelectedAmmoType ?? _gunBase.GunBase.CurrentAmmoMagazineId;
			MyAmmoDefinition ammoDef = null;

			if (ammoMagazine == _gunBase.GunBase.CurrentAmmoMagazineId)
				ammoDef = _gunBase.GunBase.CurrentAmmoDefinition;
			else
				DefinitionHelper.NormalAmmoReferences.TryGetValue(ammoMagazine, out ammoDef);

			//Set Ammo Data
			if (ammoMagazine != _currentAmmoMagazine && ammoDef != null) {

				_currentAmmoMagazine = ammoMagazine;
				_ammoMaxTrajectory = ammoDef.MaxTrajectory;


				if (ammoDef as MyMissileAmmoDefinition != null) {

					var missileAmmo = ammoDef as MyMissileAmmoDefinition;
					_ammoInitialVelocity = missileAmmo.MissileSkipAcceleration ? missileAmmo.DesiredSpeed : missileAmmo.MissileInitialSpeed;
					_ammoAcceleration = missileAmmo.MissileSkipAcceleration ? 0 : missileAmmo.MissileAcceleration;

					//Without acceleration, missiles never get faster than their initial speed
					_ammoMaxVelocity = _ammoAcceleration > 0 ? missileAmmo.DesiredSpeed : _ammoInitialVelocity;

				} else {

					_ammoMaxVelocity = ammoDef.DesiredSpeed;
					_ammoInitialVelocity = _ammoMaxVelocity;
					_ammoAcceleration = 0;

				}

			}

		}

		private void StaticWeaponReadiness() {

			_readyToFire = StaticWeaponAlignedToTarget();

		}


		//-------------------------------------------------------
		//------------START INTERFACE METHODS--------------------
		//-------------------------------------------------------

		//--Inherited From Base--
		//IsActive()
		//IsValid()

		public bool CanLockOnGrid(IMyCubeGrid target) {

			if (_isStatic)
				return false;

			if (target == null || _block == null)
				return false;

			if (target.Closed || _block.Closed)
				return false;

			//Ammo Firing Range Check
			if (Vector3D.Distance(target.GetPosition(), _block.GetPosition()) > MaxAmmoTrajectory())
				return false;

			//LOS Check
			if (!TurretHasLOS(target.GetPosition(), _block.GetPosition(), _behavior.CurrentGrid?.LinkedGrids))
				return false;

			return true;

		}

		public IMyEntity CurrentTarget() {

			if (_isTurret) {

				return _turret.HasTarget ? _turret.Target : null;

			}

			return null;

		}

		public void DetermineWeaponReadiness(bool usingTurretController = false) {

			//BehaviorLogger.Write(string.Format("{0} Weapon Ready Check", _block?.CustomName ?? "N/A"), BehaviorDebugEnum.Weapon);
			_readyToFire = true;

			//Valid
			if (!IsValid() || !IsActive()) {

				//BehaviorLogger.Write(" - Not Valid or Ready", BehaviorDebugEnum.Weapon);
				_readyToFire = false;
				return;

			}

			//Ammo
			if (!HasAmmo()) {

				//BehaviorLogger.Write(" - Bad Ammo Result", BehaviorDebugEnum.Weapon);
				_readyToFire = false;
				return;

			}

			if (_isStatic && !_usesTurretController) {

				StaticWeaponReadiness();

			}

			//BehaviorLogger.Write(string.Format("{0} Weapon Ready Result: {1}", _block?.CustomName, _readyToFire), BehaviorDebugEnum.Weapon);

		}

		public void FireOnce() {

			if (_isTurret)
				return;

			if (_isValid && IsActive() && _readyToFire) {

				BehaviorLogger.Write(_block.CustomName + " Fire Once", BehaviorDebugEnum.Weapon);
				_staticGun.ApplyAction("ShootOnce");

			}

		}

		public override bool IsBarrageWeapon() {

			if (!_checkBarrageWeapon) {

				_checkBarrageWeapon = true;

				if (_isStatic && _weaponSystem.Data.UseBarrageFire && _weaponDefinition != null) {

					_isBarrageWeapon = _rateOfFire < _weaponSystem.Data.MaxFireRateForBarrageWeapons;

				}

			}

			return _isBarrageWeapon;

		}

		public override float MaxAmmoTrajectory() {

			if (_ammoMaxTrajectory <= 0)
				GetAmmoDetails();

			return _ammoMaxTrajectory;

		}

		public override void ReplenishAmmo() {

			//Remove ammo that the weapon no longer uses, since it could take up all the space
			if (_pendingAmmoRefill && !FactionHelper.IsIdentityPlayer(_block.OwnerId))
				_inventory.FilterItemsUsingConstraint();

			base.ReplenishAmmo();

		}

		public void SetLockOnTarget() {

			PendingLockOn = false;

			if (!IsValid())
				return;

			_turret.TrackTarget(LockOnTarget);

		}

		public void SetTarget(IMyEntity entity) {

			if (!IsValid() || _isStatic)
				return;

			_turret.TrackTarget(entity);

		}

		public void ToggleFire() {

			if (_isTurret)
				return;

			if (_isValid && IsActive() && _readyToFire && !_isBarrageWeapon) {

				if (!_firing) {

					BehaviorLogger.Write(_block.CustomName + " Start Fire", BehaviorDebugEnum.Weapon);
					_firing = true;
					_staticGun.ApplyAction("Shoot_On");

				}

			} else {

				if (_firing) {

					BehaviorLogger.Write(_block.CustomName + " End Fire", BehaviorDebugEnum.Weapon);
					_firing = false;
					_staticGun.ApplyAction("Shoot_Off");

				}

			}

		}


	}
}

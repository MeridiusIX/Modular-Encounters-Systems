using ModularEncountersSystems.API;
using ModularEncountersSystems.BlockLogic;
using ModularEncountersSystems.Configuration;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Logging;
using ModularEncountersSystems.Spawning;
using ModularEncountersSystems.Spawning.Manipulation;
using ModularEncountersSystems.Spawning.Profiles;
using ModularEncountersSystems.Tasks;
using ProtoBuf;
using Sandbox.Game;
using Sandbox.Game.EntityComponents;
using Sandbox.Game.Weapons;
using Sandbox.ModAPI;
using SpaceEngineers.Game.ModAPI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using VRage;
using VRage.Game.Entity;
using VRage.Game.ModAPI;
using VRage.ModAPI;
using VRageMath;

namespace ModularEncountersSystems.World {

	[Flags]
	public enum NpcAttributes {

		None = 0,
		DigAirTightVoxels = 1,
		ReplenishSystems = 1 << 1,
		IgnoreCleanup = 1 << 2,
		ForceStatic = 1 << 3,
		IsCargoShip = 1 << 4,
		FixSubparts = 1 << 5,
		InitEconomyBlocks = 1 << 6,
		NonPhysicalAmmo = 1 << 7,
		ClearInventory = 1 << 8,
		ShieldActivation = 1 << 9,
		WeaponRandomizationAdjustments = 1 << 10,
		ApplyBehavior = 1 << 11,
		ReleasePrefab = 1 << 12,
		WeaponsRandomized = 1 << 13,
		RivalAiBehaviorSet = 1 << 14,
		RegisterRemoteControlCode = 1 << 15,
		CustomThrustDataUsed = 1 << 16,
		SetMatrixPostSpawn = 1 << 17,
		WeaponRandomizationAggression = 1 << 18,
        ReplenishTanks = 1 << 19,

	}

	[ProtoContract]
	public class NewNpcAttributes {

		[ProtoMember(1)] public bool DigAirTightVoxels;
		[ProtoMember(2)] public bool ReplenishSystems;
		[ProtoMember(3)] public bool IgnoreCleanup;
		[ProtoMember(4)] public bool ForceStatic;
		[ProtoMember(5)] public bool IsCargoShip;
		[ProtoMember(6)] public bool FixSubparts;
		[ProtoMember(7)] public bool InitEconomyBlocks;
		[ProtoMember(8)] public bool NonPhysicalAmmo;
		[ProtoMember(9)] public bool ClearInventory;
		[ProtoMember(10)] public bool ShieldActivation;
		[ProtoMember(11)] public bool WeaponRandomizationAdjustments;
		[ProtoMember(12)] public bool ApplyBehavior;
		[ProtoMember(13)] public bool ReleasePrefab;
		[ProtoMember(14)] public bool WeaponsRandomized;
		[ProtoMember(15)] public bool RivalAiBehaviorSet;
		[ProtoMember(16)] public bool RegisterRemoteControlCode;
		[ProtoMember(17)] public bool CustomThrustDataUsed;
		[ProtoMember(18)] public bool SetMatrixPostSpawn;
		[ProtoMember(19)] public bool WeaponRandomizationAggression;
		[ProtoMember(20)] public bool OldFlagsProcessed;
		[ProtoMember(21)] public bool UseJetpackDisable;
		[ProtoMember(22)] public bool UseDrillDisable;
		[ProtoMember(23)] public bool UsePlayerDisable;
		[ProtoMember(24)] public bool UseNanobotDisable;
		[ProtoMember(25)] public bool UseJumpDisable;
		[ProtoMember(26)] public bool ConfigureTurretControllers;
		[ProtoMember(27)] public bool ReceivedPlayerDamage;
		[ProtoMember(28)] public bool AnnounceSpawnInApi;
		[ProtoMember(29)] public bool ApplyContainerTypes;
		[ProtoMember(30)] public bool UseEnergyDisable;
		[ProtoMember(31)] public bool OwnershipValidation;
		[ProtoMember(32)] public bool NoRC;
		[ProtoMember(33)] public bool ReplenishTanks;

		public NewNpcAttributes() {

			DigAirTightVoxels = false;
			ReplenishSystems = false;
            ReplenishTanks = false;
			IgnoreCleanup = false;
			ForceStatic = false;
			IsCargoShip = false;
			FixSubparts = false;
			InitEconomyBlocks = false;
			NonPhysicalAmmo = false;
			ClearInventory = false;
			ShieldActivation = false;
			WeaponRandomizationAdjustments = false;
			ApplyBehavior = false;
			ReleasePrefab = false;
			WeaponsRandomized = false;
			RivalAiBehaviorSet = false;
			RegisterRemoteControlCode = false;
			CustomThrustDataUsed = false;
			SetMatrixPostSpawn = false;
			WeaponRandomizationAggression = false;
			OldFlagsProcessed = false;
			UseJetpackDisable = false;
			UseDrillDisable = false;
			UsePlayerDisable = false;
			UseNanobotDisable = false;
			UseJumpDisable = false;
			ConfigureTurretControllers = false;
			ReceivedPlayerDamage = false;
			AnnounceSpawnInApi = false;
			ApplyContainerTypes = false;
			UseEnergyDisable = false;
			OwnershipValidation = false;
            NoRC = false;

		}

		public override string ToString() {

			var sb = new StringBuilder();

			if (DigAirTightVoxels)
				sb.Append("DigAirTightVoxels").Append(", ");

			if (ReplenishSystems)
				sb.Append("ReplenishSystems").Append(", ");

			if (ReplenishTanks)
				sb.Append("ReplenishTanks").Append(", ");

			if (IgnoreCleanup)
				sb.Append("IgnoreCleanup").Append(", ");

			if (ForceStatic)
				sb.Append("ForceStatic").Append(", ");

			if (IsCargoShip)
				sb.Append("IsCargoShip").Append(", ");

			if (FixSubparts)
				sb.Append("FixSubparts").Append(", ");

			if (InitEconomyBlocks)
				sb.Append("InitEconomyBlocks").Append(", ");

			if (NonPhysicalAmmo)
				sb.Append("NonPhysicalAmmo").Append(", ");

			if (ClearInventory)
				sb.Append("ClearInventory").Append(", ");

			if (ShieldActivation)
				sb.Append("ShieldActivation").Append(", ");

			if (WeaponRandomizationAdjustments)
				sb.Append("WeaponRandomizationAdjustments").Append(", ");

			if (ApplyBehavior)
				sb.Append("ApplyBehavior").Append(", ");

			if (ReleasePrefab)
				sb.Append("ReleasePrefab").Append(", ");

			if (WeaponsRandomized)
				sb.Append("WeaponsRandomized").Append(", ");

			if (RivalAiBehaviorSet)
				sb.Append("RivalAiBehaviorSet").Append(", ");

			if (RegisterRemoteControlCode)
				sb.Append("RegisterRemoteControlCode").Append(", ");

			if (CustomThrustDataUsed)
				sb.Append("CustomThrustDataUsed").Append(", ");

			if (SetMatrixPostSpawn)
				sb.Append("SetMatrixPostSpawn").Append(", ");

			if (WeaponRandomizationAggression)
				sb.Append("WeaponRandomizationAggression").Append(", ");

			if(UseJetpackDisable)
				sb.Append("UseJetpackDisable").Append(", ");

			if (UseDrillDisable)
				sb.Append("UseDrillDisable").Append(", ");

			if (UsePlayerDisable)
				sb.Append("UsePlayerDisable").Append(", ");

			if (UseNanobotDisable)
				sb.Append("UseNanobotDisable").Append(", ");

			if (UseJumpDisable)
				sb.Append("UseJumpDisable").Append(", ");

			if (ConfigureTurretControllers)
				sb.Append("ConfigureTurretControllers").Append(", ");

			if(AnnounceSpawnInApi)
				sb.Append("AnnounceSpawnInApi").Append(", ");

			if (ApplyContainerTypes)
				sb.Append("ApplyContainerTypes").Append(", ");

			if (UseEnergyDisable)
				sb.Append("UseEnergyDisable").Append(", ");

			if (OwnershipValidation)
				sb.Append("OwnershipValidation").Append(", ");

			if (OldFlagsProcessed)
				sb.Append("OldFlagsProcessed").Append(", ");

			return sb.ToString();

		}

		public void ApplyAttributesFromFlags(NpcAttributes flags) {

			if (flags.HasFlag(NpcAttributes.DigAirTightVoxels))
				DigAirTightVoxels = true;

			if (flags.HasFlag(NpcAttributes.ReplenishSystems))
				ReplenishSystems = true;

			if (flags.HasFlag(NpcAttributes.ReplenishTanks))
				ReplenishTanks = true;

			if (flags.HasFlag(NpcAttributes.IgnoreCleanup))
				IgnoreCleanup = true;

			if (flags.HasFlag(NpcAttributes.ForceStatic))
				ForceStatic = true;

			if (flags.HasFlag(NpcAttributes.IsCargoShip))
				IsCargoShip = true;

			if (flags.HasFlag(NpcAttributes.FixSubparts))
				FixSubparts = true;

			if (flags.HasFlag(NpcAttributes.NonPhysicalAmmo))
				NonPhysicalAmmo = true;

			if (flags.HasFlag(NpcAttributes.ClearInventory))
				ClearInventory = true;

			if (flags.HasFlag(NpcAttributes.ShieldActivation))
				ShieldActivation = true;

			if (flags.HasFlag(NpcAttributes.WeaponRandomizationAdjustments))
				WeaponRandomizationAdjustments = true;

			if (flags.HasFlag(NpcAttributes.ApplyBehavior))
				ApplyBehavior = true;

			if (flags.HasFlag(NpcAttributes.ReleasePrefab))
				ReleasePrefab = true;

			if (flags.HasFlag(NpcAttributes.WeaponsRandomized))
				WeaponsRandomized = true;

			if (flags.HasFlag(NpcAttributes.RivalAiBehaviorSet))
				RivalAiBehaviorSet = true;

			if (flags.HasFlag(NpcAttributes.RegisterRemoteControlCode))
				RegisterRemoteControlCode = true;

			if (flags.HasFlag(NpcAttributes.CustomThrustDataUsed))
				CustomThrustDataUsed = true;

			if (flags.HasFlag(NpcAttributes.SetMatrixPostSpawn))
				SetMatrixPostSpawn = true;

			if (flags.HasFlag(NpcAttributes.WeaponRandomizationAggression))
				WeaponRandomizationAggression = true;

		}

	}

	[ProtoContract]
	public class NpcData {

		//Serialized Data
		[ProtoMember(1)]
		public NpcAttributes OldAttributes;

		[ProtoMember(2)]
		public NpcAttributes OldAppliedAttributes;

		[ProtoMember(3)]
		public SpawningType SpawnType;

		[ProtoMember(4)]
		public string SpawnGroupName;

		[ProtoMember(5)]
		public int ConditionIndex;

		[ProtoMember(6)]
		public int ZoneIndex;

		[ProtoMember(7)]
		public string OriginalPrefabId;

		[ProtoMember(8)]
		public string SpawnerPrefabId;

		[ProtoMember(9)]
		public string BehaviorName;

		[ProtoMember(10)]
		public float BehaviorTriggerDist;

		[ProtoMember(11)]
		public Vector3D StartCoords;

		[ProtoMember(12)]
		public Vector3D EndCoords;

		[ProtoMember(13)]
		public DateTime SpawnTime;

		[ProtoMember(14)]
		public string InitialFaction;

		[ProtoMember(15)]
		public bool FirstAttributesCheck;

		[ProtoMember(16)]
		public bool SecondAttributesCheck;

		[ProtoMember(17)]
		public bool ThirdAttributesCheck;

		//No longer used, despawn attempts are now tracked per grid in GridEntity
		//[ProtoMember(18)]
		//public int DespawnAttempts;

		[ProtoMember(19)]
		public double PrefabSpeed;

		[ProtoMember(20)]
		private string DespawnSource;

		[ProtoMember(21)]
		public bool SpawnedByMES;

		[ProtoMember(22)]
		public long PrimaryRemoteControlId;

		[ProtoMember(23)]
		public Vector3D Forward;

		[ProtoMember(24)]
		public Vector3D Up;

		[ProtoMember(25)]
		public DateTime LastChangeToData;

		[ProtoMember(26)]
		public NewNpcAttributes Attributes;

		[ProtoMember(27)]
		public NewNpcAttributes AppliedAttributes;

		[ProtoMember(28)]
		public string UniqueSpawnIdentifier;

		[ProtoMember(29)]
		public string FriendlyName;

		[ProtoMember(30)]
		public string ChatAuthorName;

		[ProtoMember(31)]
		public List<string> CustomTags;

		[ProtoMember(32)]
		public SpawningType OriginalSpawnType;

		[ProtoMember(33)]
		public string BehaviorTerminationReason;

		[ProtoMember(34)]
		public string OriginalOwnerFaction;

		[ProtoMember(35)]
		public long OriginalOwnerId;

		[ProtoMember(36)]
		public DateTime SpawnGroupTimeStamp;

		[ProtoMember(37)]
		public List<int> ManipulationsUsed;

		[ProtoMember(38)]
		public int Score;

		[ProtoMember(39)]
		public long EventInstanceId;

		[ProtoMember(40)]
		public string CustomVariablesName;

		[ProtoMember(41)]
		public string TerrainTypeName; //Store data for MatchTerrainType in AI conditions

		[ProtoMember(42)]
		public string Context; // arbitrary user data via MESApi

        [ProtoMember(43)]
        public string AntennaThoughtBubble; // arbitrary user data via MESApi


        [ProtoMember(44)]
        public bool AntennaThoughtBubblePercentageActive; // arbitrary user data via MESApi

        [ProtoMember(45)]
        public int AntennaThoughtBubblePercentage; // arbitrary user data via MESApi

		[ProtoMember(46)]
		public Dictionary<string, string> CustomStrings;

		[ProtoMember(47)]
		public Dictionary<string, int> CustomCountersVariables;

		[ProtoMember(48)]
        private List<KeyValuePair<string, Vector3D>> CustomVector3DsSerializeable;

		[ProtoMember(49)]
		public long ParentId;

		[ProtoMember(50)]
        public List<BotEntity> Bots;

		[ProtoMember(51)]
        public List<long> VoxelMapIds;

        [ProtoMember(52)]
        public string DestinationNodeId;

        [ProtoMember(53)]
        public string NextDestinationNodeId;

        [ProtoMember(54)]
        public string SpawnNodeId;

        [ProtoMember(55)]
        public bool JoinedRouteNetwork;

        //Non-Serialized Data
        [ProtoIgnore]
		public Dictionary<string, Vector3D> CustomVector3Ds;

        [ProtoIgnore]
		public ImprovedSpawnGroup SpawnGroup {

			get {

				if (_spawnGroup == null) {

					_spawnGroup = SpawnGroupManager.GetSpawnGroupByName(SpawnGroupName);

				}

				return _spawnGroup;

			}

		}

		[ProtoIgnore]
		private ImprovedSpawnGroup _spawnGroup;

		[ProtoIgnore]
		public SpawnConditionsProfile Conditions {

			get {

				if (_condition == null) {

					if (SpawnGroup != null && ConditionIndex < SpawnGroup.SpawnConditionsProfiles.Count)
						_condition = SpawnGroup.SpawnConditionsProfiles[ConditionIndex];

				}

				return _condition;

			}

		}

		[ProtoIgnore]
		private SpawnConditionsProfile _condition;

		[ProtoIgnore]
		public ZoneConditionsProfile ZoneConditions {

			get {

				if (_zoneCondition == null) {

					if (_condition != null) {

						if (ZoneIndex >= 0 && ZoneIndex < _condition.ZoneConditions.Count)
							_zoneCondition = _condition.ZoneConditions[ZoneIndex];

					}

				}

				return _zoneCondition;

			}

		}

		[ProtoIgnore]
		private ZoneConditionsProfile _zoneCondition;

		[ProtoIgnore]
		public double SecondsSinceSpawn;

		[ProtoIgnore]
		public DateTime SessionTime;

		[ProtoIgnore]
		public double SecondsSinceSessionLive;

		[ProtoIgnore]
		public GridEntity Grid;

		[ProtoIgnore]
		public bool CargoShipDriftCheck;

		[ProtoIgnore]
		public Vector3 CargoShipDriftVelocity;

		[ProtoIgnore]
		public BoolEnum KeenEconomyStation;

		[ProtoIgnore]
		public IMyRemoteControl PrimaryRemoteControl;

		public NpcData() {

			SetDefaults();

		}

		public NpcData(LegacyActiveNPC legacyActiveNPC) {

			SetDefaults();

			this.SpawnGroupName = legacyActiveNPC.SpawnGroupName;
			this.InitialFaction = legacyActiveNPC.InitialFaction;
			this.StartCoords = legacyActiveNPC.StartCoords;
			this.EndCoords = legacyActiveNPC.EndCoords;
			this.PrefabSpeed = legacyActiveNPC.AutoPilotSpeed;

			if (Conditions == null)
				return;

			if (legacyActiveNPC.SpawnType == "SpaceCargoShip")
				this.SpawnType = SpawningType.SpaceCargoShip;

			if (legacyActiveNPC.SpawnType == "RandomEncounter")
				this.SpawnType = SpawningType.RandomEncounter;

			if (legacyActiveNPC.SpawnType == "PlanetaryCargoShip")
				this.SpawnType = SpawningType.PlanetaryCargoShip;

			if (legacyActiveNPC.SpawnType == "PlanetaryInstallation")
				this.SpawnType = SpawningType.PlanetaryInstallation;

			if (legacyActiveNPC.SpawnType == "BossEncounter")
				this.SpawnType = SpawningType.BossEncounter;

			if (legacyActiveNPC.SpawnType == "Other" || legacyActiveNPC.SpawnType == "OtherNPC")
				this.SpawnType = SpawningType.OtherNPC;

			AssignAttributes(SpawnGroup, SpawnType);

			//CleanUp
			if (legacyActiveNPC.CleanupIgnore && !Attributes.IgnoreCleanup)
				Attributes.IgnoreCleanup = true;

		}

		private void SetDefaults() {

			Attributes = new NewNpcAttributes();
			AppliedAttributes = new NewNpcAttributes();

			Attributes.FixSubparts = true;
			SpawnType = SpawningType.None;
			SpawnGroupName = "";
			OriginalPrefabId = "";
			SpawnerPrefabId = "";
			BehaviorName = "";
			BehaviorTriggerDist = 0;
			StartCoords = Vector3D.Zero;
			EndCoords = Vector3D.Zero;
			SpawnTime = MyAPIGateway.Session.GameDateTime;
			LastChangeToData = MyAPIGateway.Session.GameDateTime;
			InitialFaction = "";
			FirstAttributesCheck = false;
			SecondAttributesCheck = false;
			ThirdAttributesCheck = false;
			PrimaryRemoteControlId = 0;
			Forward = Vector3D.Forward;
			Up = Vector3D.Up;
			UniqueSpawnIdentifier = "";
			CustomTags = new List<string>();
			OriginalSpawnType = SpawningType.None;
			BehaviorTerminationReason = "";
			OriginalOwnerFaction = "";
			OriginalOwnerId = 0;
			SpawnGroupTimeStamp = DateTime.MinValue;
			ManipulationsUsed = new List<int>();
			Score = 0;
			EventInstanceId = -1;
			CustomVariablesName = "";
			CustomStrings = new Dictionary<string, string>();
			CustomCountersVariables = new Dictionary<string, int>();
			Bots = new List<BotEntity>();
			VoxelMapIds = new List<long>();
            SpawnNodeId = "";
            JoinedRouteNetwork = false;
			CustomVector3Ds = new Dictionary<string, Vector3D>();
			CustomVector3DsSerializeable = new List<KeyValuePair<string, Vector3D>>();

			FriendlyName = "";
			TerrainTypeName = "";
			_spawnGroup = null;
			SecondsSinceSpawn = 0;
			SessionTime = MyAPIGateway.Session.GameDateTime;
			SecondsSinceSessionLive = 0;
			Grid = null;
            KeenEconomyStation = BoolEnum.None;

            ParentId = 0;

		}

		public void AssignAttributes(ImprovedSpawnGroup spawnGroup, SpawningType type) {

			if(SpawnRequest.IsCargoShip(type))
				Attributes.IsCargoShip = true;

			if (spawnGroup.SpawnConditionsProfiles[ConditionIndex].CutVoxelsAtAirtightCells)
				Attributes.DigAirTightVoxels = true;

			if (spawnGroup.ReplenishSystems)
				Attributes.ReplenishSystems = true;

			if (spawnGroup.ReplenishTanks)
				Attributes.ReplenishTanks = true;

			if (spawnGroup.IgnoreCleanupRules)
				Attributes.IgnoreCleanup = true;

			if (spawnGroup.SpawnConditionsProfiles[ConditionIndex].ForceStaticGrid)
				Attributes.ForceStatic = true;

			if (spawnGroup.InitializeStoreBlocks)
				Attributes.InitEconomyBlocks = true;

			if (spawnGroup.UseNonPhysicalAmmo || Settings.Grids.UseNonPhysicalAmmoForNPCs)
				Attributes.NonPhysicalAmmo = true;

			if (Settings.Grids.RemoveContainerInventoryFromNPCs)
				Attributes.ClearInventory = true;

			Attributes.ReleasePrefab = true;

		}

		public void ProcessPrimaryAttributes() {

			if (Grid == null || !Grid.ActiveEntity())
				return;

			var updateSettings = true;
			FirstAttributesCheck = true;

			if (!AppliedAttributes.OldFlagsProcessed) {

				AppliedAttributes.OldFlagsProcessed = true;
				Attributes.ApplyAttributesFromFlags(OldAttributes);
				AppliedAttributes.ApplyAttributesFromFlags(OldAppliedAttributes);

			}

			SpawnLogger.Write("Processing Primary Attributes For Grid: " + Grid.CubeGrid.CustomName, SpawnerDebugEnum.PostSpawn);

			//ForceStatic
			if (AttributeCheck(Attributes.ForceStatic, AppliedAttributes.ForceStatic)) {

				Grid.CubeGrid.IsStatic = true;
				SpawnLogger.Write(Grid.CubeGrid.CustomName + " Forced To Static Grid After Spawn.", SpawnerDebugEnum.Spawning);
				AppliedAttributes.ForceStatic = true;

			}

			//ReleasePrefab
			if (AttributeCheck(Attributes.ReleasePrefab, AppliedAttributes.ReleasePrefab)) {

				foreach (var prefab in PrefabSpawner.Prefabs) {

					if (prefab.PrefabSubtypeId == this.SpawnerPrefabId) {

						prefab.SpawningInProgress = false;
						break;

					}

				}

				AppliedAttributes.ReleasePrefab = true;

			}

			if (updateSettings)
				Update();

			MyAPIGateway.Utilities.InvokeOnGameThread(() => ProcessSecondaryAttributes());



		}

		public void ProcessSecondaryAttributes() {

			if (Grid == null || !Grid.ActiveEntity())
				return;

			SecondAttributesCheck = true;
			var updateSettings = true;

			SpawnLogger.Write("Processing Secondary Attributes For Grid: " + Grid.CubeGrid.CustomName, SpawnerDebugEnum.PostSpawn);

			if (AttributeCheck(Attributes.ForceStatic, AppliedAttributes.ForceStatic, true)) {

				Grid.CubeGrid.IsStatic = true;
				SpawnLogger.Write(Grid.CubeGrid.CustomName + " Forced To Static Grid After Spawn (Secondary Check).", SpawnerDebugEnum.Spawning);
				AppliedAttributes.ForceStatic = true;

			}

			//SetMatrixPostSpawn
			if (AttributeCheck(Attributes.SetMatrixPostSpawn, AppliedAttributes.SetMatrixPostSpawn)) {
				/*
				SpawnLogger.Write("Setting Matrix Post Spawn", SpawnerDebugEnum.Spawning);
				SpawnLogger.Write("Start Matrix Translation:    " + Grid.CubeGrid.WorldMatrix.Translation, SpawnerDebugEnum.Spawning);
				SpawnLogger.Write("Start Matrix Forward:        " + Grid.CubeGrid.WorldMatrix.Forward, SpawnerDebugEnum.Spawning);
				SpawnLogger.Write("Start Matrix Up:             " + Grid.CubeGrid.WorldMatrix.Up, SpawnerDebugEnum.Spawning);


				var newMatrix = MatrixD.CreateWorld(StartCoords, Forward, Up);
				Grid.CubeGrid.IsStatic = false;
				Grid.CubeGrid.PositionComp.SetWorldMatrix(ref newMatrix);
				Grid.CubeGrid.IsStatic = true;
				//MyVisualScriptLogicProvider.ShowNotificationToAll("Fix MAtrix", 1000);


				SpawnLogger.Write("Provided Matrix Translation: " + newMatrix.Translation, SpawnerDebugEnum.Spawning);
				SpawnLogger.Write("Provided Matrix Forward:     " + newMatrix.Forward, SpawnerDebugEnum.Spawning);
				SpawnLogger.Write("Provided Matrix Up:          " + newMatrix.Up, SpawnerDebugEnum.Spawning);
				SpawnLogger.Write("Final Matrix Translation:    " + Grid.CubeGrid.WorldMatrix.Translation, SpawnerDebugEnum.Spawning);
				SpawnLogger.Write("Final Matrix Forward:        " + Grid.CubeGrid.WorldMatrix.Forward, SpawnerDebugEnum.Spawning);
				SpawnLogger.Write("Final Matrix Up:             " + Grid.CubeGrid.WorldMatrix.Up, SpawnerDebugEnum.Spawning);
				*/
				AppliedAttributes.SetMatrixPostSpawn = true;

			}

			//ReplenishSystems
			if (AttributeCheck(Attributes.ReplenishSystems, AppliedAttributes.ReplenishSystems)) {

				InventoryHelper.ReplenishGridSystems(Grid.CubeGrid, SpawnGroup);
				AppliedAttributes.ReplenishSystems = true;

			}

			//ReplenishTanks
			if (AttributeCheck(Attributes.ReplenishTanks, AppliedAttributes.ReplenishTanks)) {

				AppliedAttributes.ReplenishTanks = true;

			}

			//IgnoreCleanup
			if (!Attributes.IgnoreCleanup && !string.IsNullOrWhiteSpace(Grid.CubeGrid.CustomName) && Grid.CubeGrid.CustomName.Contains("[NPC-IGNORE]"))
				Attributes.IgnoreCleanup = true;

			//FixSubparts
			if (Attributes.FixSubparts) {

				AppliedAttributes.FixSubparts = true;

				foreach (var block in Grid.AllTerminalBlocks) {

					if (block == null || !block.ActiveEntity()) {

						if (block.Block as IMyDoor != null || block.Block as IMyUserControllableGun != null || block.Block as IMyConveyorSorter != null) {

							var color = block.Block.SlimBlock.ColorMaskHSV;
							Grid.CubeGrid.ColorBlocks(block.Block.Min, block.Block.Min, new Vector3(42, 41, 40));
							SafeVisualUpdate(block.Block.SlimBlock);
							Grid.CubeGrid.ColorBlocks(block.Block.Min, block.Block.Min, color);
							SafeVisualUpdate(block.Block.SlimBlock);

							if (MyAPIGateway.Utilities.IsDedicated && block.Block as IMyLargeTurretBase != null && !BlockManager.AllWeaponCoreBlocks.Contains(block.Block.SlimBlock.BlockDefinition.Id)) {

								DebugHelper.FireTurretInSafeDirection(block.Block as IMyLargeTurretBase);

							}

						}

					}

				}

			}

			//WeaponRandomizationAdjustments
			if (AttributeCheck(Attributes.WeaponRandomizationAdjustments, AppliedAttributes.WeaponRandomizationAdjustments, true) && !AppliedAttributes.WeaponRandomizationAggression) {

				TaskProcessor.Tasks.Add(new WeaponRandomizedGrids(Grid));
				AppliedAttributes.WeaponRandomizationAdjustments = true;

			}

			//ApplyBehavior
			if (AttributeCheck(Attributes.ApplyBehavior, AppliedAttributes.ApplyBehavior)) {

				AppliedAttributes.ApplyBehavior = true;

				if (string.IsNullOrEmpty(Grid.CubeGrid.Name) == true) {

					MyVisualScriptLogicProvider.SetName(Grid.CubeGrid.EntityId, Grid.CubeGrid.EntityId.ToString());

				}

				BehaviorLogger.Write("Keen Behavior Initialized", BehaviorDebugEnum.BehaviorSetup);
				MyVisualScriptLogicProvider.SetDroneBehaviourFull(Grid.CubeGrid.EntityId.ToString(), this.BehaviorName, true, false, null, false, null, 10, this.BehaviorTriggerDist);

			}

			//AnnounceSpawnInApi
			if (AttributeCheck(true, AppliedAttributes.AnnounceSpawnInApi)) {

				AppliedAttributes.AnnounceSpawnInApi = true;
				LocalApi.SuccessfulSpawnEvent?.Invoke(Grid?.CubeGrid);

			}

			if (updateSettings)
				Update();

		}

		private void SafeVisualUpdate(IMySlimBlock block) {

			if (block == null)
				return;

			try {

				block.UpdateVisual();

			} catch (Exception e) {

				SpawnLogger.Write("Block Failed To Update Visuals using IMySlimBlock.UpdateVisual(): " + block?.BlockDefinition?.Id.ToString() ?? "null definition", SpawnerDebugEnum.Error, true);
				SpawnLogger.Write(e.ToString(), SpawnerDebugEnum.Error, true);

			}

		}

		public void ProcessTertiaryAttributes() {

			if (Grid == null || !Grid.ActiveEntity())
				return;

			ThirdAttributesCheck = true;
			var updateSettings = true;

			SpawnLogger.Write("Processing Tertiary Attributes For Grid: " + Grid.CubeGrid.CustomName, SpawnerDebugEnum.PostSpawn);

            var lastTask = "";

            try
            {
                //DigAirTightVoxels
                lastTask = "DigAirTightVoxels";
                if (AttributeCheck(Attributes.DigAirTightVoxels, AppliedAttributes.DigAirTightVoxels)) {

                    TaskProcessor.Tasks.Add(new CutVoxels(Grid, SpawnGroup?.SpawnConditionsProfiles[ConditionIndex].CutVoxelSize ?? 2.7));
                    AppliedAttributes.DigAirTightVoxels = true;

                }

                //NonPhysicalAmmo
                lastTask = "NoPhysicalAmmo";
                if (AttributeCheck(Attributes.NonPhysicalAmmo, AppliedAttributes.NonPhysicalAmmo)) {

                    AppliedAttributes.NonPhysicalAmmo = true;
                    InventoryHelper.NonPhysicalAmmoProcessing(Grid.CubeGrid);

                }

                //ShieldActivation
                lastTask = "ShieldActivation";
                if (AttributeCheck(Attributes.ShieldActivation, AppliedAttributes.ShieldActivation)) {

                    NPCShieldManager.ActivateShieldsForNPC(Grid.CubeGrid, true);
                    //AppliedAttributes |= NpcAttributes.ShieldActivation;

                }

                //ApplyContainerTypes
                lastTask = "ApplyContainerTypes";
                if (AttributeCheck(Attributes.ApplyContainerTypes, AppliedAttributes.ApplyContainerTypes)) {

                    AppliedAttributes.ApplyContainerTypes = true;
                    InventoryHelper.ApplyContainerTypes(Grid);

                }

                //ConfigureTurretControllers
                lastTask = "ConfigureTurretControllers";
                if (AttributeCheck(Attributes.ConfigureTurretControllers, AppliedAttributes.ConfigureTurretControllers)) {

                    AppliedAttributes.ConfigureTurretControllers = true;
                    SpawnLogger.Write("Starting Turret Controller Config For Vanilla Weapons", SpawnerDebugEnum.PostSpawn);
                    var turretControllers = new List<BlockEntity>();
                    var tools = new List<BlockEntity>();
                    Grid.GetBlocksOfType<IMyTurretControlBlock>(turretControllers, false);
                    Grid.GetBlocksOfType<IMyUserControllableGun>(tools, false);
                    Grid.GetBlocksOfType<IMyShipToolBase>(tools, false);
                    SpawnLogger.Write(string.Format("[Controllers : {0}] [Weapons/Tools : {1}]", turretControllers.Count, tools.Count), SpawnerDebugEnum.PostSpawn);

                    foreach (var controller in turretControllers) {

                        string key = "";

                        if (controller?.Block?.Storage == null || !controller.Block.Storage.TryGetValue(StorageTools.MesTurretControllerKey, out key)) {

                            //SpawnLogger.Write("Controller Key Not Found", SpawnerDebugEnum.PostSpawn);
                            continue;

                        }

                        var controllerBlock = controller.Block as IMyTurretControlBlock;

                        if (controllerBlock == null) {

                            //SpawnLogger.Write("Controller Block Null", SpawnerDebugEnum.PostSpawn);
                            continue;

                        }

                        for (int i = tools.Count - 1; i >= 0; i--) {

                            string blockKey = "";

                            if (tools[i]?.Block?.Storage == null || !tools[i].Block.Storage.TryGetValue(StorageTools.MesTurretControllerKey, out blockKey)) {

                                //SpawnLogger.Write("Block Key Not Found", SpawnerDebugEnum.PostSpawn);
                                continue;

                            }

                            if (blockKey == key) {

                                SpawnLogger.Write(string.Format("[Controller : {0}] [Linked Tool : {1}]", controllerBlock.CustomName, tools[i].Block.CustomName), SpawnerDebugEnum.PostSpawn);
                                controllerBlock.AddTool(tools[i].FunctionalBlock);
                                tools.RemoveAt(i);

                            } else {

                                //SpawnLogger.Write(string.Format("Keys Not Matched: [{0}] [{1}]", controllerBlock.CustomName, tools[i].Block.CustomName), SpawnerDebugEnum.PostSpawn);

                            }

                        }

                    }

                }

                Grid.RefreshSubGrids();

                //OwnershipValidation
                lastTask = "OwnershipValidation";
                if (Attributes.OwnershipValidation && !AppliedAttributes.OwnershipValidation && SpawnGroup.MesSpawnGroup) {

                    AppliedAttributes.OwnershipValidation = true;

                    if (Grid.CubeGrid.BigOwners.Count == 0 && OriginalOwnerId != 0) {

                        var originalFactionTag = MyAPIGateway.Session.Factions.TryGetPlayerFaction(OriginalOwnerId)?.Tag ?? "Nobody";
                        var currentFactionTag = "Nobody";

                        SpawnLogger.Write(string.Format("Ship From " + SpawnGroupName + " Spawned With Wrong Ownership. Expected [{0}] ; Got [{1}]. Attempting Correction.", originalFactionTag, currentFactionTag), SpawnerDebugEnum.Error, true);

                        var gridList = new List<IMyCubeGrid>();
                        MyAPIGateway.GridGroups.GetGroup(Grid.CubeGrid, GridLinkTypeEnum.Physical, gridList);

                        foreach (var grid in gridList) {

                            if (grid == null)
                                continue;

                            grid.ChangeGridOwnership(OriginalOwnerId, VRage.Game.MyOwnershipShareModeEnum.Faction);

                        }

                    } else if (Grid.CubeGrid.BigOwners.Count > 0 && Grid.CubeGrid.BigOwners[0] != OriginalOwnerId) {

                        var originalFactionTag = MyAPIGateway.Session.Factions.TryGetPlayerFaction(OriginalOwnerId)?.Tag ?? "Nobody";
                        var currentFactionTag = MyAPIGateway.Session.Factions.TryGetPlayerFaction((Grid.CubeGrid.BigOwners.Count > 0) ? Grid.CubeGrid.BigOwners[0] : 0)?.Tag ?? "Nobody";
                        SpawnLogger.Write(string.Format("Ship From " + SpawnGroupName + " Spawned With Wrong Ownership. Expected [{0}] ; Got [{1}].", originalFactionTag, currentFactionTag), SpawnerDebugEnum.Error, true);

                    }


                }

                //InitEconomyBlocks
                lastTask = "InitEconomyBlocks";
                if (AttributeCheck(Attributes.InitEconomyBlocks, AppliedAttributes.InitEconomyBlocks)) {

                    AppliedAttributes.InitEconomyBlocks = true;
                    EconomyHelper.InitNpcStoreBlock(Grid.CubeGrid, SpawnGroup);

                }

                //InhibitorActivation
                lastTask = "UseJetpackDisable";
                if (Attributes.UseJetpackDisable && !AppliedAttributes.UseJetpackDisable && !HasInhibitor("Jetpack")) {

                    var randBlock = Grid.RandomTerminalBlock();

                    if (randBlock != null && randBlock.ActiveEntity()) {

                        var inhibitorLogic = new JetpackInhibitor(randBlock);
                        Grid.Inhibitors.Add(randBlock);

                    }

                } else {

                    AppliedAttributes.UseJetpackDisable = true;

                }

                lastTask = "UseDrillDisable";
                if (Attributes.UseDrillDisable && !AppliedAttributes.UseDrillDisable && !HasInhibitor("Drill")) {

                    var randBlock = Grid.RandomTerminalBlock();

                    if (randBlock != null && randBlock.ActiveEntity()) {

                        var inhibitorLogic = new DrillInhibitor(randBlock);
                        Grid.Inhibitors.Add(randBlock);

                    }

                } else {

                    AppliedAttributes.UseDrillDisable = true;

                }

                lastTask = "UseJumpDisable";
                if (Attributes.UseJumpDisable && !AppliedAttributes.UseJumpDisable && !HasInhibitor("JumpDrive")) {

                    var randBlock = Grid.RandomTerminalBlock();

                    if (randBlock != null && randBlock.ActiveEntity()) {

                        var inhibitorLogic = new JumpDriveInhibitor(randBlock);
                        Grid.Inhibitors.Add(randBlock);

                    }

                } else {

                    AppliedAttributes.UseJumpDisable = true;

                }

                lastTask = "UseNanobotDisable";
                if (Attributes.UseNanobotDisable && !AppliedAttributes.UseNanobotDisable && !HasInhibitor("Nanobot")) {

                    var randBlock = Grid.RandomTerminalBlock();

                    if (randBlock != null && randBlock.ActiveEntity()) {

                        var inhibitorLogic = new NanobotInhibitor(randBlock);
                        Grid.Inhibitors.Add(randBlock);

                    }

                } else {

                    AppliedAttributes.UseNanobotDisable = true;

                }

                lastTask = "UsePlayerDisable";
                if (Attributes.UsePlayerDisable && !AppliedAttributes.UsePlayerDisable && !HasInhibitor("Player")) {

                    var randBlock = Grid.RandomTerminalBlock();

                    if (randBlock != null && randBlock.ActiveEntity()) {

                        var inhibitorLogic = new PlayerInhibitor(randBlock);
                        Grid.Inhibitors.Add(randBlock);

                    }

                } else {

                    AppliedAttributes.UsePlayerDisable = true;

                }

                if (updateSettings)
                    Update();

            }
            catch (Exception e)
            {
			    SpawnLogger.Write($"{Grid.CubeGrid.CustomName}: Error while processing tertiary attributes on task: '{lastTask}'", SpawnerDebugEnum.Error, true);
                throw (e);
            }
		}

		public bool HasInhibitor(string type) {

			for (int i = Grid.LinkedGrids.Count - 1; i >= 0; i--) {

				if (!Grid.LinkedGrids[i].ActiveEntity())
					continue;

				for (int j = Grid.LinkedGrids[i].Inhibitors.Count - 1; j >= 0; j--) {

					var block = Grid.LinkedGrids[i].Inhibitors[j];

					if (block == null || !block.ActiveEntity())
						continue;

					if (!block.Block.SlimBlock.BlockDefinition.Id.SubtypeName.Contains(type))
						continue;

					var functional = block.Block as IMyFunctionalBlock;

					if (functional != null)
						functional.Enabled = true;

					return true;

				}

			}

			return false;

		}

		private bool AttributeCheck(bool attribute, bool appliedAttribute, bool force = false) {

			return attribute && (!appliedAttribute || force);

		}

		public void Update()
        {
			if (Grid != null && MyAPIGateway.Session != null && Grid.ActiveEntity() && Grid.Npc == this)
            {
                CustomVector3DsSerializeable = CustomVector3Ds.ToList();

				LastChangeToData = MyAPIGateway.Session.GameDateTime;
                //VRage.Utils.MyLog.Default.WriteLine(">>>>>>>>>>>>>>>>>>>>>>>>> NpcData Serialization Bot Count '" +  Grid?.Npc?.Grid?.GridName + "': " + Bots.Count);
				SerializationHelper.SaveDataToEntity<NpcData>(Grid?.CubeGrid, this, StorageTools.NpcDataKey);
			}
		}

        public void Deserialized()
        {
            CustomVector3Ds.Clear();
            foreach (var entry in CustomVector3DsSerializeable)
            {
                CustomVector3Ds[entry.Key] = entry.Value;
            }

            //VRage.Utils.MyLog.Default.WriteLine(">>>>>>>>>>>>>>>>>>>>>>>>> NpcData Deserialization Bot Count '" +  Grid?.Npc?.Grid?.GridName + "': " + Bots.Count);
            foreach (var bot in Bots)
                MyAPIGateway.Utilities.InvokeOnGameThread(() => bot.RefreshBotEntity(this));
        }

        public string GetGPS(string name, Vector3D vector)
        {
            var gps = "GPS:" + name + ":" + vector.X + ":" + vector.Y + ":" + vector.Z + ":#FF82F175:";
            return gps;
        }

        public void RemoveBots(List<string> tags = null)
        {
            for (int i = Bots.Count - 1; i >= 0; i--)
            {
                if (tags != null && tags.Count > 0)
                {
                    foreach (var tag in tags)
                    {
                        if (Bots[i].Tags.Contains(tag))
                        {
                            Bots[i].EjectFromSeat();
                            Bots[i].Bot.Close();
                            Bots.RemoveAtFast(i);
                            break;
                        }
                    }
                }
                else
                {
                    Bots[i].EjectFromSeat();
                    Bots[i].Bot.Close();
                    Bots.RemoveAtFast(i);
                }
            }

            BotManager.RefreshAllBots();
        }

        public void EjectBots(List<string> tags = null)
        {
            foreach (var bot in Bots)
            {
                if (tags != null && tags.Count > 0)
                {
                    foreach (var tag in tags)
                    {
                        if (bot.Tags.Contains(tag) && !bot.IsBotStandingCharacter())
                        {
                            bot.EjectFromSeat();
                            continue;
                        }
                    }
                }
                else
                {
                    if (!bot.IsBotStandingCharacter())
                    {
                        bot.EjectFromSeat();
                    }
                }
            }
        }

		public override string ToString() {

			var sb = new StringBuilder();

			sb.Append(" - Attributes:                ").Append(Attributes.ToString()).AppendLine();
			sb.Append(" - AppliedAttributes:         ").Append(AppliedAttributes.ToString()).AppendLine();
			sb.Append(" - SpawnType:                 ").Append(SpawnType.ToString()).AppendLine();
			sb.Append(" - OriginalSpawnType:         ").Append(OriginalSpawnType.ToString()).AppendLine();
			sb.Append(" - SpawnGroupName:            ").Append(!string.IsNullOrWhiteSpace(SpawnGroupName) ? SpawnGroupName : "N/A").AppendLine();
			sb.Append(" - Mod Name:                  ").Append(SpawnGroup?.SpawnGroup?.Context?.ModName ?? "Unknown or Vanilla").AppendLine();
			sb.Append(" - Mod ID:                    ").Append(SpawnGroup?.SpawnGroup?.Context?.ModId ?? "0").AppendLine();
			sb.Append(" - ConditionIndex:            ").Append(ConditionIndex.ToString()).AppendLine();
			sb.Append(" - ZoneIndex:                 ").Append(ZoneIndex.ToString()).AppendLine();
			sb.Append(" - ZoneCondition:             ").Append(ZoneIndex >= 0 ? (!string.IsNullOrWhiteSpace(ZoneConditions?.ProfileSubtypeId) ? ZoneConditions.ProfileSubtypeId : "Profile Id Null or Empty") : "N/A").AppendLine();
			sb.Append(" - OriginalPrefabId:          ").Append(!string.IsNullOrWhiteSpace(OriginalPrefabId) ? OriginalPrefabId : "N/A").AppendLine();
			sb.Append(" - SpawnerPrefabId:           ").Append(!string.IsNullOrWhiteSpace(SpawnerPrefabId) ? SpawnerPrefabId : "N/A").AppendLine();
			sb.Append(" - BehaviorName:              ").Append(!string.IsNullOrWhiteSpace(BehaviorName) ? BehaviorName : "N/A").AppendLine();
			sb.Append(" - BehaviorTriggerDist:       ").Append(BehaviorTriggerDist.ToString()).AppendLine();
			sb.Append(" - StartCoords:               ").Append(GetGPS("StartCoords",StartCoords)).AppendLine();
			sb.Append(" - Start Coords Dist:         ").Append(Vector3D.Distance(StartCoords, Grid.GetPosition())).AppendLine();
			var startEndDir = Vector3D.Normalize(EndCoords - StartCoords);
			var startPosDir = Vector3D.Normalize(Grid.GetPosition() - StartCoords);
			sb.Append(" - Start/End Angle:           ").Append(VectorHelper.GetAngleBetweenDirections(startEndDir, startPosDir)).AppendLine();
			sb.Append(" - EndCoords:                 ").Append(GetGPS("EndCoords", EndCoords)).AppendLine();
			sb.Append(" - End Coords Dist            ").Append(Vector3D.Distance(EndCoords, Grid.GetPosition())).AppendLine();
			var endStartDir = Vector3D.Normalize(StartCoords - EndCoords);
			var endPosDir = Vector3D.Normalize(Grid.GetPosition() - EndCoords);
			sb.Append(" - Start/End Angle:           ").Append(VectorHelper.GetAngleBetweenDirections(endStartDir, endPosDir)).AppendLine();
			sb.Append(" - SpawnTime:                 ").Append(SpawnTime != null ? SpawnTime.ToString() : "N/A").AppendLine();
			sb.Append(" - LastChangeToData:          ").Append(LastChangeToData != null ? LastChangeToData.ToString() : "N/A").AppendLine();
			sb.Append(" - InitialFaction:            ").Append(!string.IsNullOrWhiteSpace(InitialFaction) ? InitialFaction : "N/A").AppendLine();
			foreach (var grid in Grid.LinkedGrids) sb.Append(" - DespawnAttempts:     ").Append(grid.CubeGrid?.CustomName + " (").Append(grid.DespawnAttempts + ")").AppendLine();
			sb.Append(" - PrefabSpeed:               ").Append(PrefabSpeed.ToString()).AppendLine();
			sb.Append(" - DespawnSource:             ").Append(!string.IsNullOrWhiteSpace(DespawnSource) ? DespawnSource : "N/A").AppendLine();
			sb.Append(" - SpawnedByMES:              ").Append(SpawnedByMES.ToString()).AppendLine();
			sb.Append(" - OriginalFaction:           ").Append(OriginalOwnerFaction).AppendLine();
			sb.Append(" - OriginalOwnerId:           ").Append(OriginalOwnerId).AppendLine();
			sb.Append(" - OriginalName:              ").Append(FriendlyName).AppendLine();
			sb.Append(" - Score (WIP):               ").Append(Score).AppendLine();
			sb.Append(" - EventInstanceId:           ").Append(EventInstanceId).AppendLine();
			sb.Append(" - DestinationNodeId:         ").Append(DestinationNodeId).AppendLine();
			sb.Append(" - NextDestinationNodeId:     ").Append(NextDestinationNodeId).AppendLine();
			sb.Append(" - SpawnNodeId:               ").Append(SpawnNodeId).AppendLine();

            List<string> voxelMaps = new List<string>();
            if (VoxelMapIds != null)
                foreach (var id in VoxelMapIds)
                {
                    IMyEntity vm = null;
                    if (MyAPIGateway.Entities.TryGetEntityById(id, out vm) && vm as IMyVoxelMap != null)
                        voxelMaps.Add((vm as IMyVoxelMap).StorageName);
                }
			sb.Append(" - VoxelMaps:           ").Append(string.Join(", ", voxelMaps)).AppendLine();

            sb.AppendLine();
            sb.Append(" - Bots:                ").Append(Bots.Count).AppendLine();
            foreach (var bot in Bots) bot.GetBotInfo(sb);

            sb.AppendLine();
            sb.Append(" - CustomVariables").AppendLine();

            sb.Append("    - CustomVariablesName: ").Append(CustomVariablesName).AppendLine();

            sb.Append("    - CustomStrings: ").Append(CustomStrings.Count).AppendLine();
            foreach (var item in CustomStrings) sb.Append($"       - {item.Key}: {item.Value}").AppendLine();

            sb.Append("    - CustomCountersVariables: ").Append(CustomCountersVariables.Count).AppendLine();
            foreach (var item in CustomCountersVariables) sb.Append($"       - {item.Key}: {item.Value}").AppendLine();

            sb.Append("    - CustomVector3Ds: ").Append(CustomVector3Ds.Count).AppendLine();
            foreach (var item in CustomVector3Ds) sb.Append($"       - {item.Key}: {item.Value}").AppendLine();

			return sb.ToString();
		}

	}

}

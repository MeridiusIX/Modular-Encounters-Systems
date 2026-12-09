using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Logging;
using ModularEncountersSystems.Missions;
using ModularEncountersSystems.World;
using Sandbox.Game;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Text;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Game.ObjectBuilders.Definitions;

namespace ModularEncountersSystems.Spawning.Profiles {

	public class ContractBlockProfile {

		public string ProfileSubtypeId;
		public bool SetupComplete;


		public int MinContracts;
		public int MaxContracts;

		public List<string> MissionIds;


		public Dictionary<string, Action<string, object>> EditorReference;

		public ContractBlockProfile() {

			ProfileSubtypeId = "";
			SetupComplete = false;


			MinContracts = -1;
			MaxContracts = -1;


			MissionIds = new List<string>();


			EditorReference = new Dictionary<string, Action<string, object>> {

				{"MinContracts", (s, o) => TagParse.TagIntCheck(s, ref MinContracts) },
				{"MaxContracts", (s, o) => TagParse.TagIntCheck(s, ref MaxContracts) },


				{"MissionIds", (s, o) => TagParse.TagStringListCheck(s, ref MissionIds) },



			};

		}


		public void InitTags(string customData) {

			if (string.IsNullOrWhiteSpace(customData) == false) {

				var descSplit = customData.Split('\n');

				foreach (var tag in descSplit) {

					EditValue(tag);

				}

			}

		}

		public void EditValue(string receivedValue) {

			var processedTag = TagParse.ProcessTag(receivedValue);

			if (processedTag.Length < 2)
				return;

			Action<string, object> referenceMethod = null;

			if (!EditorReference.TryGetValue(processedTag[0], out referenceMethod))
				//TODO: Notes About Value Not Found
				return;

			referenceMethod?.Invoke(receivedValue, null);

		}

		public void ApplyProfileToBlock(BlockEntity block, NpcData npcData, bool clearExisting = true) {

			if (block == null) {

				BehaviorLogger.Write(" - Contract Block Null", BehaviorDebugEnum.Action);
				return;

			}


            if (clearExisting)
            {
				InGameContractManager.ClearBlockContracts(block.Entity.EntityId);

			}


			var missionIds = new List<string>();

			for (int i = 0; i < MissionIds.Count; i++)
			{
				MissionProfile missionprofile = null;

				if (!ProfileManager.MissionProfiles.TryGetValue(MissionIds[i], out missionprofile))
				{

					BehaviorLogger.Write(ProfileSubtypeId + ": Couldn't find Mission Profile With Name: " + MissionIds[i], BehaviorDebugEnum.Action);
					continue;

				}

				missionIds.Add(MissionIds[i]);
			}

			var maxContracts = MaxContracts >= 0 ? MaxContracts : missionIds.Count;
			var minContracts = MinContracts >= 0 ? Math.Min(MinContracts, maxContracts) : maxContracts;
			var contractCount = MathTools.RandomBetween(minContracts, maxContracts + 1);

			while (missionIds.Count > contractCount && missionIds.Count > 0)
				missionIds.RemoveAt(MathTools.RandomBetween(0, missionIds.Count));

			for (int i = 0; i < missionIds.Count; i++)
			{
                MyAddContractResultWrapper result;
				var mission = new Mission(missionIds[i], npcData);
				if (!mission.Init(out result, block))
                {
					//MyVisualScriptLogicProvider.ShowNotificationToAll($"Failed  {MissionIds[i]}", 5000);
				}

			}



		}


	}

}

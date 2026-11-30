using ModularEncountersSystems.Configuration;
using ModularEncountersSystems.Core;
using ModularEncountersSystems.Tasks;
using ModularEncountersSystems.Helpers;
using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using Sandbox.Game;
using System.Text;
using ModularEncountersSystems.Logging;
using VRageMath;
using VRage.Game.ModAPI;
using Sandbox.ModAPI.Contracts;
using VRage.Game;
using ModularEncountersSystems.Entities;
using System.Diagnostics.Contracts;
using VRage.ModAPI;
using System.Linq;

namespace ModularEncountersSystems.Missions
{
    public static class InGameContractManager
    {
        public static List<long> ContractsForRemoval = new List<long>();
        private static string _saveContractsForRemovalName = "MES-ContractsForRemoval";

        // contract stuff
        public static List<Contract> GeneratedContracts = new List<Contract>();
        public static List<ActiveContract> ActiveContracts = new List<ActiveContract>();
        private static string _saveActiveContractsName = "MES-ActiveContracts";


        public static void Setup()
        {
            MES_SessionCore.SaveActions += SaveData;
            MES_SessionCore.UnloadActions += UnloadData;
            TaskProcessor.Tick100.Tasks += ProcessIngameContract;

            MyVisualScriptLogicProvider.ContractAbandoned += ContractAbandoned;
            MyVisualScriptLogicProvider.ContractFailed += ContractFailed;
            MyVisualScriptLogicProvider.ContractFinished += ContractFinished;
            MyVisualScriptLogicProvider.ContractAccepted += ContractAccepted;

            MyAPIGateway.ContractSystem.CustomCanActivateContract = CustomCanActivateContract;

            string ContractsForRemovalNameString = "";
            if (MyAPIGateway.Utilities.GetVariable<string>(_saveContractsForRemovalName, out ContractsForRemovalNameString))
            {
                var ContractsForRemovalSerialized = Convert.FromBase64String(ContractsForRemovalNameString);
                ContractsForRemoval = MyAPIGateway.Utilities.SerializeFromBinary<List<long>>(ContractsForRemovalSerialized);
            }

            string ActiveContractsString = "";
            if (MyAPIGateway.Utilities.GetVariable<string>(_saveActiveContractsName, out ActiveContractsString))
            {
                var ActiveContractsSerialized = Convert.FromBase64String(ActiveContractsString);
                ActiveContracts = MyAPIGateway.Utilities.SerializeFromBinary<List<ActiveContract>>(ActiveContractsSerialized);
            }

            if (ContractsForRemoval == null)
                ContractsForRemoval = new List<long>();

            for (int i = ContractsForRemoval.Count - 1; i >= 0; i--)
            {
                MyAPIGateway.ContractSystem.RemoveContract(ContractsForRemoval[i]);
                ContractsForRemoval.RemoveAt(i);
            }

            if (ActiveContracts == null)
                ActiveContracts = new List<ActiveContract>();

            SaveData();
        }

        // This adds the PersistantEventConditionIds to the activation checks of Custom-type contracts.
        public static MyActivationCustomResults CustomCanActivateContract(long contractId, long playerId)
        {
            MyActivationCustomResults result = MyActivationCustomResults.Success;

            foreach (var contract in GeneratedContracts)
            {
                if (contract.ContractId == contractId)
                {
                    if (!contract.MissionReference.RunEventConditions())
                    {
                        // TODO: See if this is better than a chat message or not. Might be obstructed by the contracts screen.
                        MyVisualScriptLogicProvider.ShowNotification("You do not meet the requirements to accept this contract.", 20000, "Red", playerId);
                        result = MyActivationCustomResults.Fail_General;
                        break;
                    }
                }
            }

            return result;
        }

        public static void ContractAccepted(long contractId, MyDefinitionId contractDefinitionId, long acceptingPlayerId, bool isPlayerMade, long startingBlockId, long startingFactionId, long startingStationId)
        {
            if (isPlayerMade)
            {
                for (int i = GeneratedContracts.Count - 1; i >= 0; i--)
                {
                    var contract = GeneratedContracts[i];

                    if (contract.ContractId == contractId)
                    {
                        if (!contract.MissionReference.RunEventConditions())
                        {
                            MyVisualScriptLogicProvider.SendChatMessageColored("Contract no longer available. We apologize for the inconvenience", Color.Olive, "Contracts", acceptingPlayerId);

                            //Eventconditions not satisfied remove contract;
                            PurgeContractsWithMissionSubtypeId(contract.MissionReference.ProfileSubtypeId);

                            var player = PlayerManager.GetPlayerWithIdentityId(acceptingPlayerId);
                            if (player != null)
                                player.Player.RequestChangeBalance(contract.MissionReference.Collateral);

                            GeneratedContracts.RemoveAt(i);
                            ContractsForRemoval.Remove(contract.ContractId);
                            return;
                        }

                        if (contract.TryToActivateCustomContract(acceptingPlayerId))
                        {
                            GeneratedContracts.RemoveAt(i);
                            ContractsForRemoval.Remove(contract.ContractId);
                        }
                        else
                        {
                            //PlayerConditions not satisfied, so reAdd the contract to the block
                            MyAPIGateway.Utilities.InvokeOnGameThread(() =>
                            {
                                MyAPIGateway.ContractSystem.RemoveContract(contractId);
                            });

                            var player = PlayerManager.GetPlayerWithIdentityId(acceptingPlayerId);

                            if (player != null)
                                player.Player.RequestChangeBalance(contract.MissionReference.Collateral);

                            GeneratedContracts.RemoveAt(i);
                            ContractsForRemoval.Remove(contract.ContractId);
                            contract.MissionReference.ReAddContractToBlock(contract.ContractId);
                        }

                        return;
                    }
                }
            }
        }

        public static void ContractAbandoned(long contractId, MyDefinitionId contractDefinitionId, long acceptingPlayerId, bool isPlayerMade, long startingBlockId, long startingFactionId, long startingStationId)
        {
            if (isPlayerMade)
            {
                var contract = GetActiveContract(contractId);

                if (contract == null)
                    return;

                MissionProfile missionProfile;
                if (ProfileManager.MissionProfiles.TryGetValue(contract.MissionProfileSubtypeId, out missionProfile))
                {
                    if (missionProfile.PreventAbandon)
                    {
                        IMyEntity entity;
                        if (MyAPIGateway.Entities.TryGetEntityById(contract.BlockId, out entity))
                        {
                            var grid = GridManager.GetGridEntity((entity as IMyCubeBlock)?.CubeGrid);
                            if (grid != null)
                            {
                                BlockEntity contractBlock = null;
                                foreach (var cb in grid.Contracts)
                                {
                                    if (cb.GetEntityId() == contract.BlockId)
                                        contractBlock = cb;
                                }

                                if (contractBlock != null)
                                {
                                    var mission = new Mission(contract.MissionProfileSubtypeId, grid.Npc);

                                    MyAddContractResultWrapper result;
                                    mission.Init(out result, contractBlock);

                                    MyAPIGateway.ContractSystem.AcceptContract(acceptingPlayerId, result.ContractId);
                                    RemoveActiveContractInternal(contractId);
                                    return;
                                }
                            }
                        }
                    }
                }

                for (int i = 0; i < Events.EventManager.EventsList.Count; i++)
                {
                    var thisEvent = Events.EventManager.EventsList[i];

                    if (!thisEvent.Valid)
                        continue;

                    var thisEventTag = $"Abandoned@{contractId}";
                    if (thisEvent.Profile.Tags.Contains(thisEventTag))
                    {
                        thisEvent.ActivateEventActions();
                        thisEvent.RunCount++;
                    }
                }

                var PlayerList = new List<long>();

                foreach (var player in PlayerManager.Players)
                {
                    if (player.ProgressionData.Tags.Contains($"LeadPlayer@{contractId}"))
                    {
                        player.ProgressionData.Tags.Remove($"LeadPlayer@{contractId}");
                    }

                    if (player.ProgressionData.Tags.Contains($"@{contractId}"))
                    {
                        PlayerList.Add(player.Player.IdentityId);
                        player.ProgressionData.Tags.Remove($"@{contractId}");
                    }

                }
                //MyVisualScriptLogicProvider.ShowNotificationToAll("ContractAbandoned", 15000, "Red");

                FactionHelper.ChangePlayerReputationWithFactions(null, -contract.FailReputationPrice, PlayerList, contract.FactionTag, false, -1501, 1501);
                RemoveActiveContractInternal(contractId);
            }
        }

        public static void ContractFailed(long contractId, MyDefinitionId contractDefinitionId, long acceptingPlayerId, bool isPlayerMade, long startingBlockId, long startingFactionId, long startingStationId, bool IsAbandon)
        {
            if (isPlayerMade)
            {
                var contract = GetActiveContract(contractId);

                if (contract == null)
                    return;

                for (int i = 0; i < Events.EventManager.EventsList.Count; i++)
                {
                    var thisEvent = Events.EventManager.EventsList[i];

                    if (!thisEvent.Valid)
                        continue;

                    var thisEventTag = $"Failed@{contractId}";
                    if (thisEvent.Profile.Tags.Contains(thisEventTag))
                    {
                        thisEvent.ActivateEventActions();
                        thisEvent.RunCount++;
                    }
                }

                foreach (var player in PlayerManager.Players)
                {
                    if (player.ProgressionData.Tags.Contains($"LeadPlayer@{contractId}"))
                        player.ProgressionData.Tags.Remove($"LeadPlayer@{contractId}");

                    if (player.ProgressionData.Tags.Contains($"@{contractId}"))
                        player.ProgressionData.Tags.Remove($"@{contractId}");
                }

                RemoveActiveContractInternal(contractId);
            }
        }

        public static void ContractFinished(long contractId, MyDefinitionId contractDefinitionId, long acceptingPlayerId, bool isPlayerMade, long startingBlockId, long startingFactionId, long startingStationId)
        {
            if (isPlayerMade)
            {
                var contract = GetActiveContract(contractId);

                if (contract == null)
                    return;

                var PlayerList = new List<long>();

                foreach (var player in PlayerManager.Players)
                {
                    if (player.ProgressionData.Tags.Contains($"LeadPlayer@{contractId}"))
                    {
                        //player.Player.RequestChangeBalance(contract.Reward); Keen is able to this. But not reputation
                        player.ProgressionData.Tags.Remove($"LeadPlayer@{contractId}");
                    }

                    if (player.ProgressionData.Tags.Contains($"@{contractId}"))
                    {
                        PlayerList.Add(player.Player.IdentityId);
                        player.ProgressionData.Tags.Remove($"@{contractId}");
                    }
                }

                FactionHelper.ChangePlayerReputationWithFactions(null, contract.ReputationReward, PlayerList, contract.FactionTag, false, -1501, 1501);

                if (!string.IsNullOrEmpty(contract.ActivateBooleanNameOnSucces))
                    MyAPIGateway.Utilities.SetVariable<bool>(contract.ActivateBooleanNameOnSucces, true);

                RemoveActiveContractInternal(contractId);
            }
        }

        public static void ProcessIngameContract()
        {
            // To Do
            // Loop through GeneratedContracts and  check the state MyAPIGateway.ContractSystem.GetContractState()
            //remove any from the generatedcontract list

        }

        public static void SaveData()
        {
            var contractListSerialized = MyAPIGateway.Utilities.SerializeToBinary<List<long>>(ContractsForRemoval);
            var contractListString = Convert.ToBase64String(contractListSerialized);
            MyAPIGateway.Utilities.SetVariable<string>(_saveContractsForRemovalName, contractListString);

            var ActiveContractsSerialized = MyAPIGateway.Utilities.SerializeToBinary<List<ActiveContract>>(ActiveContracts);
            var ActiveContractsString = Convert.ToBase64String(ActiveContractsSerialized);
            MyAPIGateway.Utilities.SetVariable<string>(_saveActiveContractsName, ActiveContractsString);
        }

        public static void UnloadData()
        {
            //Unregister Any Actions/Events That Were Registered in Setup()
            MES_SessionCore.SaveActions -= SaveData;
            MES_SessionCore.UnloadActions -= UnloadData;
            TaskProcessor.Tick100.Tasks -= ProcessIngameContract;

            MyVisualScriptLogicProvider.ContractAbandoned -= ContractAbandoned;
            MyVisualScriptLogicProvider.ContractFailed -= ContractFailed;
            MyVisualScriptLogicProvider.ContractFinished -= ContractFinished;

            MyVisualScriptLogicProvider.ContractAccepted -= ContractAccepted;
        }

        public static void PurgeContract(long ContractId)
        {

            MyAPIGateway.Utilities.InvokeOnGameThread(() =>
            {
                MyAPIGateway.ContractSystem.RemoveContract(ContractId);
            });

        }

        public static void PurgeContractsWithMissionSubtypeId(string missionProfileSubtypeId, long ExcludeContractId = -1)
        {
            foreach (var contract in GeneratedContracts)
            {
                if (contract.ContractId == ExcludeContractId)
                    continue;

                if (contract.MissionReference.ProfileSubtypeId == missionProfileSubtypeId)
                {

                    MyAPIGateway.Utilities.InvokeOnGameThread(() =>
                    {
                        MyAPIGateway.ContractSystem.RemoveContract(contract.ContractId);
                    });
                }
            }
        }

        public static bool IsAContractWithMissionSubtypeIdActive(string missionProfileSubtypeId)
        {

            for (int i = ActiveContracts.Count - 1; i >= 0; i--)
            {
                var ActiveContract = ActiveContracts[i];

                if (ActiveContract.MissionProfileSubtypeId == missionProfileSubtypeId)
                {
                    return true;

                }
            }

            return false;
        }

        public static ActiveContract GetActiveContract(long contractId)
        {
            for (int i = ActiveContracts.Count - 1; i >= 0; i--)
            {
                var ActiveContract = ActiveContracts[i];

                if (ActiveContract.ContractId == contractId)
                {
                    return ActiveContract;

                }
            }

            return null;
        }

        public static void RemoveActiveContractInternal(long contractId)
        {
            for (int i = ActiveContracts.Count - 1; i >= 0; i--)
            {
                var ActiveContract = ActiveContracts[i];

                if (ActiveContract.ContractId == contractId)
                {
                    ActiveContracts.RemoveAt(i);
                    return;
                }
            }
        }

        public static void ClearBlockContracts(long blockId)
        {
            for (int i = GeneratedContracts.Count - 1; i >= 0; i--)
            {
                var generatedContracts = GeneratedContracts[i];

                if (generatedContracts.SourceBlock.Entity.EntityId == blockId)
                {
                    PurgeContract(generatedContracts.ContractId);
                    GeneratedContracts.RemoveAt(i);

                }
            }
        }

        public static bool HasContractBlockActiveContract(long blockId)
        {
            for (int i = ActiveContracts.Count - 1; i >= 0; i--)
            {
                var ActiveContract = ActiveContracts[i];

                if (ActiveContract.BlockId == blockId)
                {
                    return true;
                }
            }

            return false;
        }

        public static string GetActiveContracts()
        {
            var sb = new StringBuilder();

            var allActiveContracts = MyAPIGateway.ContractSystem.ActiveContracts.ToList();
            var allInactiveContracts = MyAPIGateway.ContractSystem.InactiveContracts.ToList();

            var mesActiveContracts = ActiveContracts;

            sb.Append("::: All Active Contracts :::").AppendLine();
            sb.Append("- Total Contract Count:       ").Append(allActiveContracts.Count).AppendLine();
            sb.Append("- MES Contract Count:         ").Append(mesActiveContracts.Count).AppendLine();
            sb.Append("- Inactive Contract Count:    ").Append(allInactiveContracts.Count).AppendLine();
            sb.AppendLine();

            sb.Append($"- Contract Counts per Type:").AppendLine();
            var contractTypes = new List<Type>();
            foreach (var contract in allActiveContracts)
            {
                var ct = contract.GetType();
                if (!contractTypes.Contains(ct))
                    contractTypes.Add(ct);
            }
            foreach (var ct in contractTypes)
            {
                var count = allActiveContracts.Count(x => x.GetType() == ct);
                sb.Append($"  - {ct.Name}: {count}").AppendLine();
            }
            sb.AppendLine();

            sb.Append($"- MES Contracts by Player:").AppendLine();
            foreach (var player in PlayerManager.Players)
            {
                var contracts = mesActiveContracts.Where(x => x.PlayerId == player.Player.IdentityId).ToList();
                sb.Append($"  - {player.Player.DisplayName} ({player.Player.IdentityId}): {contracts.Count}").AppendLine();
                GetPlayerContracts(sb, player, contracts);
            }

            sb.AppendLine();

            return sb.ToString();
        }

        public static void GetPlayerContracts(StringBuilder sb, PlayerEntity player, List<ActiveContract> contracts)
        {
            var playerId = player.Player.IdentityId;
            foreach (var activeContract in contracts)
            {
                if (playerId != activeContract.PlayerId)
                    continue;

                MissionProfile missionProfile;
                if (!ProfileManager.MissionProfiles.TryGetValue(activeContract.MissionProfileSubtypeId, out missionProfile))
                    continue;

                sb.Append($"    - {missionProfile.Title}").AppendLine();
                sb.Append($"      - {missionProfile.ProfileSubtypeId} ({missionProfile.ContractSubtypeId})").AppendLine();
                sb.Append($"      - InstanceId:           ").Append(activeContract.ContractId).AppendLine();
                sb.Append($"      - MissionType:          ").Append(missionProfile.MissionType).AppendLine();

                GridEntity grid = null;
                IMyEntity entity;
                if (MyAPIGateway.Entities.TryGetEntityById(activeContract.BlockId, out entity))
                {
                    grid = GridManager.GetGridEntity((entity as IMyCubeBlock)?.CubeGrid);
                }
                sb.Append($"      - ContractBlock:        ").Append($"'{(entity as IMyCubeBlock).DisplayNameText}' - {grid?.GridName ?? "null"} ({grid?.Npc?.SpawnGroupName ?? "null"})").AppendLine();
                sb.Append($"      - Faction:              ").Append(activeContract.FactionTag).AppendLine();
                sb.Append($"      - Tags:                 ").Append(string.Join(", ", missionProfile.Tags)).AppendLine();

                var baseContract = MyAPIGateway.ContractSystem.GetContractById(activeContract.ContractId);
                var timeRemaining = "N/A";
                if (baseContract.Duration != -1)
                    timeRemaining = $"{baseContract.Duration}min";
                sb.Append($"      - Time Remaining:       ").Append(timeRemaining).AppendLine();
                sb.Append($"      - SoloMission:          ").Append(missionProfile.SoloMission).AppendLine();
                sb.Append($"      - Exclusive:            ").Append(missionProfile.Exclusive).AppendLine();
                sb.Append($"      - PreventAbandon:       ").Append(missionProfile.PreventAbandon).AppendLine();
            }
        }
    }
}

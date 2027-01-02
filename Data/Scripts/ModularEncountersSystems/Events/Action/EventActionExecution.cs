using ModularEncountersSystems.API;
using ModularEncountersSystems.Behavior.Subsystems.AutoPilot;
using ModularEncountersSystems.Behavior.Subsystems.Trigger;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Events.Condition;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Logging;
using ModularEncountersSystems.Missions;
using ModularEncountersSystems.Spawning;
using ModularEncountersSystems.World;
using ModularEncountersSystems.Zones;
using Sandbox.Definitions;
using Sandbox.Game;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Text;
using VRage.Game;
using VRage.Game.ModAPI;
using VRageMath;

namespace ModularEncountersSystems.Events.Action
{
    public partial class EventActionProfile
    {

        public void ExecuteAction(long instanceId)
        {

            var actions = ActionReference;
            var EventBroadcastSystem = new EventBroadcastSystem();

            var lastAction = "";
            try
            {

                lastAction = "Chance";
                if (actions.Chance < 100)
                {
                    var roll = MathTools.RandomBetween(0, 101);
                    if (roll > actions.Chance)
                    {
                        BehaviorLogger.Write(actions.ProfileSubtypeId + ": Did Not Pass Chance Check", BehaviorDebugEnum.Action);
                        return;
                    }
                }


                //Booleans
                lastAction = "ChangeBooleans";
                if (actions.ChangeBooleans == true)
                {
                    for (int i = 0; i < actions.SetBooleansTrue.Count; i++)
                    {
                        MyAPIGateway.Utilities.SetVariable<bool>(actions.SetBooleansTrue[i], true);
                    }
                    for (int i = 0; i < actions.SetBooleansFalse.Count; i++)
                    {
                        MyAPIGateway.Utilities.SetVariable<bool>(actions.SetBooleansFalse[i], false);
                    }
                }


                //Change Counter
                lastAction = "ChangeCounters";
                if (actions.ChangeCounters)
                {
                    bool fail = false;
                    if (actions.IncreaseCounters.Count != actions.IncreaseCountersAmount.Count)
                        fail = true;

                    if (actions.DecreaseCounters.Count != actions.DecreaseCountersAmount.Count)
                        fail = true;

                    if (actions.SetCounters.Count != actions.SetCountersAmount.Count)
                        fail = true;

                    if (!fail)
                    {
                        for (int i = 0; i < actions.SetCounters.Count; i++)
                        {
                            SetCounter(actions.SetCounters[i], actions.SetCountersAmount[i], true);
                        }


                        for (int i = 0; i < actions.IncreaseCounters.Count; i++)
                        {
                            SetCounter(actions.IncreaseCounters[i], Math.Abs(actions.IncreaseCountersAmount[i]), false);
                        }

                        for (int i = 0; i < actions.DecreaseCounters.Count; i++)
                        {

                            SetCounter(actions.DecreaseCounters[i], -Math.Abs(actions.DecreaseCountersAmount[i]), false);
                        }
                    }
                }


                // SetSandboxVector3Ds
                lastAction = "SetSandboxVector3Ds";
                if (actions.SetSandboxVector3Ds)
                {
                    foreach (var sandboxVariable in actions.SandboxVector3Ds) {

                        MyAPIGateway.Utilities.SetVariable(sandboxVariable.Key, sandboxVariable.Value);

                    }
                }


                // SetSandboxStrings
                lastAction = "SetSandboxStrings";
                if (actions.SetSandboxStrings)
                {
                    foreach (var sandboxVariable in actions.SandboxStrings) {

                        if (string.IsNullOrWhiteSpace(sandboxVariable.Key) || string.IsNullOrWhiteSpace(sandboxVariable.Value))
                            return;

                        var variableName = IdsReplacer.ReplaceId(null, sandboxVariable.Key);
                        var variableValue = IdsReplacer.ReplaceId(null, sandboxVariable.Value);

                        MyAPIGateway.Utilities.SetVariable(variableName, variableValue);

                    }
                }


                lastAction = "ResetCooldownTimeOfEvents";
                if (actions.ResetCooldownTimeOfEvents)
                {
                    ResetCooldownTimeOfEvents(actions.ResetEventCooldownIds, actions.ResetEventCooldownTags);
                }


                lastAction = "IncreaseRunCountOfEvents";
                if (actions.IncreaseRunCountOfEvents)
                {
                    IncreaseRunCountEvents(actions.IncreaseRunCountEventIds, actions.IncreaseRunCountEventIdAmount, actions.IncreaseRunCountEventTags, actions.IncreaseRunCountEventTagAmount);
                }


                lastAction = "ToggleEvents";
                if (actions.ToggleEvents)
                {
                    ToggleEvents(actions.ToggleEventIds, actions.ToggleEventIdModes, actions.ToggleEventTags, actions.ToggleEventTagModes);
                }


                lastAction = "AddTagstoPlayers";
                if (actions.AddTagstoPlayers)
                {
                    foreach (var player in PlayerManager.Players)
                    {
                        if (PlayerCondition.ArePlayerConditionsMet(actions.AddTagsPlayerConditionIds, player.Player.IdentityId, actions.OverridePlayerConditionPosition, actions.OverridePosition, actions.AddPlayerConditionPlayerTags, actions.AddIncludedPlayerTags, actions.AddExcludedPlayerTag))
                        {
                            foreach (var tag in actions.AddTags)
                            {
                                if (player.ProgressionData.Tags.Contains(tag))
                                    continue;
                                player.ProgressionData.Tags.Add(tag);
                            }
                        }
                    }
                }


                lastAction = "RemoveTagsFromPlayers";
                if (actions.RemoveTagsFromPlayers)
                {
                    foreach (var player in PlayerManager.Players)
                    {
                        if (PlayerCondition.ArePlayerConditionsMet(actions.RemoveTagsPlayerConditionIds, player.Player.IdentityId, actions.OverridePlayerConditionPosition, actions.OverridePosition, actions.AddPlayerConditionPlayerTags, actions.AddIncludedPlayerTags, actions.AddExcludedPlayerTag))
                        {
                            foreach (var tag in actions.RemoveTags)
                            {
                                if (!player.ProgressionData.Tags.Contains(tag))
                                    continue;
                                player.ProgressionData.Tags.Remove(tag);
                            }
                        }
                    }
                }


                //BroadcastCommandProfiles
                lastAction = "BroadcastCommandProfiles";
                if (actions.BroadcastCommandProfiles)
                {
                    foreach (var commandId in actions.CommandProfileIds)
                    {
                        CommandProfile commandProfile = null;

                        if (!ProfileManager.CommandProfiles.TryGetValue(commandId, out commandProfile))
                        {
                            BehaviorLogger.Write(commandId + ": Command Profile Not Found", BehaviorDebugEnum.Action);
                            continue;
                        }

                        var newCommand = new Command();
                        newCommand.PrepareEventCommand(commandProfile, actions.CommandProfileOriginCoords, actions.OverrideCommandCode);
                        BehaviorLogger.Write(actions.ProfileSubtypeId + ": Sending Command: " + newCommand.CommandCode, BehaviorDebugEnum.Action);

                        CommandHelper.SendCommand(newCommand);
                    }
                }


                lastAction = "TeleportPlayers";
                if (actions.TeleportPlayers)
                {
                    foreach (var player in PlayerManager.Players)
                    {
                        if (PlayerCondition.ArePlayerConditionsMet(actions.TeleportPlayerConditionIds, player.Player.IdentityId, actions.OverridePlayerConditionPosition, actions.OverridePosition, actions.AddPlayerConditionPlayerTags, actions.AddIncludedPlayerTags, actions.AddExcludedPlayerTag))
                        {
                            player.Player.Character.Teleport(MatrixD.CreateWorld(actions.TeleportPlayerCoords));
                        }
                    }
                }


                lastAction = "FadeInPlayers";
                if (actions.FadeInPlayers)
                {
                    foreach (var player in PlayerManager.Players)
                    {
                        if (PlayerCondition.ArePlayerConditionsMet(actions.FadeInPlayerConditionIds, player.Player.IdentityId, actions.OverridePlayerConditionPosition, actions.OverridePosition, actions.AddPlayerConditionPlayerTags, actions.AddIncludedPlayerTags, actions.AddExcludedPlayerTag))
                        {
                            MyVisualScriptLogicProvider.ScreenColorFadingStart(2, true, player.Player.IdentityId);
                            MyVisualScriptLogicProvider.ScreenColorFadingMinimalizeHUD(true, player.Player.IdentityId);
                        }
                    }
                }


                lastAction = "FadeOutPlayers";
                if (actions.FadeOutPlayers)
                {
                    foreach (var player in PlayerManager.Players)
                    {
                        if (PlayerCondition.ArePlayerConditionsMet(actions.FadeOutPlayerConditionIds, player.Player.IdentityId, actions.OverridePlayerConditionPosition, actions.OverridePosition, actions.AddPlayerConditionPlayerTags, actions.AddIncludedPlayerTags, actions.AddExcludedPlayerTag))
                        {
                            MyVisualScriptLogicProvider.ScreenColorFadingStartSwitch(8, player.Player.IdentityId);
                        }
                    }
                }


                lastAction = "AddItemToPlayersInventory";
                if (actions.AddItemToPlayersInventory)
                {
                    foreach (var player in PlayerManager.Players)
                    {
                        if (PlayerCondition.ArePlayerConditionsMet(actions.AddItemPlayerConditionIds, player.Player.IdentityId, actions.OverridePlayerConditionPosition, actions.OverridePosition, actions.AddPlayerConditionPlayerTags, actions.AddIncludedPlayerTags, actions.AddExcludedPlayerTag))
                        {
                            foreach (var raw_id in actions.ItemIds)
                            {
                                string itemType = raw_id.Split('/')[0];
                                StoreProfileItemTypes storeItemType = (StoreProfileItemTypes)Enum.Parse(typeof(StoreProfileItemTypes), itemType);

                                Type type = null;

                                if (storeItemType == StoreProfileItemTypes.None)
                                    type = typeof(MyObjectBuilder_DefinitionBase);

                                if (storeItemType == StoreProfileItemTypes.Ammo)
                                    type = typeof(MyObjectBuilder_AmmoMagazine);

                                if (storeItemType == StoreProfileItemTypes.Ore)
                                    type = typeof(MyObjectBuilder_Ore);

                                if (storeItemType == StoreProfileItemTypes.Ingot)
                                    type = typeof(MyObjectBuilder_Ingot);

                                if (storeItemType == StoreProfileItemTypes.Component)
                                    type = typeof(MyObjectBuilder_Component);

                                if (storeItemType == StoreProfileItemTypes.Tool)
                                    type = typeof(MyObjectBuilder_PhysicalGunObject);


                                if (storeItemType == StoreProfileItemTypes.Consumable)
                                    type = typeof(MyObjectBuilder_ConsumableItem);

                                var item = MyDefinitionManager.Static.GetPhysicalItemDefinition(new MyDefinitionId(type, raw_id.Split('/')[1])).Id;

                                MyVisualScriptLogicProvider.AddToPlayersInventory(player.Player.IdentityId, item);
                            }
                        }
                    }
                }


                lastAction = "ChangeReputationWithPlayers";
                if (actions.ChangeReputationWithPlayers)
                {
                    List<long> players = new List<long>();

                    foreach (var player in PlayerManager.Players)
                    {
                        if (PlayerCondition.ArePlayerConditionsMet(actions.ReputationPlayerConditionIds, player.Player.IdentityId, actions.OverridePlayerConditionPosition, actions.OverridePosition, actions.AddPlayerConditionPlayerTags, actions.AddIncludedPlayerTags, actions.AddExcludedPlayerTag))
                        {
                            players.Add(player.Player.IdentityId);
                        }
                    }

                    FactionHelper.ChangePlayerReputationWithFactions(null, actions.ReputationChangeAmount, players, actions.ReputationChangeFactions, actions.ReputationChangesForAllRadiusPlayerFactionMembers, actions.ReputationMinCap, actions.ReputationMaxCap);
                }


                lastAction = "ChangeReputationBetweenFactions";
                if (actions.ChangeReputationBetweenFactions)
                {
                    BehaviorLogger.Write(actions.ProfileSubtypeId + ": Attempting Reputation Change Between Factions", BehaviorDebugEnum.Action);

                    var targets = new List<int>();
                    if (actions.ChangeReputationFactionsTargets.Count < 1) targets.Add(0);
                    else targets = actions.ChangeReputationFactionsTargets;

                    var amounts = new List<int>();
                    if (actions.ChangeReputationFactionsAmounts.Count < 1) amounts.Add(0);
                    else amounts = actions.ChangeReputationFactionsAmounts;

                    for (int i = actions.ChangeReputationFactionsFrom.Count - 1; i >= 0; i--)
                    {
                        for (int j = actions.ChangeReputationFactionsTo.Count - 1; j >= 0; j--)
                        {
                            // TODO: Test this
                            FactionHelper.ChangeReputationBetweenFactions(null, targets[i], amounts[i], actions.ChangeReputationFactionsFrom[i], actions.ChangeReputationFactionsTo[j], actions.ReputationMinCap, actions.ReputationMaxCap, 0, 0, actions.ReputationPlayerConditionIds, actions.ReputationChangesForAllRadiusPlayerFactionMembers);
                        }
                    }
                }


                lastAction = "AddGPSToPlayers";
                if (actions.AddGPSToPlayers)
                {
                    var defaultDescription = "No description available";
                    var defaultColor = new Color(255, 178, 96); //  color as default

                    foreach (var player in PlayerManager.Players)
                    {
                        if (PlayerCondition.ArePlayerConditionsMet(actions.AddGPSPlayerConditionIds, player.Player.IdentityId, actions.OverridePlayerConditionPosition, actions.OverridePosition, actions.AddPlayerConditionPlayerTags, actions.AddIncludedPlayerTags, actions.AddExcludedPlayerTag))
                        {
                            for (int i = 0; i < actions.GPSNames.Count; i++)
                            {
                                // If GPSDescriptions is empty or index is out of range, use the default description
                                var description = defaultDescription;
                                if (actions.GPSDescriptions.Count > i && actions.GPSDescriptions[i] != "")
                                    description = IdsReplacer.ReplaceId(null, actions.GPSDescriptions[i]);


                                // If GPSColors is empty or index is out of range, use the default color
                                var color = defaultColor;
                                if (actions.GPSColors.Count > i && actions.GPSColors[i] != Vector3D.Zero)
                                {
                                    color.R = (byte)actions.GPSColors[i].X;
                                    color.G = (byte)actions.GPSColors[i].Y;
                                    color.B = (byte)actions.GPSColors[i].Z;
                                }

                                else
                                {
                                    if (actions.GPSColorVariables.Count > i)
                                    {
                                        var tempVector = Vector3D.Zero;
                                        var tempVar = actions.GPSColorVariables[i].Replace("{", "").Replace("}", "");
                                        if (MyAPIGateway.Utilities.GetVariable(tempVar, out tempVector))
                                        {
                                            color.R = (byte)tempVector.X;
                                            color.G = (byte)tempVector.Y;
                                            color.B = (byte)tempVector.Z;
                                        }
                                    }
                                }

                                if (actions.UseGPSObjective)
                                {
                                    MyVisualScriptLogicProvider.AddGPSObjective(actions.GPSNames[i], description, actions.GPSVector3Ds[i], color, 0, player.Player.IdentityId);
                                }
                                else
                                {
                                    MyVisualScriptLogicProvider.AddGPS(actions.GPSNames[i], description, actions.GPSVector3Ds[i], color, 0, player.Player.IdentityId);

                                    // To do: fix issue where GPS is sometimes not being added.  We can try doing something manual, but why would you want to do that work when the whole gps system sucks. -CPT

                                    //var gps = MyAPIGateway.Session.GPS.Create(actions.GPSNames[i], description, actions.GPSVector3Ds[i], true);
                                    //gps.GPSColor = color;
                                    //MyAPIGateway.Session.GPS.AddGps(player.Player.IdentityId, gps);
                                }
                            }
                        }
                    }
                }


                lastAction = "RemoveGPSFromPlayers";
                if (actions.RemoveGPSFromPlayers)
                {
                    foreach (var player in PlayerManager.Players)
                    {
                        if (PlayerCondition.ArePlayerConditionsMet(actions.RemoveGPSPlayerConditionIds, player.Player.IdentityId, actions.OverridePlayerConditionPosition, actions.OverridePosition, actions.AddPlayerConditionPlayerTags, actions.AddIncludedPlayerTags, actions.AddExcludedPlayerTag))
                        {
                            for (int i = 0; i < actions.RemoveGPSNames.Count; i++)
                            {
                                MyVisualScriptLogicProvider.RemoveGPS(actions.RemoveGPSNames[i], player.Player.IdentityId);
                            }
                        }
                    }
                }


                //ChangePlayerCredits
                lastAction = "ChangePlayerCredits";
                if (actions.ChangePlayerCredits)
                {
                    foreach (var player in PlayerManager.Players)
                    {
                        if (PlayerCondition.ArePlayerConditionsMet(actions.ChangePlayerCreditsPlayerConditionIds, player.Player.IdentityId, actions.OverridePlayerConditionPosition, actions.OverridePosition, actions.AddPlayerConditionPlayerTags, actions.AddIncludedPlayerTags, actions.AddExcludedPlayerTag))
                        {
                            long credits = 0;
                            player.Player.TryGetBalanceInfo(out credits);

                            if (actions.ChangePlayerCreditsAmount > 0)
                            {
                                player.Player.RequestChangeBalance(actions.ChangePlayerCreditsAmount);
                            }
                            else
                            {
                                if (actions.ChangePlayerCreditsAmount > credits)
                                {

                                }
                                else
                                {
                                    player.Player.RequestChangeBalance(actions.ChangePlayerCreditsAmount);
                                }
                            }
                        }
                    }
                }


                //ChatBroadcast
                lastAction = "UseChatBroadcast";
                if (actions.UseChatBroadcast == true)
                {

                    // Null = send to all players
                    List<long> specificPlayersList = null;

                    if (actions.ChatBroadcastToSpecificPlayers)
                    {
                        specificPlayersList = new List<long>();

                        foreach (var player in PlayerManager.Players)
                        {
                            if (PlayerCondition.ArePlayerConditionsMet(actions.ChatBroadcastPlayerConditionIds, player.Player.IdentityId, actions.OverridePlayerConditionPosition, actions.OverridePosition, actions.AddPlayerConditionPlayerTags, actions.AddIncludedPlayerTags, actions.AddExcludedPlayerTag))
                            {
                                specificPlayersList.Add(player.Player.IdentityId);
                            }
                        }
                    }

                    foreach (var chatData in ChatData)
                    {
                        if (actions.UseChatOverrideColor)
                            chatData.Color = actions.ChatOverrideColor;

                        if (actions.UseChatOverrideAuthor)
                            chatData.Author = actions.ChatOverrideAuthor;

                        if (actions.UseChatOverrideMessage)
                            chatData.ChatMessages = actions.ChatOverrideMessage;

                        if (actions.UseChatOverrideAudio)
                            chatData.ChatAudio = actions.ChatOverrideAudio;

                        EventBroadcastSystem.BroadcastRequest(chatData, specificPlayerIds: specificPlayersList);
                    }
                }


                lastAction = "SpawnEncounter";
                if (actions.SpawnEncounter)
                {
                    if (Spawner.Count == actions.SpawnFactionTags.Count && Spawner.Count == actions.SpawnVector3Ds.Count)
                    {
                        for (int i = 0; i < Spawner.Count; i++)
                        {
                            var spawner = Spawner[i];

                            if (spawner.UseSpawn)
                            {
                                BehaviorLogger.Write(actions.ProfileSubtypeId + ": Attempting Spawn", BehaviorDebugEnum.Spawn);
                                if (spawner.IsReadyToSpawn())
                                {
                                    var coords = actions.SpawnVector3Ds[i];
                                    var planet = PlanetManager.GetNearestPlanet(coords);

                                    MatrixD WorldMatrix = MatrixD.Zero;

                                    if (planet != null && PlanetManager.InGravity(coords))
                                    {
                                        var up = planet.UpAtPosition(coords);
                                        var forward = Vector3D.CalculatePerpendicularVector(up);
                                        WorldMatrix = MatrixD.CreateWorld(coords, forward, up);
                                    }
                                    else
                                        WorldMatrix = MatrixD.CreateWorld(coords);

                                    spawner.AssignInitialMatrix(WorldMatrix);
                                    spawner.CurrentFactionTag = actions.SpawnFactionTags[i];


                                    List<string> new_tags = new List<string>();

                                    foreach (var tag in spawner.SpawnGroups)
                                    {
                                        var tagnew = tag;
                                        if (tagnew.Contains("{Faction}"))
                                        {
                                            tagnew = tag.Replace("{Faction}", actions.SpawnFactionTags[i]);
                                        }

                                        tagnew = IdsReplacer.ReplaceText(tagnew, actions.SpawnReplaceKeys, actions.SpawnReplaceValues);

                                        new_tags.Add(tagnew);
                                    }

                                    spawner.SpawnGroups = new_tags;
                                    BehaviorSpawnHelper.BehaviorSpawnRequest(spawner, -1, instanceId);
                                }
                            }
                        }
                    }
                }


                lastAction = "ChangeZoneAtPosition";
                if (actions.ChangeZoneAtPosition)
                {
                    if (actions.ZoneCoords.Count > 0)
                    {
                        for (int i = 0; i < actions.ZoneCoords.Count; i++)
                        {
                            if (actions.ZoneRadiusChangeTypes.Count > i && actions.ZoneRadiusChangeAmounts.Count > i && actions.ZoneNames.Count > i)
                            {
                                ZoneManager.ChangeZoneRadius(actions.ZoneCoords[i], IdsReplacer.ReplaceId(null, actions.ZoneNames[i]), actions.ZoneRadiusChangeAmounts[i], actions.ZoneRadiusChangeTypes[i], false);
                            }

                            if (actions.ZoneToggleActiveModes.Count > i && actions.ZoneToggleActiveModes.Count > i && actions.ZoneNames.Count > i)
                            {
                                ZoneManager.ToggleZonesAtPosition(actions.ZoneCoords[i], actions.ZoneNames[i], actions.ZoneToggleActiveModes[i]);
                            }
                        }
                    }
                }


                lastAction = "ChangeZoneByName";
                if (actions.ChangeZoneByName)
                {
                    if (actions.ZoneNames.Count > 0)
                    {
                        for (int i = 0; i < actions.ZoneNames.Count; i++)
                        {
                            if (actions.ZoneRadiusChangeTypes.Count > i && actions.ZoneRadiusChangeAmounts.Count > i)
                            {
                                ZoneManager.ChangeZoneRadius(Vector3D.Zero, IdsReplacer.ReplaceId(null, actions.ZoneNames[i]), actions.ZoneRadiusChangeAmounts[i], actions.ZoneRadiusChangeTypes[i], true);
                            }

                            if (actions.ZoneToggleActiveModes.Count > i)
                            {
                                ZoneManager.ToggleZones(IdsReplacer.ReplaceId(null, actions.ZoneNames[i]), actions.ZoneToggleActiveModes[i]);
                            }
                        }
                    }
                }


                lastAction = "ChangeWeather";
                if (actions.ChangeWeather)
                    WeatherManager.ChangeWeather(actions.ProfileSubtypeId, IdsReplacer.ReplaceId(null, actions.WeatherSubtypeId), actions.WeatherCoords, actions.WeatherRadius, actions.WeatherDuration, IdsReplacer.ReplaceId(null, actions.WeatherZoneName), actions.WeatherOverrideGlobal);


                lastAction = "ActivateCustomAction";
                if (actions.ActivateCustomAction)
                {
                    System.Action<object[]> action;
                    List<object> args = new List<object>();

                    //Yes I tried args.Add(), and args.AddRange() both didn't work

                    if (actions.CustomActionArgumentsString != null)
                    {
                        foreach (var item in actions.CustomActionArgumentsString)
                            args.Add((object)item);
                    }
                    else
                        MyAPIGateway.Utilities.ShowMessage("AaW", "CustomActionArgumentsString is NULL");

                    if (actions.CustomActionArgumentsBool != null)
                    {
                        foreach (var item in actions.CustomActionArgumentsBool)
                            args.Add((object)item);
                    }
                    else
                        MyAPIGateway.Utilities.ShowMessage("AaW", "CustomActionArgumentsBool is NULL");

                    if (actions.CustomActionArgumentsInt != null)
                    {
                        foreach (var item in actions.CustomActionArgumentsInt)
                            args.Add((object)item);
                    }
                    else
                        MyAPIGateway.Utilities.ShowMessage("AaW", "CustomActionArgumentsInt is NULL");

                    if (actions.CustomActionArgumentsFloat != null)
                    {
                        foreach (var item in actions.CustomActionArgumentsFloat)
                            args.Add((object)item);
                    }
                    else
                        MyAPIGateway.Utilities.ShowMessage("AaW", "CustomActionArgumentsFloat is NULL");

                    if (actions.CustomActionArgumentsLong != null)
                    {
                        foreach (var item in actions.CustomActionArgumentsLong)
                            args.Add((object)item);
                    }
                    else
                        MyAPIGateway.Utilities.ShowMessage("AaW", "CustomActionArgumentsLong is NULL");

                    if (actions.CustomActionArgumentsDouble != null)
                    {
                        foreach (var item in actions.CustomActionArgumentsDouble)
                            args.Add((object)item);
                    }
                    else
                        MyAPIGateway.Utilities.ShowMessage("AaW", "CustomActionArgumentsDouble is NULL");

                    if (actions.CustomActionArgumentsVector3D != null)
                    {
                        foreach (var item in actions.CustomActionArgumentsVector3D)
                            args.Add((object)item);
                    }
                    else
                        MyAPIGateway.Utilities.ShowMessage("AaW", "CustomActionArgumentsVector3D is NULL");



                    if (LocalApi.CustomActions.TryGetValue(actions.CustomActionName, out action))
                    {

                        action?.Invoke(args.ToArray());
                    }
                }


                lastAction = "EditFaction";
                if (actions.EditFaction)
                {
                    // IMyFactionCollection get Faction
                    // faction.Edit()
                }


                lastAction = "AddInstanceEventGroup";
                if (actions.AddInstanceEventGroup)
                {
                    LocalApi.InsertInstanceEventGroup(actions.InstanceEventGroupId, actions.InstanceEventGroupReplaceKeys, actions.InstanceEventGroupReplaceValues);
                }


                lastAction = "ResetUniqueSpawnGroup";
                if (actions.ResetUniqueSpawnGroup)
                {
                    NpcManager.ResetThisUniqueSpawnGroup(actions.ResetUniqueSpawnGroupName);
                }


                lastAction = "IssueMissions";
                if (actions.IssueMissions)
                {
                    if (actions.IssueMissionIds.Count > 0 && actions.IssueMissionPlayerConditionIds.Count > 0)
                    {
                        for (int i = 0; i < actions.IssueMissionIds.Count && i < actions.IssueMissionIds.Count; i++)
                        {
                            if (actions.IssueMissionPlayerConditionIds.Count <= i || actions.IssueMissionFactionTags.Count <= i)
                                continue;

                            MissionProfile profile = null;
                            if (!ProfileManager.MissionProfiles.TryGetValue(actions.IssueMissionIds[i], out profile))
                            {
                                BehaviorLogger.Write(actions.ProfileSubtypeId + ": Couldn't find Mission Profile With Name: " + actions.IssueMissionIds[i], BehaviorDebugEnum.Action);
                                continue;
                            }

                            // Find the contract block
                            BlockEntity contractblock = null;
                            if (actions.IssueMissionHostContractBlocks.Count > i && actions.IssueMissionHostNpcGridNames.Count > i)
                            {
                                var found = false;
                                foreach (var grid in GridManager.Grids)
                                {
                                    if (found)
                                        break;

                                    if (grid.Npc != null && grid.GridName == actions.IssueMissionHostNpcGridNames[i])
                                    {
                                        foreach (var cb in grid.Contracts)
                                        {
                                            if (cb.ActiveEntity() && cb.Block.CustomName == actions.IssueMissionHostContractBlocks[i])
                                            {
                                                contractblock = cb;
                                                found = true;
                                                break;
                                            }
                                        }
                                    }
                                }

                                if (!found)
                                {
                                    BehaviorLogger.Write(actions.ProfileSubtypeId + $": Couldn't find Contract Block '{actions.IssueMissionHostContractBlocks[i]}' on host grid: {actions.IssueMissionHostNpcGridNames[i]}", BehaviorDebugEnum.Action);
                                    continue;
                                }
                            }
                            else
                            {
                                BehaviorLogger.Write(actions.ProfileSubtypeId + ": No Contract Block defined.", BehaviorDebugEnum.Action);
                                continue;
                            }

                            // Determine the faction offering the mission/contract
                            IMyFaction faction = MyAPIGateway.Session.Factions.TryGetFactionByTag(IdsReplacer.ReplaceId(null, actions.IssueMissionFactionTags[i]));
                            if (faction == null)
                            {
                                BehaviorLogger.Write(actions.ProfileSubtypeId + ": Error issuing mission: " + actions.IssueMissionIds[i] + " (faction not found)", BehaviorDebugEnum.Action);
                                continue;
                            }

                            // Find players that match the conditions
                            foreach (var player in PlayerManager.Players)
                            {
                                var IssueMissionPlayerConditionIds = IdsReplacer.ReplaceIds(null, actions.IssueMissionPlayerConditionIds);

                                Vector3D positionOverride;
                                if (actions.IssueMissionLocations.Count > i)
                                    positionOverride = actions.IssueMissionLocations[i];
                                else
                                    positionOverride = contractblock.GetPosition();

                                if (PlayerCondition.ArePlayerConditionsMet(IssueMissionPlayerConditionIds, player.Player.IdentityId, actions.IssueMissionOverridePositioninPlayerCondition, positionOverride))
                                {
                                    var defId = new MyDefinitionId();
                                    if (!MyDefinitionId.TryParse($"MyObjectBuilder_ContractTypeDefinition/{profile.ContractSubtypeId}", out defId))
                                    {
                                        BehaviorLogger.Write(actions.ProfileSubtypeId + ": Error issuing mission: " + actions.IssueMissionIds[i] + " (contract not found)", BehaviorDebugEnum.Action);
                                        continue;
                                    }

                                    // Create the mission/contract
                                    var mission = new Mission(actions.IssueMissionIds[i]);
                                    MyAddContractResultWrapper result;
                                    if (!mission.Init(out result, contractblock) || !result.Success)
                                    {
                                        BehaviorLogger.Write(actions.ProfileSubtypeId + ": Error issuing mission: " + actions.IssueMissionIds[i] + " (on init)", BehaviorDebugEnum.Action);
                                        continue;
                                    }

                                    // Issue mission/contract to each player
                                    MyAPIGateway.ContractSystem.AcceptContract(player.Player.IdentityId, result.ContractId);
                                }
                            }
                        }
                    }
                }


                lastAction = "ChangeNodeActive";
                if (actions.ChangeNodeActive)
                {
                    foreach (var id in actions.AffectNodes)
                    {
                        Node node = NodeManager.GetNode(TextVariableHelper.ProcessTextVariables(id));
                        if (node == null)
                            continue;

                        node.Active = actions.NodeActive;
                    }

                    foreach (var node in NodeManager.GetNodesByTags(actions.AffectNodesByTags))
                        node.Active = actions.NodeActive;
                }


                lastAction = "ChangeNodeTags";
                if (actions.ChangeNodeTags)
                {
                    foreach (var id in actions.AffectNodes)
                    {
                        Node node = NodeManager.GetNode(TextVariableHelper.ProcessTextVariables(id));
                        if (node == null)
                            continue;

                        if (actions.ClearNodeTags)
                            node.ClearTags();

                        foreach (var tag in actions.AddNodeTags)
                            node.AddTag(tag);

                        foreach (var tag in actions.RemoveNodeTags)
                            node.RemoveTag(tag);
                    }

                    foreach (var node in NodeManager.GetNodesByTags(actions.AffectNodesByTags))
                    {
                        if (actions.ClearNodeTags)
                            node.ClearTags();

                        foreach (var tag in actions.AddNodeTags)
                            node.AddTag(tag);

                        foreach (var tag in actions.RemoveNodeTags)
                            node.RemoveTag(tag);
                    }
                }


                lastAction = "ChangeRouteActive";
                if (actions.ChangeRouteActive)
                {
                    foreach (var id in actions.AffectRoutes)
                    {
                        Behavior.Subsystems.AutoPilot.Route Route = RouteManager.GetRoute(TextVariableHelper.ProcessTextVariables(id));
                        if (Route == null)
                            continue;

                        Route.Active = actions.RouteActive;
                    }

                    foreach (var Route in RouteManager.GetRoutesByTags(actions.AffectRoutesByTags))
                        Route.Active = actions.RouteActive;
                }


                lastAction = "ChangeRouteTags";
                if (actions.ChangeRouteTags)
                {
                    foreach (var id in actions.AffectRoutes)
                    {
                        Behavior.Subsystems.AutoPilot.Route Route = RouteManager.GetRoute(TextVariableHelper.ProcessTextVariables(id));
                        if (Route == null)
                            continue;

                        if (actions.ClearRouteTags)
                            Route.ClearTags();

                        foreach (var tag in actions.AddRouteTags)
                            Route.AddTag(tag);

                        foreach (var tag in actions.RemoveRouteTags)
                            Route.RemoveTag(tag);
                    }

                    foreach (var Route in RouteManager.GetRoutesByTags(actions.AffectRoutesByTags))
                    {
                        if (actions.ClearRouteTags)
                            Route.ClearTags();

                        foreach (var tag in actions.AddRouteTags)
                            Route.AddTag(tag);

                        foreach (var tag in actions.RemoveRouteTags)
                            Route.RemoveTag(tag);
                    }
                }


                //This should be as last.
                lastAction = "RemoveThisInstanceGroup";
                if (actions.RemoveThisInstanceGroup)
                {
                    var Tag = instanceId.ToString();
                    foreach (var Event in EventManager.EventsList)
                    {
                        if (!Event.Valid)
                            continue;

                        if (Event.Profile.Tags.Contains(Tag))
                        {
                            Event.MarkedforRemoval = true;
                        }
                    }
                }


                //This should be as last.
                lastAction = "TryContractSuccess";
                if (actions.TryContractSuccess)
                {
                    MyAPIGateway.ContractSystem.TryFinishCustomContract(instanceId);
                    var Tag = instanceId.ToString();
                    foreach (var Event in EventManager.EventsList)
                    {
                        if (!Event.Valid)
                            continue;

                        if (Event.Profile.Tags.Contains(Tag))
                        {
                            Event.MarkedforRemoval = true;
                        }
                    }
                }


                //This should be as last.
                lastAction = "TryContractFail";
                if (actions.TryContractFail)
                {
                    MyAPIGateway.ContractSystem.TryFailCustomContract(instanceId);
                    var Tag = instanceId.ToString();
                    foreach (var Event in EventManager.EventsList)
                    {
                        if (!Event.Valid)
                            continue;

                        if (Event.Profile.Tags.Contains(Tag))
                        {
                            Event.MarkedforRemoval = true;
                        }
                    }
                }


                //DebugHudMessage
                lastAction = "DebugHudMessage";
                if (!string.IsNullOrWhiteSpace(actions.DebugHudMessage))
                {
                    MyAPIGateway.Utilities.ShowMessage("MES-EVENT", actions.DebugHudMessage);
                    MyVisualScriptLogicProvider.ShowNotificationToAll(actions.DebugHudMessage, 3000);
                }


                //DebugChatMessage
                lastAction = "DebugChatMessage";
                if (!string.IsNullOrWhiteSpace(actions.DebugChatMessage))
                {
                    var message = IdsReplacer.ReplaceId(null, actions.DebugChatMessage);
                    MyVisualScriptLogicProvider.SendChatMessage(message, actions.ProfileSubtypeId);
                }

            }
            catch (Exception e)
            {
                BehaviorLogger.Write($"{actions.ProfileSubtypeId}: Error while executing action: '{lastAction}'", BehaviorDebugEnum.Error, true);
                throw (e);
            }

            /*
			//SetEventControllers
			if (actions.SetEventControllers)
				EventControllerSettings(actions.EventControllerNames, actions.EventControllersActive, actions.EventControllersSetCurrentTime);
			*/

        }

        /*
		private void EventControllerSettings(List<string> names, List<bool> active, List<bool> setCurrentTime) {

			for (int i = 0; i < names.Count && i < active.Count && i < setCurrentTime.Count; i++) {

				bool found = false;

				foreach (var controller in EventManager.EventControllersList) {

					if (controller.ProfileSubtypeId != names[i])
						continue;

					found = true;

					controller.Active = active[i];

					if (setCurrentTime[i])
						controller.StartDate = Helpers.Time.GetRealIngameTime();

					break;

				}

				if (found)
					continue;

				var newcontroller = EventController.CreateController(names[i]);
				newcontroller.Active = active[i];
				newcontroller.StartDate = MyAPIGateway.Session.GameDateTime;
				EventManager.EventControllersList.Add(newcontroller);

			}

		}
		*/



        public void SetCounter(string counterName, int amount, bool hardSet = false)
        {

            if (hardSet)
            {

                MyAPIGateway.Utilities.SetVariable<int>(counterName, amount);
                return;

            }

            int existingCounter = 0;

            MyAPIGateway.Utilities.GetVariable(counterName, out existingCounter);

            //This is for ResetCounters
            if (amount == 0)
            {

                MyAPIGateway.Utilities.SetVariable<int>(counterName, 0);
                return;

            }

            else
            {
                existingCounter += amount;
                MyAPIGateway.Utilities.SetVariable<int>(counterName, existingCounter);
                return;

            }

        }


        public static void ResetCooldownTimeOfEvents(List<string> ResetEventCooldownNames, List<string> ResetEventCooldownTags)
        {
            foreach (var EventName in ResetEventCooldownNames)
            {
                var Name = EventName;
                foreach (var Event in EventManager.EventsList)
                {
                    if (!Event.Valid)
                        continue;

                    if (Name == Event.ProfileSubtypeId)
                    {
                        Event.LastTriggerTime = MyAPIGateway.Session.GameDateTime;
                        Event.CooldownTimeTrigger = MathTools.RandomBetween(Event.Profile.MinCooldownMs, Event.Profile.MaxCooldownMs);
                    }
                }
            }

            foreach (var Tag in ResetEventCooldownTags)
            {
                foreach (var Event in EventManager.EventsList)
                {
                    if (!Event.Valid)
                        continue;

                    if (Event.Profile.Tags.Contains(Tag))
                    {
                        Event.LastTriggerTime = MyAPIGateway.Session.GameDateTime;
                        Event.CooldownTimeTrigger = MathTools.RandomBetween(Event.Profile.MinCooldownMs, Event.Profile.MaxCooldownMs);
                    }
                }
            }

        }

        public static void IncreaseRunCountEvents(List<string> IncreaseRunCountEventIds, List<int> IncreaseRunCountEventIdAmount, List<string> IncreaseRunCountEventTags, List<int> IncreaseRunCountEventTagAmount)
        {
            for (int i = 0; i < IncreaseRunCountEventIds.Count; i++)
            {
                var Name = IncreaseRunCountEventIds[i];

                foreach (var Event in EventManager.EventsList)
                {
                    if (!Event.Valid)
                        continue;

                    if (Name == Event.ProfileSubtypeId)
                    {
                        Event.RunCount += IncreaseRunCountEventIdAmount[i];
                    }
                }
            }

            for (int i = 0; i < IncreaseRunCountEventTags.Count; i++)
            {
                var Tag = IncreaseRunCountEventTags[i];
                foreach (var Event in EventManager.EventsList)
                {
                    if (!Event.Valid)
                        continue;

                    if (Event.Profile.Tags.Contains(Tag))
                    {
                        Event.RunCount += IncreaseRunCountEventTagAmount[i];
                    }
                }
            }

        }

        public static void ToggleEvents(List<string> ToggleEventIds, List<bool> ToggleEventIdModes, List<string> ToggleEventTags, List<bool> ToggleEventTagModes)
        {
            for (int i = 0; i < ToggleEventIds.Count; i++)
            {
                var Name = ToggleEventIds[i];

                foreach (var Event in EventManager.EventsList)
                {
                    if (!Event.Valid)
                        continue;

                    if (Name == Event.ProfileSubtypeId)
                    {
                        Event.EventEnabled = ToggleEventIdModes[i];
                    }
                }
            }

            for (int i = 0; i < ToggleEventTags.Count; i++)
            {
                var Tag = ToggleEventTags[i];
                foreach (var Event in EventManager.EventsList)
                {
                    if (!Event.Valid)
                        continue;

                    if (Event.Profile.Tags.Contains(Tag))
                    {
                        Event.EventEnabled = ToggleEventTagModes[i];
                    }
                }
            }

        }











    }

}

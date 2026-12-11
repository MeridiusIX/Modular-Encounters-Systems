using ModularEncountersSystems.Behavior.Subsystems.Trigger;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Logging;
using ModularEncountersSystems.Sync;
using Sandbox.Definitions;
using Sandbox.Game;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using VRage.Game;
using VRage.Game.ModAPI;
using VRageMath;

namespace ModularEncountersSystems.Helpers {
	public static class FactionHelper {

		public static List<IMyFaction> NpcFactions = new List<IMyFaction>();
		public static List<IMyFaction> NpcBuilderFactions = new List<IMyFaction>();
		public static List<IMyFaction> NpcMinerFactions = new List<IMyFaction>();
		public static List<IMyFaction> NpcTraderFactions = new List<IMyFaction>();
		public static List<IMyFaction> NpcMilitaryFactions = new List<IMyFaction>();
		public static List<IMyFaction> NpcPirateFactions = new List<IMyFaction>();
		public static List<IMyFaction> NpcCustomFactions = new List<IMyFaction>();

		public static List<string> NpcFactionTags = new List<string>();
		public static List<string> EconomyFactionTags = new List<string>();
		public static List<string> EconomyStationTypes = new List<string>();

		internal static List<MyFactionMember> _memberList = new List<MyFactionMember>();
        internal static HashSet<long> _nPCIdentities = new HashSet<long>();

        public static void Setup()
        {
            _nPCIdentities.Clear();
            var checkpoint = MyAPIGateway.Session?.GetCheckpoint(string.Empty);

            if (checkpoint?.NonPlayerIdentities == null)
                return;

            foreach(var id in checkpoint.NonPlayerIdentities)
            {
                _nPCIdentities.Add(id);
            }

        }

		public static bool IsIdentityNPC(long id)
        {
            if (id == 0)
                return false;

            if (!MyAPIGateway.Multiplayer.IsServer)
                BehaviorLogger.Write("This code should not be running on client - please report to MES authors.", BehaviorDebugEnum.Error);

            var player = MyAPIGateway.Players.TryGetIdentityId(id);
            var steamId = MyAPIGateway.Players.TryGetSteamId(id);

            // Online Player Character
            if (player != null && !player.IsBot && steamId != 0)
                return false;

            // Offline Player Character
            if (player == null && steamId != 0)
                return false;

            // Vanilla Bot Character
            if (player != null && player.IsBot && steamId != 0)
                return true;

            // AiEnabled Bot Character
            if (player != null && !player.IsBot && steamId == 0)
                return true;

            // TODO: Replace this with a better check once we have access. This also matches some cases in which players have no player entity nor steamId - observed in Steam MP for example.
            // NPC Owner (blocks, grids)
            if (player == null && steamId == 0 && _nPCIdentities.Contains(id))
                return true;

            return false;
		}

		public static bool IsIdentityPlayer(long id)
        {
            if (id == 0)
                return false;

            if (!MyAPIGateway.Multiplayer.IsServer)
                BehaviorLogger.Write("This code should not be running on client - please report to MES authors.", BehaviorDebugEnum.Error);

            var player = MyAPIGateway.Players.TryGetIdentityId(id);
            var steamId = MyAPIGateway.Players.TryGetSteamId(id);

            // Online Player Character
            if (player != null && !player.IsBot && steamId != 0)
                return true;

            // Offline Player Character
            if (player == null && steamId != 0)
                return true;

            // Vanilla Bot Character
            if (player != null && player.IsBot && steamId != 0)
                return false;

            // AiEnabled Bot Character
            if (player != null && !player.IsBot && steamId == 0)
                return false;

            // TODO: Replace this with a better check once we have access. This also matches some cases in which players have no player entity nor steamId - observed in Steam MP for example.
            // NPC Owner (blocks, grids)
            if (player == null && steamId == 0 && _nPCIdentities.Contains(id))
                return false;

            return false;
		}

		public static long GetFactionOwner(IMyFaction faction) {

			if (faction?.Members == null)
				return 0;

			if (faction.Members.Count == 0) {

				lock (_memberList) {

					_memberList.Clear();

					foreach (var member in faction.Members)
						_memberList.Add(member.Value);

					var factionDef = MyDefinitionManager.Static.TryGetFactionDefinition(faction.Tag);

					if (factionDef != null) {

						MyAPIGateway.Session.Factions.AddNewNPCToFaction(faction.FactionId, factionDef?.Founder ?? faction.Name + " Leader");

						foreach (var member in _memberList)
							MyAPIGateway.Session.Factions.PromoteMember(faction.FactionId, member.PlayerId);

					}

				}

			}

			if (faction.FounderId != 0)
				return faction.FounderId;

			long result = 0;

			foreach (var member in faction.Members.Keys) {

				var factionMember = faction.Members[member];

                if (MyAPIGateway.Players.TryGetIdentityId(factionMember.PlayerId) == null)
                    continue;

				if (IsIdentityNPC(factionMember.PlayerId)) {

					result = factionMember.PlayerId;
					break;

				}

			}

			return result;

		}

		public static long GetFactionMemberIdFromTag(string tag) {

			foreach (var faction in NpcFactions) {

				if (faction?.Tag == null || tag != faction.Tag)
					continue;

				return GetFactionOwner(faction);

			}

			return 0;

		}



		public static void PopulateNpcFactionLists()
        {
			EconomyStationTypes.Add("MiningStation");
			EconomyStationTypes.Add("OrbitalStation");
			EconomyStationTypes.Add("Outpost");
			EconomyStationTypes.Add("SpaceStation");

			var identities = new List<IMyIdentity>();
			MyAPIGateway.Players.GetAllIdentites(identities);

			foreach (var id in MyAPIGateway.Session.Factions.Factions.Keys)
            {
				var faction = MyAPIGateway.Session.Factions.Factions[id];
				bool playerDetected = false;

				foreach (var member in faction.Members.Keys)
                {
					if (IsIdentityPlayer(faction.Members[member].PlayerId))
                    {
						var identityBlank = false;

						foreach (var ident in identities)
                        {
							if (ident.IdentityId == faction.Members[member].PlayerId)
								if (string.IsNullOrWhiteSpace(ident.DisplayName))
                                {
									identityBlank = true;
									break;
								}
						}

						if (!identityBlank)
                        {
							playerDetected = true;
							break;
						}
					}
				}

				if (playerDetected)
					continue;

				NpcFactions.Add(faction);
				NpcFactionTags.Add(faction.Tag);

				foreach (var factionOB in MyAPIGateway.Session.Factions.GetObjectBuilder().Factions)
                {
					if (faction.Tag != factionOB.Tag)
						continue;

					if (factionOB.FactionType == MyFactionTypes.Miner)
                    {
						EconomyFactionTags.Add(faction.Tag);
						NpcMinerFactions.Add(faction);
					}

					if (factionOB.FactionType == MyFactionTypes.Trader)
                    {
						EconomyFactionTags.Add(faction.Tag);
						NpcTraderFactions.Add(faction);
					}

					if (factionOB.FactionType == MyFactionTypes.Builder)
                    {
						EconomyFactionTags.Add(faction.Tag);
						NpcBuilderFactions.Add(faction);
					}

					if (factionOB.FactionType == MyFactionTypes.Military)
                    {
						EconomyFactionTags.Add(faction.Tag);
						NpcMilitaryFactions.Add(faction);
					}

					if (factionOB.FactionType == MyFactionTypes.Pirate)
                    {
						EconomyFactionTags.Add(faction.Tag);
						NpcPirateFactions.Add(faction);
					}

					if (factionOB.FactionType == MyFactionTypes.Custom)
                    {
						EconomyFactionTags.Add(faction.Tag);
						NpcCustomFactions.Add(faction);
					}
				}
			}
		}

		public static void ChangeDamageOwnerReputation(IMyRemoteControl remoteControl, List<string> factions, long attackingEntity, List<int> amounts, bool applyChangeToAttackerFaction, int minRep, int maxRep) {

			if (amounts.Count != factions.Count) {

				BehaviorLogger.Write("Could Not Do Reputation Change. Faction Tag and Rep Amount Counts Do Not Match", BehaviorDebugEnum.Action);
				return;

			}

			var owner = DamageHelper.GetAttackOwnerId(attackingEntity);

			if (owner == 0) {

				BehaviorLogger.Write("No Owner From Provided Id: " + attackingEntity, BehaviorDebugEnum.Action);
				return;

			}

			var ownerList = new List<long>();
			ownerList.Add(owner);
			ChangePlayerReputationWithFactions(remoteControl, amounts, ownerList, factions, applyChangeToAttackerFaction, minRep, maxRep);

		}

		public static void ChangeReputationWithPlayersInRadius(IMyRemoteControl remoteControl, double radius, List<int> amounts, List<string> factions, bool applyReputationChangeToFactionMembers, int minRep, int maxRep, List<string> ReputationPlayerConditionIds = null)
        {
			if (amounts.Count != factions.Count)
            {
				BehaviorLogger.Write("Could Not Do Reputation Change. Faction Tag and Rep Amount Counts Do Not Match", BehaviorDebugEnum.Action);
				return;
			}

			var playerIds = new List<long>();
			foreach (var player in PlayerManager.Players)
            {
				if (Vector3D.Distance(player.GetPosition(), remoteControl.GetPosition()) > radius)
					continue;

				if (ReputationPlayerConditionIds != null && ReputationPlayerConditionIds.Count > 0)
					if(!PlayerCondition.ArePlayerConditionsMet(ReputationPlayerConditionIds, player.Player.IdentityId))
						continue;

				if (player.Player.IdentityId != 0 && !playerIds.Contains(player.Player.IdentityId))
					playerIds.Add(player.Player.IdentityId);
			}

			ChangePlayerReputationWithFactions(remoteControl, amounts, playerIds, factions, applyReputationChangeToFactionMembers, minRep, maxRep);
		}


		public static void ChangePlayerReputationWithFactions(IMyRemoteControl remoteControl, int amount, List<long> players, string factionTag, bool applyReputationChangeToFactionMembers, int minRep, int maxRep)
		{
			var amounts = new List<int>();
			amounts.Add(amount);

			var factionTags = new List<string>();
			factionTags.Add(factionTag);

			ChangePlayerReputationWithFactions(remoteControl, amounts, players, factionTags, applyReputationChangeToFactionMembers, minRep, maxRep);
		}


		public static List<long> GetPlayersInFaction(IMyRemoteControl remoteControl, IMyFaction faction, double radius, List<string> ReputationPlayerConditionIds = null)
        {
			var playerIds = new List<long>();
			foreach (var player in PlayerManager.Players)
            {
                if (faction != MyAPIGateway.Session.Factions.TryGetPlayerFaction(player.Player.IdentityId))
                    continue;

				if (remoteControl != null && radius != -1 && Vector3D.Distance(player.GetPosition(), remoteControl.GetPosition()) > radius)
					continue;

				if (ReputationPlayerConditionIds != null && ReputationPlayerConditionIds.Count > 0)
					if(!PlayerCondition.ArePlayerConditionsMet(ReputationPlayerConditionIds, player.Player.IdentityId))
						continue;

				if (player.Player.IdentityId != 0 && !playerIds.Contains(player.Player.IdentityId))
					playerIds.Add(player.Player.IdentityId);
			}

            return playerIds;
		}


        public static List<IMyFaction> GetFactionsParsed(IMyRemoteControl remoteControl, string factionTag, long attackingEntity)
        {
            var returnList = new List<IMyFaction>();

            if (factionTag == "{Self}")
            {
                if (remoteControl == null)
                {
                    BehaviorLogger.Write("Cannot resolve {Self}-variable: No remote control.", BehaviorDebugEnum.Action);
                    return returnList;
                }
                returnList.Add(MyAPIGateway.Session.Factions.TryGetFactionByTag(remoteControl.GetOwnerFactionTag()));
            }

            else if (factionTag == "{Attacker}")
            {
                if (attackingEntity == 0) {
                    BehaviorLogger.Write("Cannot resolve {Attacker}-variable: No attacking entity.", BehaviorDebugEnum.Action);
                    return returnList;
                }

                var owner = DamageHelper.GetAttackOwnerId(attackingEntity);
                if (owner == 0) {
                    BehaviorLogger.Write("Cannot resolve {Attacker}-variable: No attacking entity.", BehaviorDebugEnum.Action);
                    return returnList;
                }

                var ownerFaction = MyAPIGateway.Session.Factions.TryGetPlayerFaction(owner);
                if (ownerFaction == null)
                {
                    var player = MyAPIGateway.Players.TryGetIdentityId(owner);
                    if (player != null)
                    {
                        returnList.Add(null);
                    }
                }
                else
                {
                    returnList.Add(ownerFaction);
                }
            }

            else if (factionTag == "{Friendlies}")
            {
                if (remoteControl == null)
                {
                    BehaviorLogger.Write("Cannot resolve {Friendlies}-variable: No remote control.", BehaviorDebugEnum.Action);
                    return returnList;
                }

                var refFaction = MyAPIGateway.Session.Factions.TryGetFactionByTag(remoteControl.GetOwnerFactionTag());
                foreach (var f in NpcFactions)
                {
                    if (MyAPIGateway.Session.Factions.GetReputationBetweenFactions(refFaction.FactionId, f.FactionId) >= 500)
                    {
                        returnList.Add(f);
                    }
                }
            }

            else if (factionTag == "{Neutrals}")
            {
                if (remoteControl == null)
                {
                    BehaviorLogger.Write("Cannot resolve {Neutrals}-variable: No remote control.", BehaviorDebugEnum.Action);
                    return returnList;
                }

                var refFaction = MyAPIGateway.Session.Factions.TryGetFactionByTag(remoteControl.GetOwnerFactionTag());
                foreach (var f in NpcFactions)
                {
                    if (MyAPIGateway.Session.Factions.GetReputationBetweenFactions(refFaction.FactionId, f.FactionId) < 500 && MyAPIGateway.Session.Factions.GetReputationBetweenFactions(refFaction.FactionId, f.FactionId) >= -500)
                    {
                        returnList.Add(f);
                    }
                }
            }

            else if (factionTag == "{Enemies}")
            {
                if (remoteControl == null)
                {
                    BehaviorLogger.Write("Cannot resolve {Enemies}-variable: No remote control.", BehaviorDebugEnum.Action);
                    return returnList;
                }

                var refFaction = MyAPIGateway.Session.Factions.TryGetFactionByTag(remoteControl.GetOwnerFactionTag());
                foreach (var f in NpcFactions)
                {
                    if (MyAPIGateway.Session.Factions.GetReputationBetweenFactions(refFaction.FactionId, f.FactionId) < -500)
                    {
                        returnList.Add(f);
                    }
                }
            }

            return returnList;
        }


        public static void ChangePlayerReputationWithFaction(List<long> players, IMyFaction faction, int amount, int target, int minRep, int maxRep)
        {
            foreach (var p in players)
            {
                var player = MyAPIGateway.Players.TryGetIdentityId(p);

                var oldRep = MyAPIGateway.Session.Factions.GetReputationBetweenPlayerAndFaction(player.IdentityId, faction.FactionId);
                var finalRep = oldRep;

                if (target != 0) finalRep = MathHelper.Clamp(target, -1500, 1500);
                else if (amount != 0) finalRep = MathHelper.Clamp(oldRep + amount, minRep, maxRep);

                //VRage.Utils.MyLog.Default.WriteLine(">>>>>>>>>>>>>>>>>>>>>> " + "SetRep: " + player.DisplayName + " / " + faction.Name + " oldRep: " + oldRep + " finalRep: " + finalRep);
                RelationManager.SetReputationWithFaction(player.IdentityId, faction.FactionId, finalRep);

                var steamId = MyAPIGateway.Players.TryGetSteamId(player.IdentityId);
                if (steamId > 0 && !player.IsBot) {
                    var message = new ReputationMessage(amount, faction.Tag, steamId);
                    var syncContainer = new SyncContainer(message);
                    SyncManager.SendSyncMesage(syncContainer, steamId);
                }
            }
        }


		public static void ChangeReputationBetweenFactions(IMyRemoteControl remoteControl, int target, int amount, string factionFromTag, string factionToTag, int minRep, int maxRep, long attackingEntity, double radius, List<string> ReputationPlayerConditionIds = null, bool applyReputationChangeToFactionMembers = false)
		{
            var player = MyAPIGateway.Players.TryGetIdentityId(DamageHelper.GetAttackOwnerId(attackingEntity));

            var factionFromList = GetFactionsParsed(remoteControl, factionFromTag, attackingEntity);
            var factionToList = GetFactionsParsed(remoteControl, factionToTag, attackingEntity);

            if (factionFromList.Count == 0 || factionToList.Count == 0)
                return;

            foreach (var factionFrom in factionFromList)
            {
                foreach (var factionTo in factionToList)
                {
                    // If the attacking player is not in a faction.
                    if (factionFrom == null || factionTo == null)
                    {
                        var faction = factionFrom == null ? factionTo : factionFrom;
                        var players = new List<long>();
                        players.Add(player.IdentityId);
                        ChangePlayerReputationWithFaction(players, faction, amount, target, minRep, maxRep);
                    }

                    // Normal case - attacker is in a faction.
                    else
                    {
                        var oldRep = MyAPIGateway.Session.Factions.GetReputationBetweenFactions(factionFrom.FactionId, factionTo.FactionId);
                        var finalRep = oldRep;
                        if (target != 0) finalRep = MathHelper.Clamp(target, -1500, 1500);
                        else if (amount != 0) finalRep = MathHelper.Clamp(oldRep + amount, minRep, maxRep);

                        //VRage.Utils.MyLog.Default.WriteLine(">>>>>>>>>>>>>>>>>>>>>> " + "SetRep: " + factionFrom.Name + " / " + factionTo.Name + " oldRep: " + oldRep + " finalRep: " + finalRep);
                        MyAPIGateway.Session.Factions.SetReputation(factionFrom.FactionId, factionTo.FactionId, finalRep);

                        if (applyReputationChangeToFactionMembers)
                        {
                            var factionFromPlayers = GetPlayersInFaction(remoteControl, factionTo, radius, ReputationPlayerConditionIds);
                            ChangePlayerReputationWithFaction(factionFromPlayers, factionFrom, amount, target, minRep, maxRep);

                            var factionToPlayers = GetPlayersInFaction(remoteControl, factionFrom, radius, ReputationPlayerConditionIds);
                            ChangePlayerReputationWithFaction(factionToPlayers, factionFrom, amount, target, minRep, maxRep);
                        }
                    }
                }
            }
		}


		public static void ChangePlayerReputationWithFactions(IMyRemoteControl remoteControl, List<int> amounts, List<long> players, List<string> factionTags, bool applyReputationChangeToFactionMembers, int minRep, int maxRep) {

			var allPlayerIds = new List<long>(players.ToList());

			if (applyReputationChangeToFactionMembers) {

				foreach (var owner in players) {

					var ownerFaction = MyAPIGateway.Session.Factions.TryGetPlayerFaction(owner);

					if (ownerFaction != null) {

						foreach (var member in ownerFaction.Members.Keys) {

							if (member != owner && member != 0 && !allPlayerIds.Contains(member))
								allPlayerIds.Add(member);

						}

					}

				}

			}

			for (int i = 0; i < factionTags.Count; i++) {

				var tag = factionTags[i];
				var amount = amounts[i];
				//MyAPIGateway.Utilities.ShowMessage("MES", $"{tag} {amount}");


				if (tag == "{Self}" && remoteControl != null)
				{
					tag = remoteControl.GetOwnerFactionTag();

				}
				var faction = MyAPIGateway.Session.Factions.TryGetFactionByTag(tag);

				if (faction == null)
					continue;

				foreach (var playerId in allPlayerIds) {

					string color = "Red";
					string modifier = "Decreased";
					var oldRep = MyAPIGateway.Session.Factions.GetReputationBetweenPlayerAndFaction(playerId, faction.FactionId);

					if ((oldRep <= -1500 && amount < 0) || (oldRep >= 1500 && amount > 0))
						continue;

					if (amount > 0) {

						color = "Green";
						modifier = "Increased";

					}

					int proposedRep = oldRep + amount;

					int newRep = oldRep;

					if (proposedRep >= minRep && proposedRep <= maxRep)
						newRep = MathHelper.Clamp(oldRep + amount, minRep, maxRep);
					else {

						if((proposedRep < minRep && Math.Sign(amount) == 1) || (proposedRep > minRep && Math.Sign(amount) == -1))
							newRep = oldRep + amount;

					}

					//Extra check
					newRep = MathHelper.Clamp(proposedRep, minRep, maxRep);

					RelationManager.SetReputationWithFaction(playerId, faction.FactionId, newRep);
					//MyVisualScriptLogicProvider.ShowNotification(string.Format("Reputation With {0} {1} By: {2}", faction.Tag, modifier, amount.ToString()), 2000, color, playerId);

					var steamId = MyAPIGateway.Players.TryGetSteamId(playerId);

					if (steamId > 0) {

						//BehaviorLogger.Write("Send Rep Sync Message", BehaviorDebugEnum.Owner);
						var message = new ReputationMessage(amount, tag, steamId);
						var syncContainer = new SyncContainer(message);
						SyncManager.SendSyncMesage(syncContainer, steamId);

					}

				}

			}

		}

		public static void ChangeFactionAccountByAmount(IMyRemoteControl remoteControl, int changeAmount, long attackingEntity){

			//Get the players Id
			var owner = DamageHelper.GetAttackOwnerId(attackingEntity);

			if (owner == 0) {

				BehaviorLogger.Write("No Owner From Provided Id: " + attackingEntity, BehaviorDebugEnum.Action);
				return;

			}

			var ownerFaction = MyAPIGateway.Session.Factions.TryGetPlayerFaction(owner);
			if (ownerFaction != null) {

				//Change the balance
				BehaviorLogger.Write($"Requesting balance change of[{changeAmount}] for [{ownerFaction.Tag}] ID[{attackingEntity}]", BehaviorDebugEnum.Action);
				ownerFaction.RequestChangeBalance(changeAmount);

				//Notify the players
				foreach(long playerId in ownerFaction.Members.Keys){

					var steamId = MyAPIGateway.Players.TryGetSteamId(playerId);
					if (steamId > 0) {

						//Notify the player.
						var message = new BalanceChangeMessage(steamId, ownerFaction.Name, changeAmount);
						var syncContainer = new SyncContainer(message);
						SyncManager.SendSyncMesage(syncContainer, steamId);

					}

				}

			}

		}

		public static bool CompareAllowedOwnerTypes(TargetOwnerEnum allowedOwner, TargetOwnerEnum resultOwner) {

			//Owner: Unowned
			if (allowedOwner.HasFlag(TargetOwnerEnum.Unowned) && resultOwner.HasFlag(TargetOwnerEnum.Unowned)) {

				return true;

			}

			//Owner: Owned
			if (allowedOwner.HasFlag(TargetOwnerEnum.Owned) && resultOwner.HasFlag(TargetOwnerEnum.Owned)) {

				return true;

			}

			//Owner: Player
			if (allowedOwner.HasFlag(TargetOwnerEnum.Player) && resultOwner.HasFlag(TargetOwnerEnum.Player)) {

				return true;

			}

			//Owner: NPC
			if (allowedOwner.HasFlag(TargetOwnerEnum.NPC) && resultOwner.HasFlag(TargetOwnerEnum.NPC)) {

				return true;

			}

			return false;

		}

		public static bool CompareAllowedReputation(TargetRelationEnum allowedRelations, TargetRelationEnum resultRelation) {

			if (allowedRelations.HasFlag(TargetRelationEnum.Faction) && resultRelation.HasFlag(TargetRelationEnum.Faction)) {

				return true;

			}

			//Relation: Neutral
			if (allowedRelations.HasFlag(TargetRelationEnum.Neutral) && resultRelation.HasFlag(TargetRelationEnum.Neutral)) {

				return true;

			}

			//Relation: Enemy
			if (allowedRelations.HasFlag(TargetRelationEnum.Enemy) && resultRelation.HasFlag(TargetRelationEnum.Enemy)) {

				return true;

			}

			//Relation: Friend
			if (allowedRelations.HasFlag(TargetRelationEnum.Friend) && resultRelation.HasFlag(TargetRelationEnum.Friend)) {

				return true;

			}

			//Relation: Unowned
			if (allowedRelations.HasFlag(TargetRelationEnum.Unowned) && resultRelation.HasFlag(TargetRelationEnum.Unowned)) {

				return true;

			}

			return false;

		}

	}

}

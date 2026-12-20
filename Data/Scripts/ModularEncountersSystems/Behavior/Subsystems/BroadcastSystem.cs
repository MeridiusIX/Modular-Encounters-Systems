using ModularEncountersSystems.Behavior.Subsystems.Trigger;
using ModularEncountersSystems.Core;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Logging;
using ModularEncountersSystems.Spawning.Manipulation;
using ModularEncountersSystems.Sync;
using Sandbox.Game;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Text;
using VRageMath;

namespace ModularEncountersSystems.Behavior.Subsystems
{
    public class BroadcastSystem
    {
        //Configurable
        public bool UseChatSystem;
        public bool UseNotificationSystem;
        public bool DelayChatIfSoundPlaying;
        public bool SingleChatPerTrigger;
        public string ChatAuthor;
        public string ChatAuthorColor;

        //New Classes
        public List<ChatProfile> ChatControlReference;

        //Non-Configurable
        public IMyRemoteControl RemoteControl;
        private IBehavior _behavior;
        public string LastChatMessageSent;
        public List<IMyRadioAntenna> AntennaList;
        public double HighestRadius;
        public string HighestAntennaRangeName;
        public Vector3D AntennaCoords;
        public List<long> SpecificPlayerIds;
        public Random Rnd;


        public BroadcastSystem(IBehavior behavior, IMyRemoteControl remoteControl = null)
        {
            UseChatSystem = false;
            UseNotificationSystem = false;
            DelayChatIfSoundPlaying = true;
            SingleChatPerTrigger = true;
            ChatAuthor = "";
            ChatAuthorColor = "";

            ChatControlReference = new List<ChatProfile>();

            RemoteControl = null;
            _behavior = behavior;
            LastChatMessageSent = "";
            AntennaList = new List<IMyRadioAntenna>();
            HighestRadius = 0;
            HighestAntennaRangeName = "";
            AntennaCoords = Vector3D.Zero;
            SpecificPlayerIds = new List<long>();
            Rnd = new Random();

            Setup(remoteControl);
        }

        private void Setup(IMyRemoteControl remoteControl)
        {
            if (remoteControl == null || MyAPIGateway.Entities.Exist(remoteControl?.SlimBlock?.CubeGrid) == false)
                return;

            this.RemoteControl = remoteControl;
            RefreshAntennaList();
        }

        public void BroadcastRequest(ChatProfile chat, Command command, List<long> specificPlayerIds = null)
        {
            string message = "";
            string sound = "";
            string avatar = "";
            float volume = 1;
            var broadcastType = BroadcastType.None;

            if (!chat.CheckForCustomNames)
            {
                chat.CheckForCustomNames = true;

                if (_behavior?.CurrentGrid?.Npc?.ChatAuthorName != null)
                    chat.Author = _behavior.CurrentGrid.Npc.ChatAuthorName;
            }

            if (chat.Chance < 100)
            {
                var roll = Rnd.Next(0, 101);
                if (roll > chat.Chance)
                {
                    BehaviorLogger.Write(chat.ProfileSubtypeId + ": Chat Chance Roll Failed", BehaviorDebugEnum.Chat);
                    return;
                }
            }

            if (chat.ProcessChat(ref message, ref sound, ref broadcastType, ref avatar, ref volume) == false)
            {
                BehaviorLogger.Write(chat.ProfileSubtypeId + ": Process Chat Fail", BehaviorDebugEnum.Chat);
                return;
            }

            if ((this.LastChatMessageSent == message || string.IsNullOrWhiteSpace(message)) && !chat.AllowDuplicatedMessages)
            {
                BehaviorLogger.Write(chat.ProfileSubtypeId + ": Last Message Same", BehaviorDebugEnum.Chat);
                return;
            }

            if (chat.IgnoreAntennaRequirement || chat.SendToAllOnlinePlayers)
            {
                this.HighestRadius = chat.IgnoredAntennaRangeOverride;
                this.HighestAntennaRangeName = "";
                this.AntennaCoords = this.RemoteControl.GetPosition();
            }
            else
            {
                GetHighestAntennaRange();

                if (this.HighestRadius == 0)
                {
                    BehaviorLogger.Write(chat.ProfileSubtypeId + ": No Valid Antenna", BehaviorDebugEnum.Chat);
                    return;
                }
            }

            BehaviorLogger.Write(chat.ProfileSubtypeId + ": Sending Chat to all Players within distance: " + this.HighestRadius.ToString(), BehaviorDebugEnum.Chat);

            var factionTag = this.RemoteControl.GetOwnerFactionTag();
            bool factionTagcheck = string.IsNullOrWhiteSpace(factionTag);
            if (message.Contains("{AntennaName}"))
                message = message.Replace("{AntennaName}", this.HighestAntennaRangeName);

            if (this.RemoteControl?.SlimBlock?.CubeGrid?.CustomName != null && message.Contains("{GridName}"))
                message = message.Replace("{GridName}", this.RemoteControl.SlimBlock.CubeGrid.CustomName);

            if (factionTagcheck == false && message.Contains("{Faction}"))
                message = message.Replace("{Faction}", factionTag);

            if (chat.UseRandomNameGeneratorFromMES)
                message = RandomNameGenerator.CreateRandomNameFromPattern(message);

            var authorName = chat.Author;
            if (authorName.Contains("{AntennaName}"))
                authorName = authorName.Replace("{AntennaName}", this.HighestAntennaRangeName);

            if (this.RemoteControl?.SlimBlock?.CubeGrid?.CustomName != null && authorName.Contains("{GridName}"))
                authorName = authorName.Replace("{GridName}", this.RemoteControl.SlimBlock.CubeGrid.CustomName);

            if (factionTagcheck == false && authorName.Contains("{Faction}"))
                authorName = authorName.Replace("{Faction}", factionTag);

            if (authorName.Contains("{OriginalName}"))
                authorName = authorName.Replace("{OriginalName}", this._behavior.CurrentGrid?.Npc.FriendlyName ?? this.HighestAntennaRangeName);

            authorName = IdsReplacer.ReplaceId(_behavior?.CurrentGrid?.Npc ?? null, authorName);
            authorName = Utilities.ClearAntennaThoughtBubble(authorName);

            bool sentToAll = false;

            SpecificPlayerIds.Clear();

            if (command != null && chat.SendToCommandPlayer)
                SpecificPlayerIds.Add(command.PlayerIdentity);

            if (specificPlayerIds != null)
                foreach (var id in specificPlayerIds)
                    SpecificPlayerIds.Add(id);

            foreach (var player in PlayerManager.Players)
            {
                var playerId = chat.SendToAllOnlinePlayers ? 0 : player.Player.IdentityId;
                var playerName = chat.SendToAllOnlinePlayers ? "Player" : player.Player.DisplayName;

                if (chat.SendToSpecificPlayers && chat.PlayerConditionIds != null && chat.PlayerConditionIds.Count > 0)
                    if (PlayerCondition.ArePlayerConditionsMet(chat.PlayerConditionIds, playerId))
                        SpecificPlayerIds.Add(playerId);

                if (chat.SendToCommandPlayer || chat.SendToSpecificPlayers)
                    if (!SpecificPlayerIds.Contains(playerId))
                        continue;

                if (!chat.SendToAllOnlinePlayers && player.Player.Character == null)
                    continue;

                if (!chat.SendToAllOnlinePlayers && (Vector3D.Distance(player.GetPosition(), this.AntennaCoords) > this.HighestRadius))
                    continue; //player too far

                var modifiedMsg = message;
                if (modifiedMsg.Contains("{PlayerName}") == true)
                    modifiedMsg = modifiedMsg.Replace("{PlayerName}", playerName);

                if (modifiedMsg.Contains("{PlayerFactionName}") == true)
                {
                    var playerFaction = MyAPIGateway.Session.Factions.TryGetPlayerFaction(playerId);
                    if (playerFaction != null)
                        modifiedMsg = modifiedMsg.Replace("{PlayerFactionName}", playerFaction.Name);
                    else
                        modifiedMsg = modifiedMsg.Replace("{PlayerFactionName}", "Unaffiliated");
                }

                if (modifiedMsg.Contains("{GPS}") == true)
                {
                    var modifiedLabel = chat.GPSLabel;
                    if (modifiedLabel.Contains("{AntennaName}"))
                        modifiedLabel = modifiedLabel.Replace("{AntennaName}", this.HighestAntennaRangeName);

                    if (this.RemoteControl?.SlimBlock?.CubeGrid?.CustomName != null && modifiedLabel.Contains("{GridName}"))
                        modifiedLabel = modifiedLabel.Replace("{GridName}", this.RemoteControl.SlimBlock.CubeGrid.CustomName);

                    modifiedMsg = modifiedMsg.Replace("{GPS}", GetGPSString(modifiedLabel));

                    var GPSOffsetVector = Vector3D.Transform(chat.GPSOffset, RemoteControl.SlimBlock.CubeGrid.PositionComp.GetOrientation());

                    SendGPSToPlayer(modifiedLabel, RemoteControl.SlimBlock.CubeGrid.WorldAABB.Center + GPSOffsetVector, playerId);
                }

                modifiedMsg = IdsReplacer.ReplaceId(_behavior?.CurrentGrid?.Npc ?? null, modifiedMsg);

                var authorColor = chat.Color;
                if (authorColor == "{PlayerRelation}")
                {
                    var faction = MyAPIGateway.Session.Factions.TryGetFactionByTag(factionTag);

                    if (faction != null)
                    {
                        var factionId = faction.FactionId;
                        var PlayerFactionRelation = MyAPIGateway.Session.Factions.GetReputationBetweenPlayerAndFaction(playerId, factionId);

                        if (PlayerFactionRelation <= -501)
                            authorColor = "Red";

                        if (PlayerFactionRelation >= -500 && PlayerFactionRelation < 500)
                            authorColor = "White";

                        if (PlayerFactionRelation >= 500)
                            authorColor = "Green";
                    }
                }

                if (authorColor != "White" && authorColor != "Red" && authorColor != "Green" && authorColor != "Blue" && authorColor != "{PlayerRelation}")
                    authorColor = "White";

                if (!sentToAll)
                {
                    if (broadcastType == BroadcastType.Chat || broadcastType == BroadcastType.Both)
                        MyVisualScriptLogicProvider.SendChatMessage(modifiedMsg, authorName, playerId, authorColor);

                    if (broadcastType == BroadcastType.Notify || broadcastType == BroadcastType.Both)
                    {
                        if (playerId == 0)
                            MyVisualScriptLogicProvider.ShowNotificationToAll(modifiedMsg, 6000, authorColor);
                        else
                            MyVisualScriptLogicProvider.ShowNotification(modifiedMsg, 6000, authorColor, playerId);
                    }
                }

                if (string.IsNullOrWhiteSpace(sound) == false && sound != "None")
                {
                    var effect = new Effects();
                    effect.Mode = EffectSyncMode.PlayerSound;
                    effect.SoundId = sound;
                    effect.AvatarId = avatar;
                    effect.SoundVolume = volume;

                    var sync = new SyncContainer(effect);
                    SyncManager.SendSyncMesage(sync, player.Player.SteamUserId);
                }

                if (playerId == 0)
                    sentToAll = true;
            }
        }

        public void ProcessAutoMessages()
        {
            if (MES_SessionCore.IsServer == false || (this.UseChatSystem == false && this.UseNotificationSystem == false))
                return;
        }

        private void GetHighestAntennaRange()
        {
            this.HighestRadius = 0;
            this.AntennaCoords = Vector3D.Zero;
            this.HighestAntennaRangeName = "";

            foreach (var antenna in this.AntennaList)
            {
                if (antenna?.SlimBlock == null)
                    continue;

                if (antenna.IsWorking == false || antenna.IsFunctional == false || antenna.IsBroadcasting == false)
                    continue;

                if (antenna.Radius > this.HighestRadius)
                {
                    this.HighestRadius = antenna.Radius;
                    this.AntennaCoords = antenna.GetPosition();

                    if (!string.IsNullOrWhiteSpace(antenna.HudText))
                        this.HighestAntennaRangeName = antenna.HudText;

                    else if (antenna.ShowShipName && !string.IsNullOrWhiteSpace(antenna?.SlimBlock?.CubeGrid?.CustomName))
                        this.HighestAntennaRangeName = antenna.SlimBlock.CubeGrid.CustomName;

                    else
                        this.HighestAntennaRangeName = antenna.CustomName;
                }
            }
        }

        public void RefreshAntennaList()
        {
            if (this.RemoteControl == null || MyAPIGateway.Entities.Exist(this.RemoteControl?.SlimBlock?.CubeGrid) == false)
                return;

            this.AntennaList.Clear();
            var blockList = BlockCollectionHelper.GetGridAntennas(this.RemoteControl.SlimBlock.CubeGrid);

            foreach (var block in blockList)
                if (block != null)
                    this.AntennaList.Add(block);
        }

        internal string GetGPSString(string name)
        {
            var coords = RemoteControl.SlimBlock.CubeGrid.WorldAABB.Center;

            StringBuilder stringBuilder = new StringBuilder("GPS:", 256);
            stringBuilder.Append(name);
            stringBuilder.Append(":");
            stringBuilder.Append(Math.Round(coords.X, 2).ToString());
            stringBuilder.Append(":");
            stringBuilder.Append(Math.Round(coords.Y, 2).ToString());
            stringBuilder.Append(":");
            stringBuilder.Append(Math.Round(coords.Z, 2).ToString());
            stringBuilder.Append(":");

            return stringBuilder.ToString();
        }

        internal void SendGPSToPlayer(string gpsName, Vector3D gpsCoords, long playerId)
        {
            var gps = MyAPIGateway.Session.GPS.Create(gpsName, "", gpsCoords, false);
            MyAPIGateway.Session.GPS.AddGps(playerId, gps);
        }
    }
}

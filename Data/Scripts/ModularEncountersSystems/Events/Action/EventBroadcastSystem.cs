using ModularEncountersSystems.Behavior.Subsystems.Trigger;
using ModularEncountersSystems.Core;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.Logging;
using ModularEncountersSystems.Sync;
using Sandbox.Game;
using System;
using System.Collections.Generic;

namespace ModularEncountersSystems.Events.Action
{
    public struct ChatDetails
    {
        public bool UseChat;
        public double ChatTriggerDistance;
        public int ChatMinTime;
        public int ChatMaxTime;
        public int ChatChance;
        public int MaxChats;
        public List<string> ChatMessages;
        public List<string> ChatAudio;
        public List<BroadcastType> BroadcastChatType;
    }

    public class EventBroadcastSystem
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
        public string LastChatMessageSent;
        public List<long> SpecificPlayerIds;

        public Random Rnd;


        public EventBroadcastSystem()
        {
            UseChatSystem = false;
            UseNotificationSystem = false;
            DelayChatIfSoundPlaying = true;
            SingleChatPerTrigger = true;
            ChatAuthor = "";
            ChatAuthorColor = "";

            ChatControlReference = new List<ChatProfile>();

            LastChatMessageSent = "";
            SpecificPlayerIds = new List<long>();
            Rnd = new Random();
        }


        public void BroadcastRequest(ChatProfile chat, Command command = null, List<long> specificPlayerIds = null)
        {
            string message = "";
            string sound = "";
            string avatar = "";
            float volume = 1;
            var broadcastType = BroadcastType.None;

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

            BehaviorLogger.Write(chat.ProfileSubtypeId + ": Sending Chat to all Players within distance: ", BehaviorDebugEnum.Chat);

            bool sentToAll = false;

            SpecificPlayerIds.Clear();

            if (command != null && chat.SendToCommandPlayer)
                SpecificPlayerIds.Add(command.PlayerIdentity);

            if (specificPlayerIds != null)
                foreach (var id in specificPlayerIds)
                    SpecificPlayerIds.Add(id);

            foreach (var player in PlayerManager.Players)
            {
                var playerId = player.Player.IdentityId;
                var playerName = player.Player.DisplayName;
                var modifiedMsg = message;

                if (modifiedMsg.Contains("{PlayerName}") == true)
                    modifiedMsg = modifiedMsg.Replace("{PlayerName}", playerName);

                if (chat.SendToSpecificPlayers && chat.PlayerConditionIds != null)
                {
                    if (PlayerCondition.ArePlayerConditionsMet(chat.PlayerConditionIds, playerId))
                        SpecificPlayerIds.Add(playerId);
                }

                if (specificPlayerIds != null || chat.SendToCommandPlayer || chat.SendToSpecificPlayers)
                {
                    if (!SpecificPlayerIds.Contains(playerId))
                        continue;
                }

                var authorName = chat.Author;
                var authorColor = chat.Color;
                if (authorColor != "White" && authorColor != "Red" && authorColor != "Green" && authorColor != "Blue" && authorColor != "{PlayerRelation}")
                    authorColor = "White";

                // "/None" = no text, but the sound still plays
                if (!sentToAll && message != "/None")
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

                if (string.IsNullOrWhiteSpace(sound) == false && sound != "None" && sound != "/None")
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
    }
}

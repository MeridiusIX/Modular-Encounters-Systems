using System.Collections.Generic;
using System.Linq;
using ModularEncountersSystems.Behavior.Subsystems;
using ModularEncountersSystems.Behavior.Subsystems.Trigger;
using ModularEncountersSystems.Entities;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.Logging;
using ProtoBuf;
using Sandbox.Game.Components;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Game.Entity;
using VRage.Game.Entity.UseObject;
using VRage.Game.ModAPI;
using VRage.ObjectBuilders;
using VRageMath;

namespace ModularEncountersSystems.Helpers
{

    [ProtoContract]
    public class BotBlockInteraction
    {
        [ProtoMember(1)] public BlockInteractionType InteractionType;
        [ProtoMember(2)] public string BlockDefinitionId;
        [ProtoMember(3)] public string BlockName;

        [ProtoIgnore]
        private Dictionary<BlockInteractionType, string> InteractionTypeMapping = new Dictionary<BlockInteractionType, string>
        {
            { BlockInteractionType.Contract, "contract" },
            { BlockInteractionType.Store, "store" },
            { BlockInteractionType.Services, "services" },
            { BlockInteractionType.ATM, "ATM" },
        };
        public enum BlockInteractionType
        {
            Contract,
            Store,
            Services,
            ATM,
        }

        public BotBlockInteraction()
        {

        }

        public BotBlockInteraction(BlockInteractionType interactionType, string blockDefinitionId, string blockName)
        {
            this.InteractionType = interactionType;
            this.BlockDefinitionId = blockDefinitionId;
            this.BlockName = blockName;
        }

        public static bool TryCreate(BlockInteractionType interactionType, string blockDefinitionId, string blockName, GridEntity grid, out BotBlockInteraction result)
        {
            result = null;

            MyDefinitionId definitionId;
            bool parsed = MyDefinitionId.TryParse(blockDefinitionId, out definitionId);
            if (!parsed)
                return false;

            if (grid == null)
                return false;

            foreach (var block in grid.AllTerminalBlocks)
            {
                if (block.Block.BlockDefinition == definitionId && block.Block.DisplayNameText == blockName)
                {
                    result = new BotBlockInteraction(interactionType, blockDefinitionId, blockName);
                    return true;
                }
            }

            return false;
        }

        public bool Activate(Vector3D position, double radius, IMyCharacter user)
        {
            var sphere = new BoundingSphereD(position, radius);
            var tmpEntities = new List<MyEntity>(64); // no need to re-use for such a rare event
            MyGamePruningStructure.Instance.GetTopMostEntities(ref sphere, tmpEntities, MyEntityQueryType.Both);

            List<string> errors = null; // assign this a list to get errors printed to HUD
            try
            {
                if (errors != null)
                {
                    int nearGrids = tmpEntities.Select(e => e is MyCubeGrid).Count();
                    if (nearGrids == 0)
                        errors.Add($"No grids within {radius}m of {position}.");
                }

                foreach (var ent in tmpEntities)
                {
                    var gridEnt = GridManager.GetGridEntity(ent as MyCubeGrid);
                    if (gridEnt == null)
                        continue;

                    if (gridEnt.Npc == null)
                        continue;

                    MyDefinitionId definitionId;
                    MyDefinitionId.TryParse(BlockDefinitionId, out definitionId);

                    foreach (var block in gridEnt.AllTerminalBlocks)
                    {
                        if (block.Block.BlockDefinition != definitionId)
                            continue;

                        if (block.Block.DisplayNameText != BlockName)
                            continue;

                        var useObjectsComp = block.Block.Components.Get<MyUseObjectsComponentBase>() as MyUseObjectsComponent;
                        if (useObjectsComp == null)
                        {
                            if (errors != null)
                                errors.Add($"{gridEnt.GridName}: Block doesn't have MyUseObjectsComponent");
                            continue;
                        }

                        foreach (MyUseObjectsComponent.DetectorData data in useObjectsComp.DetectorInteractiveObjects.Values)
                        {
                            if (data.DetectorName == InteractionTypeMapping[InteractionType])
                            {
                                data.UseObject.Use(UseActionEnum.Manipulate, user);
                                return true;
                            }
                        }

                        if (errors != null)
                            errors.Add($"{gridEnt.GridName}: Block doesn't have expected '{InteractionTypeMapping[InteractionType]}' detector");
                    }
                }

                return false;
            }
            finally
            {
                if (errors != null && errors.Count > 0)
                    BehaviorLogger.Write($"Errors: {string.Join("\n", errors)}", BehaviorDebugEnum.Error);
            }
        }
    }

    [ProtoContract]
    public class BotCommandInteraction
    {
        [ProtoMember(1)] public string CommandProfileId;

        public BotCommandInteraction()
        {

        }

        public BotCommandInteraction(string commandProfileId)
        {
            this.CommandProfileId = commandProfileId;
        }

        public static bool TryCreate(string commandProfileId, out BotCommandInteraction result)
        {
            result = null;

            CommandProfile commandProfile = null;
            if (!ProfileManager.CommandProfiles.TryGetValue(commandProfileId, out commandProfile))
            {
                BehaviorLogger.Write($"Bot Interaction: Could not find Command Profile '{commandProfileId}' - Bot Interaction cannot be created.", BehaviorDebugEnum.Error);
                return false;
            }

            result = new BotCommandInteraction(commandProfileId);

            return true;
        }

        public bool Activate(GridEntity grid)
        {
            CommandProfile commandProfile = null;
            if (!ProfileManager.CommandProfiles.TryGetValue(CommandProfileId, out commandProfile))
            {
                BehaviorLogger.Write($"Bot Interaction: Could not find Command Profile '{CommandProfileId}' - Bot Interaction cannot be activated.", BehaviorDebugEnum.Error);
                return false;
            }

            if (grid == null)
            {
                BehaviorLogger.Write($"Bot Interaction: Grid is null. Bot Interaction cannot be activated.", BehaviorDebugEnum.Error);
                return false;
            }

            var newCommand = new Command();
            newCommand.PrepareCommand(grid.Behavior, commandProfile, null, null, 0, 0);
            BehaviorLogger.Write("Bot Interaction: Sending Command: " + newCommand.CommandCode, BehaviorDebugEnum.Command);

            CommandHelper.SendCommand(newCommand);

            return true;
        }
    }

    [ProtoContract]
    public class BotDialogueInteraction
    {
        [ProtoMember(1)] public string DialogueBankName;
        [ProtoMember(2)] public List<string> PlayerConditionIds;
        [ProtoMember(3)] public string ActiveDialogueCueId;

        public BotDialogueInteraction()
        {

        }

        public BotDialogueInteraction(string dialogueBankName, string dialogueCueId, List<string> playerConditionIds = null)
        {
            this.DialogueBankName = dialogueBankName;
            this.ActiveDialogueCueId = dialogueCueId;
            this.PlayerConditionIds = playerConditionIds;
        }

        public static bool TryCreate(string dialogueBankName, string dialogueCueId, out BotDialogueInteraction result, List<string> playerConditionIds = null)
        {
            result = null;

            if (!dialogueBankName.EndsWith(".xml"))
                dialogueBankName += ".xml";

            DialogueBank dialogueBank = ProfileManager.GetDialogueBank(dialogueBankName);
            if (dialogueBank == null)
            {
                BehaviorLogger.Write($"Bot Interaction: DialogueBank '{dialogueBankName}' could not be found. Bot Interaction cannot be created.", BehaviorDebugEnum.Error);
                return false;
            }

            result = new BotDialogueInteraction(dialogueBankName, dialogueCueId, playerConditionIds);

            return true;
        }

        public void SetActiveDialogueCueId(string dialogueCueId)
        {
            this.ActiveDialogueCueId = dialogueCueId;
        }

        public bool Activate(BotEntity bot, GridEntity grid, BroadcastSystem broadcast, string dialogueCueId = null)
        {
            if (bot == null)
            {
                BehaviorLogger.Write($"Bot Interaction: Bot could not be found. Bot Interaction cannot be activated.", BehaviorDebugEnum.Error);
                return false;
            }

            DialogueBank dialogueBank = ProfileManager.GetDialogueBank(DialogueBankName);
            if (dialogueBank == null)
            {
                BehaviorLogger.Write($"Bot Interaction: DialogueBank '{DialogueBankName}' could not be found. Bot Interaction cannot be activated.", BehaviorDebugEnum.Error);
                return false;
            }

            if (grid == null)
            {
                BehaviorLogger.Write($"Bot Interaction: Grid is null. Bot Interaction cannot be activated.", BehaviorDebugEnum.Error);
                return false;
            }

            if (broadcast == null)
            {
                BehaviorLogger.Write($"Bot Interaction: Broadcast System is null - Bot Interaction cannot be activated.", BehaviorDebugEnum.Error);
                return false;
            }

            string _dialogueCueId = ActiveDialogueCueId;
            if (dialogueCueId != null)
                _dialogueCueId = dialogueCueId;

            ChatProfile chat = null;
            if (!dialogueBank.GetChatProfile(_dialogueCueId, ref chat, true))
            {
                BehaviorLogger.Write($"Bot Interaction: Chat Profile defined in DialogueBank '{DialogueBankName}' cannot be found. Bot Interaction cannot be activated.", BehaviorDebugEnum.Error);
                return false;
            }

            List<long> tempPlayerIdList = new List<long>();
            if (PlayerConditionIds != null)
                foreach (var player in PlayerManager.Players)
                {
                    if (PlayerCondition.ArePlayerConditionsMet(PlayerConditionIds, player.Player.IdentityId, true, bot.Bot.GetPosition()))
                        tempPlayerIdList.Add(player.Player.IdentityId);
                }
            else
                tempPlayerIdList = PlayerManager.Players.Select(x => x.Player.IdentityId).ToList();

            chat.Author = bot.Bot.DisplayName;
            chat.IgnoreAntennaRequirement = true;
            chat.IgnoredAntennaRangeOverride = 20;
            BehaviorLogger.Write("Bot Interaction: Attempting Chat Broadcast.", BehaviorDebugEnum.Bot);
            broadcast.BroadcastRequest(chat, null, tempPlayerIdList);

            return true;
        }
    }

    [ProtoContract]
    public class BotCustomFunctionInteraction
    {
        [ProtoMember(1)] public string CustomFunctionName;
        [ProtoMember(2)] public List<string> ArgumentsString;
        [ProtoMember(3)] public List<bool> ArgumentsBool;
        [ProtoMember(4)] public List<int> ArgumentsInt;
        [ProtoMember(5)] public List<float> ArgumentsFloat;
        [ProtoMember(6)] public List<long> ArgumentsLong;
        [ProtoMember(7)] public List<double> ArgumentsDouble;
        [ProtoMember(8)] public List<Vector3D> ArgumentsVector3D;

        public BotCustomFunctionInteraction()
        {

        }

        public BotCustomFunctionInteraction(string customFunctionName, List<string> argumentsString = null, List<bool> argumentsBool = null, List<int> argumentsInt = null, List<float> argumentsFloat = null, List<long> argumentsLong = null, List<double> argumentsDouble = null, List<Vector3D> argumentsVector3D = null)
        {
            this.CustomFunctionName = customFunctionName;
            this.ArgumentsString = argumentsString;
            this.ArgumentsBool = argumentsBool;
            this.ArgumentsInt = argumentsInt;
            this.ArgumentsFloat = argumentsFloat;
            this.ArgumentsLong = argumentsLong;
            this.ArgumentsDouble = argumentsDouble;
            this.ArgumentsVector3D = argumentsVector3D;
        }

        public bool Activate()
        {
            // TODO: Implement this.
            return false;
        }
    }
}
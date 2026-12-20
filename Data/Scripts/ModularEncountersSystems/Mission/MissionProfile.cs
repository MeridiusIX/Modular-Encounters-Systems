using ModularEncountersSystems.Helpers;
using System;
using System.Collections.Generic;
using System.Text;

namespace ModularEncountersSystems.Missions
{
    public enum MissionType
    {
        Custom,
        Acquisition
    }

    public class MissionProfile
    {
        public string ProfileSubtypeId;
        public string ContractSubtypeId;
        public List<string> Tags;
        public string Title;
        public string Description;

        public string Reward;
        public string Collateral;
        public string ReputationReward;
        public string FailReputationPrice;
        public string Duration;


        public List<string> ReplaceKeys;
        public List<string> ReplaceValues;
        public Dictionary<string, string> ReplacePairs;


        public MissionType MissionType;

        public string StoreProfileId;

        public bool SoloMission;
        public double SharedMissionPlayerRange;

        //Conditions
        public List<string> PersistentEventConditionIds;
        public List<string> EventConditionIds;
        public bool UseAnyPassingEventCondition;

        public List<string> LeadPlayerConditionIds;
        public List<string> PlayerConditionIds;

        public string OverrideFaction;

        public string InstanceEventGroupId;
        public bool Exclusive;

        public bool PreventAbandon;

        public List<string> CustomApiMapping;
        public string ActivateBooleanNameOnSucces;

        public Dictionary<string, Action<string, object>> EditorReference;

        public MissionProfile()
        {
            ProfileSubtypeId = "";
            ContractSubtypeId = "MESContract";
            Tags = new List<string>();
            Title = "";
            Description = "";
            Reward = "";
            Collateral = "";
            ReputationReward = "";
            FailReputationPrice = "";
            Duration = "-1";
            OverrideFaction = "";

            MissionType = MissionType.Custom;
            StoreProfileId = "MES-StoreProfile-Example";
            ReplaceKeys = new List<string>();
            ReplaceValues = new List<string>();
            ReplacePairs = new Dictionary<string, string>();

            SoloMission = false;
            SharedMissionPlayerRange = 400;

            PersistentEventConditionIds = new List<string>();
            UseAnyPassingEventCondition = false;
            EventConditionIds = new List<string>();

            LeadPlayerConditionIds = new List<string>();

            PlayerConditionIds = new List<string>();


            InstanceEventGroupId = "";
            ActivateBooleanNameOnSucces = "";

            Exclusive = false;
            PreventAbandon = false;
            CustomApiMapping = new List<string>();

            EditorReference = new Dictionary<string, Action<string, object>> {
                {"ContractSubtypeId", (s, o) => TagParse.TagStringCheck(s, ref ContractSubtypeId) },
                {"Tags", (s, o) => TagParse.TagStringListCheck(s, ref Tags) },
                {"Title", (s, o) => TagParse.TagStringCheck(s, ref Title) },
                {"Description", (s, o) => TagParse.TagStringCheck(s, ref Description) },

                {"Reward", (s, o) => TagParse.TagStringCheck(s, ref Reward) },
                {"Collateral", (s, o) => TagParse.TagStringCheck(s, ref Collateral) },
                {"ReputationReward", (s, o) => TagParse.TagStringCheck(s, ref ReputationReward) },
                {"FailReputationPrice", (s, o) => TagParse.TagStringCheck(s, ref FailReputationPrice) },
                {"Duration", (s, o) => TagParse.TagStringCheck(s, ref Duration) },

                {"ReplaceKeys", (s, o) => TagParse.TagStringListCheck(s,false, ref ReplaceKeys) },
                {"ReplaceValues", (s, o) => TagParse.TagStringListCheck(s, false,ref ReplaceValues) },
                {"ReplacePairs", (s, o) => TagParse.TagStringDictCheck(s,ref ReplacePairs) },

                {"PersistantEventConditionIds", (s, o) => TagParse.TagStringListCheck(s, ref PersistentEventConditionIds) }, // Kept for backwards compatibility
                {"PersistentEventConditionIds", (s, o) => TagParse.TagStringListCheck(s, ref PersistentEventConditionIds) },

                {"UseAnyPassingEventCondition", (s, o) => TagParse.TagBoolCheck(s, ref UseAnyPassingEventCondition) },
                {"EventConditionIds", (s, o) => TagParse.TagStringListCheck(s, ref EventConditionIds) },

                {"OverrideFaction", (s, o) => TagParse.TagStringCheck(s, ref OverrideFaction) },

                {"StoreProfileId", (s, o) => TagParse.TagStringCheck(s, ref StoreProfileId) },

                {"MissionType", (s, o) => TagParse.TagMissionTypeCheck(s, ref MissionType) },

                {"LeadPlayerConditionIds", (s, o) => TagParse.TagStringListCheck(s, ref LeadPlayerConditionIds) },

                {"PlayerConditionIds", (s, o) => TagParse.TagStringListCheck(s, ref PlayerConditionIds) },

                {"SoloMission", (s, o) => TagParse.TagBoolCheck(s, ref SoloMission) },
                {"SharedMissionPlayerRange", (s, o) => TagParse.TagDoubleCheck(s, ref SharedMissionPlayerRange) },

                {"InstanceEventGroupId", (s, o) => TagParse.TagStringCheck(s, ref InstanceEventGroupId) },
                {"Exclusive", (s, o) => TagParse.TagBoolCheck(s, ref Exclusive) },
                {"PreventAbandon", (s, o) => TagParse.TagBoolCheck(s, ref PreventAbandon) },
                {"CustomApiMapping", (s, o) => TagParse.TagStringListCheck(s, ref CustomApiMapping) },
                {"ActivateBooleanNameOnSucces", (s, o) => TagParse.TagStringCheck(s, ref ActivateBooleanNameOnSucces) },
            };
        }

        public void InitTags(string customData)
        {
            if (string.IsNullOrWhiteSpace(customData) == false)
            {
                var descSplit = customData.Split('\n');
                foreach (var tag in descSplit)
                    EditValue(tag);
            }
        }

        public void EditValue(string receivedValue)
        {
            var processedTag = TagParse.ProcessTag(receivedValue);

            if (processedTag.Length < 2)
                return;

            Action<string, object> referenceMethod = null;

            if (!EditorReference.TryGetValue(processedTag[0], out referenceMethod))
                //TODO: Notes About Value Not Found
                return;

            referenceMethod?.Invoke(receivedValue, null);
        }
    }
}

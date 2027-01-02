using System;
using System.Collections.Generic;
using ModularEncountersSystems.Helpers;
using ModularEncountersSystems.API;
using Sandbox.Definitions;
using Sandbox.Game;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using VRage.Game.ModAPI;
using VRage.Game;
using VRage.Game.Components;
using VRage.Utils;
using ModularEncountersSystems.Behavior.Subsystems.Trigger;
using ModularEncountersSystems.Spawning;
using VRageMath;
using ModularEncountersSystems.Entities;
using System.Linq;

namespace ModularEncountersSystems.Events.Condition
{
    public enum ThreatScoreTypeEnum
    {
        Player = 0,
        PlayerLocation = 1,
        Location = 2
    }

    //Noting to safe? This is techniqually all "references"
    public class EventCondition
    {

        public string ProfileSubtypeId;
        public bool UseFailCondition;
        public bool CheckTrueBooleans;
        public List<string> TrueBooleans;
        public bool AllowAnyTrueBoolean;
        public bool CheckFalseBooleans;
        public List<string> FalseBooleans;
        public bool AllowAnyFalseBoolean;

        public bool CheckCustomCounters;
        public List<string> CustomCounters;
        public List<int> CustomCountersTargets;
        public List<CounterCompareEnum> CounterCompareTypes;



        //Player Stuff

        public bool OverridePlayerConditionPosition;
        public Vector3D OverridePosition;

        public bool AddPlayerConditionPlayerTags;
        public List<string> AddIncludedPlayerTags;
        public List<string> AddExcludedPlayerTag;


        public bool CheckPlayerNear;
        public Vector3D PlayerNearCoords;
        public string PlayerNearCoordsVariable;
        public int PlayerNearDistanceFromCoords;
        public int PlayerNearMinDistanceFromCoords;
        public string PlayerNearDistanceFromCoordsCounter;
        public string PlayerNearMinDistanceFromCoordsCounter;

        public bool CheckPlayerCondition;
        public List<string> PlayerConditionIds;

        public bool CheckThreatScore;
        public int ThreatScoreAmount;
        public int ThreatScoreDistance;
        public Vector3D ThreatScoreVector3;
        public int ThreatScoreDistanceFromVector3;
        public ThreatScoreTypeEnum ThreatScoreType;
        public GridConfigurationEnum ThreatScoreGridConfiguration;

        //Not in use
        public bool CheckMainEventDaysPassed;
        public int DaysPassed;

        public bool UseAnyPassingCondition;

        public bool CheckOnSession;
        public bool OnSessionActivated;

        public bool CheckNpcGridInWorld;
        public string CheckNpcGridInWorldByName;

        public Dictionary<string, Action<string, object>> EditorReference;

        public EventCondition()
        {
            ProfileSubtypeId = "";
            UseFailCondition = false;
            CheckTrueBooleans = false;
            TrueBooleans = new List<string>();
            AllowAnyTrueBoolean = false;
            CheckFalseBooleans = false;
            FalseBooleans = new List<string>();
            AllowAnyFalseBoolean = false;
            CheckMainEventDaysPassed = false;
            DaysPassed = 1;
            UseAnyPassingCondition = false;

            CheckCustomCounters = false;
            CustomCounters = new List<string>();
            CustomCountersTargets = new List<int>();
            CounterCompareTypes = new List<CounterCompareEnum>();


            OverridePlayerConditionPosition = false;
            OverridePosition = new Vector3D(0, 0, 0);

            AddPlayerConditionPlayerTags = false;
            AddIncludedPlayerTags = new List<string>();
            AddExcludedPlayerTag = new List<string>();


            CheckPlayerNear = false;
            PlayerNearDistanceFromCoords = 1000;
            PlayerNearMinDistanceFromCoords = 0;
            PlayerNearCoords = new Vector3D();
            PlayerNearCoordsVariable = "";
            PlayerNearDistanceFromCoordsCounter = "";
            PlayerNearMinDistanceFromCoordsCounter = "";


            CheckPlayerCondition = false;
            PlayerConditionIds = new List<string>();

            CheckThreatScore = false;
            ThreatScoreAmount = 1000;
            ThreatScoreDistance = 5000;
            ThreatScoreVector3 = new Vector3D(0, 0, 0);
            ThreatScoreDistanceFromVector3 = 50000;
            ThreatScoreType = ThreatScoreTypeEnum.Player;
            ThreatScoreGridConfiguration = GridConfigurationEnum.All;

            CheckOnSession = false;
            OnSessionActivated = false;

            CheckNpcGridInWorld = false;
            CheckNpcGridInWorldByName = "";


            EditorReference = new Dictionary<string, Action<string, object>>
            {
                {"CheckTrueBooleans", (s, o) => TagParse.TagBoolCheck(s, ref CheckTrueBooleans) },
                {"UseFailCondition", (s, o) => TagParse.TagBoolCheck(s, ref UseFailCondition) },
                {"TrueBooleans", (s, o) => TagParse.TagStringListCheck(s, ref TrueBooleans) },
                {"AllowAnyTrueBoolean", (s, o) => TagParse.TagBoolCheck(s, ref AllowAnyTrueBoolean) },
                {"CheckFalseBooleans", (s, o) => TagParse.TagBoolCheck(s, ref CheckFalseBooleans) },
                {"FalseBooleans", (s, o) => TagParse.TagStringListCheck(s, ref FalseBooleans) },
                {"CheckMainEventDaysPassed", (s, o) => TagParse.TagBoolCheck(s, ref CheckMainEventDaysPassed) },
                {"AllowAnyFalseBoolean", (s, o) => TagParse.TagBoolCheck(s, ref AllowAnyFalseBoolean) },
                {"DaysPassed", (s, o) => TagParse.TagIntCheck(s, ref DaysPassed) },
                {"UseAnyPassingCondition", (s, o) => TagParse.TagBoolCheck(s, ref UseAnyPassingCondition) },
                {"CheckCustomCounters", (s, o) => TagParse.TagBoolCheck(s, ref CheckCustomCounters) },
                {"CustomCounters", (s, o) => TagParse.TagStringListCheck(s, ref CustomCounters) },
                {"CustomCountersTargets", (s, o) => TagParse.TagIntListCheck(s, ref CustomCountersTargets) },
                {"CounterCompareTypes", (s, o) => TagParse.TagCounterCompareEnumCheck(s, ref CounterCompareTypes) },
                {"OverridePlayerConditionPosition", (s, o) => TagParse.TagBoolCheck(s, ref OverridePlayerConditionPosition) },
                {"OverridePosition", (s, o) => TagParse.TagVector3DCheck(s, ref OverridePosition) },
                {"AddPlayerConditionPlayerTags", (s, o) => TagParse.TagBoolCheck(s, ref AddPlayerConditionPlayerTags) },
                {"AddIncludedPlayerTags", (s, o) => TagParse.TagStringListCheck(s, ref AddIncludedPlayerTags) },
                {"AddExcludedPlayerTag", (s, o) => TagParse.TagStringListCheck(s, ref AddExcludedPlayerTag) },
                {"CheckPlayerNear", (s, o) => TagParse.TagBoolCheck(s, ref CheckPlayerNear) },
                {"PlayerNearCoords", (s, o) => TagParse.TagVector3DCheck(s, ref PlayerNearCoords) },
                {"PlayerNearCoordsVariable", (s, o) => TagParse.TagStringCheck(s, ref PlayerNearCoordsVariable) },
                {"PlayerNearDistanceFromCoords", (s, o) => TagParse.TagIntCheck(s, ref PlayerNearDistanceFromCoords) },
                {"PlayerNearMinDistanceFromCoords", (s, o) => TagParse.TagIntCheck(s, ref PlayerNearMinDistanceFromCoords) },
                {"PlayerNearDistanceFromCoordsCounter", (s, o) => TagParse.TagStringCheck(s, ref PlayerNearDistanceFromCoordsCounter) },
                {"PlayerNearMinDistanceFromCoordsCounter", (s, o) => TagParse.TagStringCheck(s, ref PlayerNearMinDistanceFromCoordsCounter) },
                {"CheckPlayerCondition", (s, o) => TagParse.TagBoolCheck(s, ref CheckPlayerCondition) },
                {"PlayerConditionIds", (s, o) => TagParse.TagStringListCheck(s, ref PlayerConditionIds) },
                {"CheckThreatScore", (s, o) => TagParse.TagBoolCheck(s, ref CheckThreatScore) },
                {"ThreatScoreAmount", (s, o) => TagParse.TagIntCheck(s, ref ThreatScoreAmount) },
                {"ThreatScoreDistance", (s, o) => TagParse.TagIntCheck(s, ref ThreatScoreDistance) },
                {"ThreatScoreCoords", (s, o) => TagParse.TagVector3DCheck(s, ref ThreatScoreVector3) },
                {"ThreatScoreDistanceFromCoords", (s, o) => TagParse.TagIntCheck(s, ref ThreatScoreDistanceFromVector3) },
                {"ThreatScoreType", (s, o) => TagParse.TagThreatScoreTypeEnumCheck(s, ref ThreatScoreType) },
                {"ThreatScoreGridConfiguration", (s, o) => TagParse.TagGridConfigurationCheck(s, ref ThreatScoreGridConfiguration) },
                {"CheckOnSession", (s, o) => TagParse.TagBoolCheck(s, ref CheckOnSession) },
                {"CheckNpcGridInWorld", (s, o) => TagParse.TagBoolCheck(s, ref CheckNpcGridInWorld) },
                {"CheckNpcGridInWorldByName", (s, o) => TagParse.TagStringCheck(s, ref CheckNpcGridInWorldByName) },


            };

        }

        public void InitTags(string data)
        {
            if (string.IsNullOrWhiteSpace(data) == false)
            {

                var descSplit = data.Split('\n');

                foreach (var tag in descSplit)
                {

                    EditValue(tag);

                }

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




        public static bool AreConditionsMet(bool anyPassingConditionEventProfile, List<EventCondition> profiles, out int index)
        {
            int usedProfileConditions = 0;
            int satisfieddProfileConditions = 0;
            index = -1;
            //Holdings check
            for (int i = 0; i < profiles.Count; i++)
            {
                usedProfileConditions++;
                if (IsConditionMet(profiles[i]))
                {
                    satisfieddProfileConditions++;
                    index = i;
                }

            }

            return anyPassingConditionEventProfile ? satisfieddProfileConditions >= 1 : usedProfileConditions == satisfieddProfileConditions;

        }


        public static bool AreConditionsMet(bool anyPassingConditionEventProfile, List<EventCondition> profiles)
        {
            if (profiles.Count <= 0)
                return true;


            int usedProfileConditions = 0;
            int satisfieddProfileConditions = 0;
            //Holdings check
            for (int i = 0; i < profiles.Count; i++)
            {
                usedProfileConditions++;
                if (IsConditionMet(profiles[i]))
                    satisfieddProfileConditions++;
            }




            return anyPassingConditionEventProfile ? satisfieddProfileConditions >= 1 : usedProfileConditions == satisfieddProfileConditions;

        }







        public static bool IsConditionMet(EventCondition Profile)
        {
            int usedConditions = 0;
            int satisfiedConditions = 0;

            //EventControllerActive


            //Bool
            if (Profile.CheckTrueBooleans == true)
            {
                usedConditions++;
                bool failedCheck = false;

                for (int i = 0; i < Profile.TrueBooleans.Count; i++)
                {

                    var boolName = Profile.TrueBooleans[i];

                    try
                    {

                        bool output = false;
                        var result = MyAPIGateway.Utilities.GetVariable(boolName, out output);

                        if (!result || !output)
                        {

                            //BehaviorLogger.Write(ProfileSubtypeId + ":  Boolean False: " + boolName, BehaviorDebugEnum.Condition);
                            failedCheck = true;
                            continue;

                        }
                        else if (Profile.AllowAnyTrueBoolean)
                        {
                            failedCheck = false;
                            break;

                        }

                    }
                    catch (Exception e)
                    {

                        //BehaviorLogger.Write("Exception: ", BehaviorDebugEnum.Condition);
                        //BehaviorLogger.Write(e.ToString(), BehaviorDebugEnum.Condition);

                    }

                }

                if (!failedCheck)
                    satisfiedConditions++;

            }




            //Bool False
            if (Profile.CheckFalseBooleans == true)
            {
                usedConditions++;
                bool failedCheck = false;

                for (int i = 0; i < Profile.FalseBooleans.Count; i++)
                {

                    var boolName = Profile.FalseBooleans[i];

                    try
                    {

                        bool output = false;
                        var result = MyAPIGateway.Utilities.GetVariable(boolName, out output);

                        if (output)
                        {
                            //BehaviorLogger.Write(ProfileSubtypeId + ":  Boolean False: " + boolName, BehaviorDebugEnum.Condition);
                            failedCheck = true;
                            continue;

                        }
                        else if (Profile.AllowAnyFalseBoolean)
                        {
                            failedCheck = false;
                            break;

                        }

                    }
                    catch (Exception e)
                    {

                        //BehaviorLogger.Write("Exception: ", BehaviorDebugEnum.Condition);
                        //BehaviorLogger.Write(e.ToString(), BehaviorDebugEnum.Condition);

                    }

                }

                if (!failedCheck)
                    satisfiedConditions++;
            }

            if (Profile.CheckCustomCounters == true)
            {
                usedConditions++;
                bool Satisfied = true;

                if (Profile.CustomCounters.Count == Profile.CustomCountersTargets.Count)
                {

                    for (int i = 0; i < Profile.CustomCounters.Count; i++)
                    {

                        try
                        {

                            int counter = 0;
                            var result = MyAPIGateway.Utilities.GetVariable(Profile.CustomCounters[i], out counter);



                            var compareType = CounterCompareEnum.GreaterOrEqual;

                            if (i <= Profile.CounterCompareTypes.Count - 1)
                                compareType = Profile.CounterCompareTypes[i];

                            bool counterResult = false;

                            if (compareType == CounterCompareEnum.GreaterOrEqual)
                                counterResult = (counter >= Profile.CustomCountersTargets[i]);

                            if (compareType == CounterCompareEnum.Greater)
                                counterResult = (counter > Profile.CustomCountersTargets[i]);

                            if (compareType == CounterCompareEnum.Equal)
                                counterResult = (counter == Profile.CustomCountersTargets[i]);

                            if (compareType == CounterCompareEnum.NotEqual)
                                counterResult = (counter != Profile.CustomCountersTargets[i]);

                            if (compareType == CounterCompareEnum.Less)
                                counterResult = (counter < Profile.CustomCountersTargets[i]);

                            if (compareType == CounterCompareEnum.LessOrEqual)
                                counterResult = (counter <= Profile.CustomCountersTargets[i]);

                            if (!result || !counterResult)
                            {
                                //BehaviorLogger.Write(ProfileSubtypeId + ":  Counter Amount Condition Not Satisfied: " + ConditionReference.CustomCounters[i], BehaviorDebugEnum.Condition);
                                Satisfied = false;

                            }
                        }
                        catch (Exception e)
                        {
                            Satisfied = false;
                            //BehaviorLogger.Write("Exception: ", BehaviorDebugEnum.Condition);
                            //BehaviorLogger.Write(e.ToString(), BehaviorDebugEnum.Condition);
                        }
                    }

                }
                else
                {
                    //BehaviorLogger.Write(ProfileSubtypeId + ":  Counter Names and Targets List Counts Don't Match. Check Your Condition Profile", BehaviorDebugEnum.Condition);
                    Satisfied = false;
                }



                if (Satisfied)
                    satisfiedConditions++;
            }


            if (Profile.CheckPlayerNear)
            {
                usedConditions++;

                List<PlayerEntity> ListOfPlayersInRange = null;
                List<long> ListOfPlayerIds = new List<long>();

                var playerNearCoords = Profile.PlayerNearCoords;
                Vector3D outputPlayerNearCoords;
                if (MyAPIGateway.Utilities.GetVariable(Profile.PlayerNearCoordsVariable.Replace("{", "").Replace("}", ""), out outputPlayerNearCoords))
                    playerNearCoords = outputPlayerNearCoords;

                var playerNearDistance = Profile.PlayerNearDistanceFromCoords;
                int outputPlayerNear;
                if (Profile.PlayerNearDistanceFromCoordsCounter.Contains("{") && Profile.PlayerNearDistanceFromCoordsCounter.Contains("}"))
                {
                    if (MyAPIGateway.Utilities.GetVariable(Profile.PlayerNearDistanceFromCoordsCounter.Replace("{", "").Replace("}", ""), out outputPlayerNear))
                        playerNearDistance = outputPlayerNear;
                }
                else
                {
                    // If the value has already been replaced by ReplaceKeys/ReplaceValues
                    if (int.TryParse(Profile.PlayerNearDistanceFromCoordsCounter, out outputPlayerNear))
                        playerNearDistance = outputPlayerNear;
                }

                var playerNearMinDistance = Profile.PlayerNearMinDistanceFromCoords;
                int outputPlayerNearMin;
                if (Profile.PlayerNearMinDistanceFromCoordsCounter.Contains("{") && Profile.PlayerNearMinDistanceFromCoordsCounter.Contains("}"))
                {
                    if (MyAPIGateway.Utilities.GetVariable(Profile.PlayerNearMinDistanceFromCoordsCounter.Replace("{", "").Replace("}", ""), out outputPlayerNearMin))
                        playerNearMinDistance = outputPlayerNearMin;
                }
                else
                {
                    // If the value has already been replaced by ReplaceKeys/ReplaceValues
                    if (int.TryParse(Profile.PlayerNearMinDistanceFromCoordsCounter, out outputPlayerNearMin))
                        playerNearMinDistance = outputPlayerNearMin;
                }

                ListOfPlayersInRange = TargetHelper.GetPlayersWithinRange(playerNearCoords, playerNearMinDistance, playerNearDistance);

                if (Profile.AddPlayerConditionPlayerTags)
                    ListOfPlayersInRange.RemoveAll(x => !Profile.AddIncludedPlayerTags.All(tag => x.ProgressionData.Tags.Contains(tag)));

                if (ListOfPlayersInRange.Count > 0)
                    satisfiedConditions++;
            }

            if (Profile.CheckPlayerCondition)
            {
                usedConditions++;
                foreach (var player in PlayerManager.Players)
                {
                    if (PlayerCondition.ArePlayerConditionsMet(Profile.PlayerConditionIds, player.Player.IdentityId, Profile.OverridePlayerConditionPosition, Profile.OverridePosition, Profile.AddPlayerConditionPlayerTags, Profile.AddIncludedPlayerTags, Profile.AddExcludedPlayerTag))
                    {
                        satisfiedConditions++;
                        break;
                    }
                }
            }




            if (Profile.CheckThreatScore)
            {
                usedConditions++;

                var comparetype = Profile.ThreatScoreType;
                if (comparetype == ThreatScoreTypeEnum.Location)
                {
                    if (SpawnConditions.GetThreatLevel(Profile.ThreatScoreDistance, false, Profile.ThreatScoreVector3, Profile.ThreatScoreGridConfiguration) >= Profile.ThreatScoreAmount)
                    {
                        satisfiedConditions++;
                    }
                }
                else
                {
                    var playerList = new List<PlayerEntity>();

                    if (comparetype == ThreatScoreTypeEnum.Player)
                        playerList = PlayerManager.Players.ToList();

                    else if (comparetype == ThreatScoreTypeEnum.PlayerLocation)
                        PlayerManager.GetPlayersWithinDistance(Profile.ThreatScoreVector3, Profile.ThreatScoreDistanceFromVector3, out playerList);

                    foreach (var player in playerList)
                    {
                        if (SpawnConditions.GetThreatLevel(Profile.ThreatScoreDistance, false, player.Player.GetPosition(), Profile.ThreatScoreGridConfiguration, playerIdentityId: player.Player.IdentityId) >= Profile.ThreatScoreAmount)
                        {
                            satisfiedConditions++;
                            break;
                        }
                    }
                }
            }

            if (Profile.CheckOnSession)
            {
                usedConditions++;

                if (!Profile.OnSessionActivated)
                {
                    Profile.OnSessionActivated = true;
                    satisfiedConditions++;
                }
            }

            if (Profile.CheckNpcGridInWorld)
            {
                usedConditions++;

                foreach (var grid in GridManager.Grids)
                {
                    if (grid.Npc != null && grid.GridName == Profile.CheckNpcGridInWorldByName)
                    {
                        satisfiedConditions++;
                        break;
                    }
                }
            }




            //Date thingy

            /*
            if (Profile.CheckMainEventDaysPassed)
            {
                usedConditions++;

                if (eventController == null)
                    return false;

                var BeginTime = eventController.StartDate;

                var GameDateTime = Time.GetRealIngameTime();

                float SunRotationIntervalSeconds = MyAPIGateway.Session.SessionSettings.SunRotationIntervalMinutes * 60;

                float DaysElipsedRaw = (float)((GameDateTime - BeginTime).TotalSeconds / SunRotationIntervalSeconds);


                if (DaysElipsedRaw > Profile.DaysPassed)
                    satisfiedConditions++;

            }
            */

            //bool result = (Planet != null) ? Planet.IsInGravity() : false;
            //bool result = Planet.InGravity();

            //Vector3D coords = player?.Character?.PositionComp?.WorldAABB.Center ?? Vector3D.Zero;

            if (Profile.UseFailCondition)
            {
                if (usedConditions != satisfiedConditions)
                    return true;
                return false;
            }
            return Profile.UseAnyPassingCondition ? satisfiedConditions >= 1 : usedConditions == satisfiedConditions;

        }

    }

}

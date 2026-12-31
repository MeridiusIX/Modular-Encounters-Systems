using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.World;
using Sandbox.ModAPI;
using VRageMath;
using System;
using ModularEncountersSystems.Behavior.Subsystems.AutoPilot;

namespace ModularEncountersSystems.Helpers
{
    public static class TextVariableHelper
    {
        private static readonly Random _random = new Random();
        public static string ProcessTextVariables(string input, NpcData npc = null)
        {
            if (input == null)
                return null;

            string marker = "";
            int counter = 0;
            string output = input;
            var variables = ExtractVariablesFromString(input);

            marker = "{Pattern.";
            foreach (var variable in variables)
                if (output.Contains(marker + variable + "}"))
                    ProfileManager.GetTextComponentCollection(variable);

            if (output.Contains(marker))
            {
                lock (ProfileManager.TextComponentCollections)
                {
                    foreach (KeyValuePair<string, TextComponentCollection> col in ProfileManager.TextComponentCollections)
                    {
                        counter = 0;
                        while (counter < 100 && output.Contains(marker + col.Key + "}"))
                        {
                            counter++;

                            string keyword = col.Value.SelectRandomTextComponent();
                            output = ReplaceFirstOccurence(output, marker + col.Key + "}", keyword);

                            if (keyword.EndsWith("s") && output.Contains(keyword + "'s"))
                                output = ReplaceFirstOccurence(output, keyword + "'s", keyword + "'");
                        }
                    }
                }
            }

            if (npc != null)
            {
                marker = "{NPC.";
                if (output.Contains(marker))
                {
                    Dictionary<string, string> builtIn = new Dictionary<string, string>
                    {
                        {"SpawnGroupName", npc?.SpawnGroupName},
                        {"SpawnGroupNameTruncated", npc?.SpawnGroupName?.Replace("_SpawnGroup", "")},
                        {"Faction", npc?.InitialFaction},
                        {"EventInstanceId", npc?.EventInstanceId.ToString()},
                        {"CustomVariablesName", npc?.CustomVariablesName},
                        {"Position", "{" + npc?.Grid?.Behavior?.RemoteControl?.GetPosition().ToString() + "}"},
                    };

                    foreach (KeyValuePair<string, string> bi in builtIn)
                    {
                        if (bi.Value == null)
                            continue;

                        counter = 0;
                        while (counter < 100 && output.Contains(marker + bi.Key + "}"))
                        {
                            counter++;

                            string keyword = bi.Value;
                            output = ReplaceFirstOccurence(output, marker + bi.Key + "}", keyword);

                            if (keyword.EndsWith("s") && output.Contains(keyword + "'s"))
                                output = ReplaceFirstOccurence(output, keyword + "'s", keyword + "'");
                        }
                    }
                }

                marker = "{RouteNav.";
                if (output.Contains(marker) && npc.Grid?.Behavior != null)
                {
                    var state = npc.Grid.Behavior.AutoPilot.State;
                    var data = npc.Grid.Behavior.AutoPilot.Data;
                    var conditions = new PathManager.TravelConditions()
                    {
                        CanNavigateFlyingRoutes = state.CanNavigateFlyingRoutesOverride.Active ? state.CanNavigateFlyingRoutesOverride.Value : data.CanNavigateFlyingRoutes,
                        RequiredTags = state.RequiredRouteNavigationTagsOverride.Active ? state.RequiredRouteNavigationTagsOverride.Value : data.RequiredTags,
                        ExcludedTags = state.ExcludedRouteNavigationTagsOverride.Active ? state.ExcludedRouteNavigationTagsOverride.Value : data.ExcludedTags,
                    };

                    string destinationNodeId = !string.IsNullOrWhiteSpace(state.DestinationNodeIdOverride) ? state.DestinationNodeIdOverride : npc.DestinationNodeId;
                    string nextDestinationNodeId = !string.IsNullOrWhiteSpace(state.NextDestinationNodeIdOverride) ? state.NextDestinationNodeIdOverride : npc.NextDestinationNodeId;
                    var randomNodes = NodeManager.GetNodesWithConditions(conditions).Where(n => n.NodeId != npc.SpawnNodeId && n.NodeId != destinationNodeId && n.NodeId != nextDestinationNodeId).ToList();

                    Dictionary<string, string> routeNav = new Dictionary<string, string>
                    {
                        {"ClosestNodeId", NodeManager.GetClosestNode(npc.Grid.Behavior.RemoteControl.GetPosition(), conditions)?.NodeId},
                        {"RandomNodeId", randomNodes.Count > 0 ? randomNodes[_random.Next(randomNodes.Count)].NodeId : null},
                        {"DestinationNodeId", NodeManager.GetNode(destinationNodeId)?.NodeId},
                        {"NextDestinationNodeId", NodeManager.GetNode(nextDestinationNodeId)?.NodeId},
                    };

                    foreach (KeyValuePair<string, string> rn in routeNav)
                    {
                        if (rn.Value == null)
                            continue;

                        counter = 0;
                        while (counter < 100 && output.Contains(marker + rn.Key + "}"))
                        {
                            counter++;

                            string keyword = rn.Value;
                            output = ReplaceFirstOccurence(output, marker + rn.Key + "}", keyword);

                            if (keyword.EndsWith("s") && output.Contains(keyword + "'s"))
                                output = ReplaceFirstOccurence(output, keyword + "'s", keyword + "'");
                        }
                    }
                }

                marker = "{CustomString.";
                if (output.Contains(marker))
                {
                    foreach (KeyValuePair<string, string> cs in npc.CustomStrings)
                    {
                        if (cs.Value == null)
                            continue;

                        counter = 0;
                        while (counter < 100 && output.Contains(marker + cs.Key + "}"))
                        {
                            counter++;

                            string keyword = cs.Value;
                            output = ReplaceFirstOccurence(output, marker + cs.Key + "}", keyword);

                            if (keyword.EndsWith("s") && output.Contains(keyword + "'s"))
                                output = ReplaceFirstOccurence(output, keyword + "'s", keyword + "'");
                        }
                    }
                }

                marker = "{CustomCounterVariable.";
                if (output.Contains(marker))
                {
                    foreach (KeyValuePair<string, int> ccv in npc.CustomCountersVariables)
                    {
                        counter = 0;
                        while (counter < 100 && output.Contains(marker + ccv.Key + "}"))
                        {
                            counter++;
                            output = ReplaceFirstOccurence(output, marker + ccv.Key + "}", ccv.Value.ToString());
                        }
                    }
                }

                marker = "{CustomVector3D.";
                if (output.Contains(marker))
                {
                    foreach (KeyValuePair<string, Vector3D> cv3d in npc.CustomVector3Ds)
                    {
                        if (cv3d.Value == null)
                            continue;

                        counter = 0;
                        while (counter < 100 && output.Contains(marker + cv3d.Key + "}"))
                        {
                            counter++;
                            output = ReplaceFirstOccurence(output, marker + cv3d.Key + "}", "{" + cv3d.Value.ToString() + "}");
                        }
                    }
                }
            }

            marker = "{SandboxVariable.";
            if (output.Contains(marker))
            {
                foreach (KeyValuePair<string, object> svar in MyAPIUtilities.Static.Variables)
                {
                    if (svar.Value == null)
                        continue;

                    counter = 0;
                    while (counter < 100 && output.Contains(marker + svar.Key + "}"))
                    {
                        counter++;

                        string keyword;
                        if (svar.Value is Vector3D)
                            keyword = "{" + svar.Value.ToString() + "}";
                        else
                            keyword = svar.Value.ToString();

                        output = ReplaceFirstOccurence(output, marker + svar.Key + "}", keyword);

                        if (keyword.EndsWith("s") && output.Contains(keyword + "'s"))
                            output = ReplaceFirstOccurence(output, keyword + "'s", keyword + "'");
                    }
                }
            }

            return output;
        }

        public static List<string> ExtractVariablesFromString(string input)
        {
            List<string> variables = new List<string>();

            variables = Regex.Matches(input, @"\{[^{}.]*\.([^{}]+)\}")
                .Cast<Match>()
                .Select(m => m.Groups[1].Value)
                .ToList();

            return variables;
        }

        public static string ReplaceFirstOccurence(string input, string wordToReplace, string replaceWith)
        {
            // Safety to prevent infinite recursion in case the value of a variable is its own variablename.
            if (wordToReplace == replaceWith)
                replaceWith = replaceWith.Replace("{", "").Replace("}", "");

            int idx = input.IndexOf(wordToReplace, StringComparison.OrdinalIgnoreCase);

            if (idx < 0)
                return input;

            return input.Substring(0, idx) + replaceWith + input.Substring(idx + wordToReplace.Length);
        }
    }
}
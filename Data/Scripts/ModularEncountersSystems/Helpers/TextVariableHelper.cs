using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Linq;
using ModularEncountersSystems.Files;
using ModularEncountersSystems.World;
using Sandbox.ModAPI;
using VRageMath;
using System;

namespace ModularEncountersSystems.Helpers
{
    public static class TextVariableHelper
    {
        public static string ProcessTextVariables(string input, NpcData npc = null)
        {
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
                Dictionary<string, string> builtIn = new Dictionary<string, string>
                {
                    {"SpawnGroupName", npc?.SpawnGroupName},
                    {"SpawnGroupNameTruncated", npc?.SpawnGroupName?.Replace("_SpawnGroup", "")},
                    {"Faction", npc?.InitialFaction},
                    {"EventInstanceId", npc?.EventInstanceId.ToString()},
                    {"CustomVariablesName", npc?.CustomVariablesName},
                    {"Position", "{" + npc?.Grid?.Behavior?.RemoteControl?.GetPosition().ToString() + "}"},
                };

                marker = "{NPC.";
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
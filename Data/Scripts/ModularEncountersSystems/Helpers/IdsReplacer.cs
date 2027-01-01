using ModularEncountersSystems.Logging;
using ModularEncountersSystems.World;
using Sandbox.Game.Entities;
using Sandbox.ModAPI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using VRage.Game;
using VRage.Game.ModAPI;
using VRage.Utils;
using VRageMath;

namespace ModularEncountersSystems.Helpers
{

    public class IdsReplacer
    {

        public static string ReplaceId(NpcData npcData, string tag, Vector3D remotecontrolposition = new Vector3D())
        {
            // Use new system is markers are present.
            if (tag.Contains("{Pattern.") ||
                tag.Contains("{NPC.") ||
                tag.Contains("{RouteNav.") ||
                tag.Contains("{CustomString.") ||
                tag.Contains("{CustomCounterVariable.") ||
                tag.Contains("{CustomVector3D.") ||
                tag.Contains("{SandboxVariable."))
                return TextVariableHelper.ProcessTextVariables(tag, npcData);

            if (npcData != null) {

                var SpawnGroupName = npcData.SpawnGroupName;
                var Faction = npcData.InitialFaction;
                var EventInstanceId = npcData.EventInstanceId.ToString();
                var CustomVariablesName = npcData.CustomVariablesName;
                var CustomStrings = npcData.CustomStrings;
                var CustomCounters = npcData.CustomCountersVariables;

                string stringVector = "{" + "X:"+ remotecontrolposition.X.ToString() + " Y:" + remotecontrolposition.Y.ToString()+ " Z:" + remotecontrolposition.Z.ToString() + "}";


                if (tag.Contains("{SpawnGroupName}") && SpawnGroupName != null)
                {
                    tag = tag.Replace("{SpawnGroupName}", SpawnGroupName);
                }

                if (tag.Contains("{SpawnGroupNameTruncated}") && SpawnGroupName != null)
                {
                    tag = tag.Replace("{SpawnGroupNameTruncated}", SpawnGroupName.Replace("_SpawnGroup", ""));
                }

                if (tag.Contains("{Faction}") && Faction != null)
                {
                    tag = tag.Replace("{Faction}", Faction);
                }

                if (tag.Contains("{EventInstance}") && EventInstanceId != null)
                {
                    tag = tag.Replace("{EventInstance}", EventInstanceId);
                }

                if (tag.Contains("{CustomVariablesName}") && CustomVariablesName != null)
                {
                    tag = tag.Replace("{CustomVariablesName}", CustomVariablesName);
                }

                if (tag.Contains("{Position}") && !string.IsNullOrWhiteSpace(stringVector))
                {
                    tag = tag.Replace("{Position}", stringVector);
                }

                foreach (var customString in CustomStrings)
                {
                    if (tag.Contains("{" + customString.Key + "}"))
                    {
                        tag = tag.Replace("{" + customString.Key + "}", customString.Value);
                    }
                }

                foreach (var customCounter in CustomCounters)
                {
                    if (tag.Contains("{" + customCounter.Key + "}"))
                    {
                        tag = tag.Replace("{" + customCounter.Key + "}", customCounter.Value.ToString());
                    }
                }

                foreach (var sandboxVar in MyAPIUtilities.Static.Variables)
                {
                    if (tag.Contains("{" + sandboxVar.Key + "}"))
                    {
                        tag = tag.Replace("{" + sandboxVar.Key + "}", sandboxVar.Value.ToString());
                    }
                }

                return tag;

            }

            else
            {

                foreach (var sandboxVar in MyAPIUtilities.Static.Variables)
                {
                    if (tag.Contains("{" + sandboxVar.Key + "}"))
                    {
                        tag = tag.Replace("{" + sandboxVar.Key + "}", sandboxVar.Value.ToString());
                    }
                }

                return tag;

            }
        }


        public static List<string> ReplaceIds(NpcData npcData, List<string> tags, Vector3D remotecontrolposition = new Vector3D())
        {
            if (npcData == null)
                return tags;

            if (tags.Count < 1)
                return tags;


            List<string> new_tags = new List<string>();

            foreach (var tag in tags)
            {
                var tagnew = ReplaceId(npcData, tag, remotecontrolposition);
                new_tags.Add(tagnew);
            }


            return new_tags;
        }




        public static string ReplaceText(string text, List<string> replaceKeys, List<string> replaceValues)
        {
            if (string.IsNullOrEmpty(text))
                return text;


            if (replaceKeys.Count != replaceValues.Count)
            {
                MyAPIGateway.Utilities.ShowMessage("MES", $"Big error");

                var clipboardText =
                    $"{text} \n \n" +
                    $"replaceKeys ({replaceKeys.Count}): {string.Join(", ", replaceKeys)}\n" +
                    $"replaceValues ({replaceValues.Count}): {string.Join(", ", replaceValues)}";

                VRage.Utils.MyClipboardHelper.SetClipboard(clipboardText);

                return text;
            }

            for (int i = 0; i < replaceKeys.Count; i++)
            {
                text = text.Replace(replaceKeys[i], replaceValues[i]);
            }

            return text;

        }





    }

}

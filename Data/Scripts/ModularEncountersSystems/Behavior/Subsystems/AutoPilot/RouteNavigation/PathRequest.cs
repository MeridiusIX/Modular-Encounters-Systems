using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using static ModularEncountersSystems.Behavior.Subsystems.AutoPilot.PathManager;

namespace ModularEncountersSystems.Behavior.Subsystems.AutoPilot
{
    public class PathRequest
    {
        public Node Destination;
        public TravelConditions Conditions;

        public string GetCacheKey()
        {
            var required = NormalizeTags(Conditions.RequiredTags);
            var excluded = NormalizeTags(Conditions.ExcludedTags);

            StringBuilder builder = new StringBuilder();

            builder.Append($"D:{Destination.NodeId}");

            builder.Append(Conditions.CanNavigateFlyingRoutes ? "|CNFR:1" : "|CNFR:0");

            builder.Append("|R:");
            AppendTags(builder, required);

            builder.Append("|E:");
            AppendTags(builder, excluded);

            return builder.ToString();
        }

        private static List<string> NormalizeTags(List<string> tags)
        {
            if (tags == null)
                return new List<string>();

            return tags
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static void AppendTags(StringBuilder builder, List<string> tags)
        {
            foreach (var tag in tags)
            {
                builder.Append(tag.Length);
                builder.Append(":");
                builder.Append(tag);
                builder.Append(";");
            }
        }
    }
}
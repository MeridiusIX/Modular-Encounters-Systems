using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace ModularEncountersSystems.Behavior
{
    public class PathRequest
    {
        public Node Destination;

        public List<string> RequiredTags = new List<string>();
        public List<string> ExcludedTags = new List<string>();

        public bool CanFly;

        public string GetCacheKey()
        {
            var required = NormalizeTags(RequiredTags);
            var excluded = NormalizeTags(ExcludedTags);

            StringBuilder builder = new StringBuilder();

            builder.Append(CanFly ? "1" : "0");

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

        private static void AppendTags(
            StringBuilder builder,
            List<string> tags)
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
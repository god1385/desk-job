using System.Collections.Generic;
using System.Text;
using Desk.Core.Stats;

namespace Desk.Core.Conflict
{
    public static class StatConsequenceFormatter
    {
        public static string Format(IReadOnlyList<StatDelta> consequences)
        {
            if (consequences.Count == 0)
                return "Без эффекта";

            var builder = new StringBuilder();
            for (var i = 0; i < consequences.Count; i++)
            {
                if (i > 0)
                    builder.Append(", ");

                var delta = consequences[i];
                var sign = delta.Value > 0 ? "+" : string.Empty;
                builder.Append(FormatTarget(delta.Target));
                builder.Append(' ');
                builder.Append(sign);
                builder.Append(delta.Value);
            }

            return builder.ToString();
        }

        private static string FormatTarget(StatTarget target) => SubjectMapping.DisplayName(target);
    }
}

using System.Collections.Generic;
using Desk.Core.Stats;

namespace Desk.Core.Conflict
{
    public class ConflictChoiceViewData
    {
        public string Label { get; }
        public string EffectText { get; }
        public bool IsAvailable { get; }

        public ConflictChoiceViewData(string label, string effectText, bool isAvailable = true)
        {
            Label = label;
            EffectText = effectText;
            IsAvailable = isAvailable;
        }

        public static ConflictChoiceViewData FromChoice(
            ConflictChoice choice,
            bool isAvailable,
            IReadOnlyList<StatDelta> effects)
        {
            var effect = StatConsequenceFormatter.Format(effects);
            if (choice.Helper.IsRequired)
            {
                var tag = isAvailable
                    ? choice.Helper.DisplayName
                    : $"нет: {choice.Helper.DisplayName}";
                effect = $"{effect} · {tag}";
            }

            return new ConflictChoiceViewData(choice.Label, effect, isAvailable);
        }
    }
}


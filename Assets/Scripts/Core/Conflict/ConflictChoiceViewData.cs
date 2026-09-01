using Desk.Core.Stats;

namespace Desk.Core.Conflict
{
    public class ConflictChoiceViewData
    {
        public string Label { get; }
        public string EffectText { get; }

        public ConflictChoiceViewData(string label, string effectText)
        {
            Label = label;
            EffectText = effectText;
        }

        public static ConflictChoiceViewData FromChoice(ConflictChoice choice) =>
            new(choice.Label, StatConsequenceFormatter.Format(choice.Consequences));
    }
}

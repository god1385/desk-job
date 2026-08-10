using System.Collections.Generic;
using Desk.Core.Stats;

namespace Desk.Core.Conflict
{
    public class ConflictResolver : IConflictResolver
    {
        private readonly IConflictCompletionState _completionState;

        public ConflictResolver(IConflictCompletionState completionState = null)
        {
            _completionState = completionState;
        }

        public void Resolve(ConflictChoice choice, IMutableStatState stats) =>
            Apply(choice.GetConsequencesFor(), stats);

        public void Resolve(ConflictChoice choice, ParticipantRating selectedRating, IMutableStatState stats) =>
            Apply(choice.GetConsequencesFor(selectedRating), stats);

        public void Resolve(
            ConflictDefinition conflict,
            ConflictChoice choice,
            IMutableStatState stats,
            ParticipantRating? selectedRating = null)
        {
            Apply(choice.GetConsequencesFor(selectedRating), stats);

            if (conflict.IsOneShot)
                _completionState?.MarkCompleted(conflict.Id);
        }

        private static void Apply(IReadOnlyList<StatDelta> consequences, IMutableStatState stats)
        {
            for (var i = 0; i < consequences.Count; i++)
                stats.Apply(consequences[i]);
        }
    }
}

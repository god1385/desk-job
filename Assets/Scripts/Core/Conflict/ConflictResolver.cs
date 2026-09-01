using System.Collections.Generic;
using Desk.Core.Stats;

namespace Desk.Core.Conflict
{
    public class ConflictResolver : IConflictResolver
    {
        private readonly IConflictCompletionState _completionState;

        public ConflictResolver(IConflictCompletionState completionState)
        {
            _completionState = completionState;
        }

        public void ResolveStandard(ConflictDefinition conflict, ConflictChoice choice, GameStatsService stats)
        {
            Apply(choice.Consequences, stats);
            MarkOneShot(conflict);
        }

        public void ResolveParticipant(
            ConflictDefinition conflict,
            ParticipantRating selectedRating,
            GameStatsService stats)
        {
            Apply(conflict.GetParticipantConsequences(selectedRating), stats);
            MarkOneShot(conflict);
        }

        private void MarkOneShot(ConflictDefinition conflict)
        {
            if (conflict.IsOneShot)
                _completionState.MarkCompleted(conflict.Id);
        }

        private static void Apply(IReadOnlyList<StatDelta> consequences, GameStatsService stats)
        {
            for (var i = 0; i < consequences.Count; i++)
                stats.ApplyDelta(consequences[i]);
        }
    }
}

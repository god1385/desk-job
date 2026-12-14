using System.Collections.Generic;
using Desk.Core.Stats;

namespace Desk.Core.Conflict
{
    public class ConflictResolver : IConflictResolver
    {
        private readonly IConflictCompletionState _completionState;
        private readonly DayJournal _journal;

        public ConflictResolver(IConflictCompletionState completionState, DayJournal journal)
        {
            _completionState = completionState;
            _journal = journal;
        }

        public void ResolveStandard(ConflictDefinition conflict, ConflictChoice choice, GameStatsService stats)
        {
            _journal.Record(conflict.Title, choice.Label, Apply(choice.Consequences, stats));
            MarkOneShot(conflict);
        }

        public void ResolveParticipant(
            ConflictDefinition conflict,
            ParticipantRating selectedRating,
            GameStatsService stats,
            string choiceLabel)
        {
            _journal.Record(
                conflict.Title,
                choiceLabel,
                Apply(conflict.GetParticipantConsequences(selectedRating), stats));
            MarkOneShot(conflict);
        }

        public void Fail(ConflictDefinition conflict, GameStatsService stats)
        {
            IReadOnlyList<StatDelta> written = conflict.FailureConsequences.Count > 0
                ? conflict.FailureConsequences
                : new[] { new StatDelta(SubjectMapping.ToStatTarget(conflict.Subject), -1) };

            _journal.Record(conflict.Title, string.Empty, Apply(written, stats));
        }

        private void MarkOneShot(ConflictDefinition conflict)
        {
            if (conflict.IsOneShot)
                _completionState.MarkCompleted(conflict.Id);
        }

        private static IReadOnlyList<StatDelta> Apply(IReadOnlyList<StatDelta> consequences, GameStatsService stats) =>
            stats.ApplyConflictConsequences(consequences);
    }
}

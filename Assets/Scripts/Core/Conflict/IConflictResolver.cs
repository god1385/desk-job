using Desk.Core.Stats;

namespace Desk.Core.Conflict
{
    public interface IConflictResolver
    {
        /// <summary>
        /// Applies standard-panel choice consequences and marks one-shot conflicts completed.
        /// </summary>
        void ResolveStandard(ConflictDefinition conflict, ConflictChoice choice, GameStatsService stats);

        /// <summary>
        /// Applies participant-panel consequences by selected rating and marks one-shot conflicts completed.
        /// </summary>
        void ResolveParticipant(
            ConflictDefinition conflict,
            ParticipantRating selectedRating,
            GameStatsService stats,
            string choiceLabel);

        /// <summary>
        /// Applies timeout / missed-conflict failure consequences without completing a one-shot.
        /// </summary>
        void Fail(ConflictDefinition conflict, GameStatsService stats);
    }
}

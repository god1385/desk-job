using Desk.Core.Stats;

namespace Desk.Core.Conflict
{
    public interface IConflictResolver
    {
        /// <summary>
        /// Applies plain-choice consequences to the provided mutable stats state.
        /// </summary>
        void Resolve(ConflictChoice choice, IMutableStatState stats);

        /// <summary>
        /// Applies consequences for a participant-backed choice using the selected rating.
        /// </summary>
        void Resolve(ConflictChoice choice, ParticipantRating selectedRating, IMutableStatState stats);

        /// <summary>
        /// Applies consequences and marks a one-shot conflict as completed.
        /// </summary>
        void Resolve(
            ConflictDefinition conflict,
            ConflictChoice choice,
            IMutableStatState stats,
            ParticipantRating? selectedRating = null);
    }
}

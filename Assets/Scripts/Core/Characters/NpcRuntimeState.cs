using Desk.Core.Conflict;

namespace Desk.Core.Characters
{
    public class NpcRuntimeState
    {
        public CharacterDefinition Definition { get; }
        public ParticipantRating Rating { get; private set; }

        public NpcRuntimeState(CharacterDefinition definition)
        {
            Definition = definition;
            Rating = definition.Rating;
        }

        /// <summary>
        /// Raises rating by one step (One → Two → Three). Stays at Three when already max.
        /// </summary>
        public void RaiseRating()
        {
            if (Rating >= ParticipantRating.Three)
                return;

            Rating = (ParticipantRating)((int)Rating + 1);
        }

        /// <summary>
        /// Restores rating to the character asset seed. Used when a new campaign starts.
        /// </summary>
        public void ResetRating() => Rating = Definition.Rating;
    }
}

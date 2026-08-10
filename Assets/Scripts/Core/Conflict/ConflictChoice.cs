using System;
using System.Collections.Generic;
using Desk.Core.Stats;
using UnityEngine;

namespace Desk.Core.Conflict
{
    [Serializable]
    public class ConflictChoice
    {
        [SerializeField] private string label;
        [SerializeField] private bool requiresParticipant;
        [SerializeField] private ConflictParticipantType participantType;
        [SerializeField] private ParticipantRating requiredRating = ParticipantRating.Two;
        [SerializeField] private List<StatDelta> consequences = new();
        [SerializeField] private List<StatDelta> failureConsequences = new();
        [SerializeField] private List<StatDelta> neutralConsequences = new();
        [SerializeField] private List<StatDelta> successConsequences = new();

        public string Label => label;
        public bool RequiresParticipant => requiresParticipant;
        public ConflictParticipantType ParticipantType => participantType;
        public ParticipantRating RequiredRating => requiredRating;
        public IReadOnlyList<StatDelta> Consequences => consequences;
        public IReadOnlyList<StatDelta> FailureConsequences => failureConsequences;
        public IReadOnlyList<StatDelta> NeutralConsequences => neutralConsequences;
        public IReadOnlyList<StatDelta> SuccessConsequences => successConsequences;

        public void SetLabel(string value) => label = value;

        public void SetParticipant(bool requires, ConflictParticipantType type, ParticipantRating rating = ParticipantRating.Two)
        {
            requiresParticipant = requires;
            participantType = requires ? type : ConflictParticipantType.None;
            requiredRating = rating;
        }

        public List<StatDelta> GetConsequencesMutable() => consequences;
        public List<StatDelta> GetFailureConsequencesMutable() => failureConsequences;
        public List<StatDelta> GetNeutralConsequencesMutable() => neutralConsequences;
        public List<StatDelta> GetSuccessConsequencesMutable() => successConsequences;

        /// <summary>
        /// Resolves outcome by comparing selected participant rating to the required rating.
        /// Lower = failure, equal = neutral, higher = success.
        /// </summary>
        public ParticipantOutcome ResolveOutcome(ParticipantRating selectedRating)
        {
            var selected = (int)selectedRating;
            var required = (int)requiredRating;

            if (selected < required)
                return ParticipantOutcome.Failure;

            if (selected > required)
                return ParticipantOutcome.Success;

            return ParticipantOutcome.Neutral;
        }

        /// <summary>
        /// Returns the consequence list for a plain choice or for a participant rating roll.
        /// </summary>
        public IReadOnlyList<StatDelta> GetConsequencesFor(ParticipantRating? selectedRating = null)
        {
            if (!requiresParticipant)
                return consequences;

            var outcome = ResolveOutcome(selectedRating ?? requiredRating);
            return outcome switch
            {
                ParticipantOutcome.Failure => failureConsequences,
                ParticipantOutcome.Success => successConsequences,
                _ => neutralConsequences
            };
        }
    }
}

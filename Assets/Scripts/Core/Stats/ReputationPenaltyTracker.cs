using System;

namespace Desk.Core.Stats
{
    public readonly struct PenaltyHit
    {
        public PenaltyHit(int weekPenalty, int healthLoss)
        {
            WeekPenalty = weekPenalty;
            HealthLoss = healthLoss;
        }

        public int WeekPenalty { get; }
        public int HealthLoss { get; }
    }

    public class ReputationPenaltyTracker
    {
        private readonly int _firstZeroPenalty;
        private readonly int _repeatBelowZeroPenalty;
        private readonly int _belowZeroHealthLoss;
        private readonly bool[] _firstZeroApplied = new bool[ReputationFactions.Count];
        private readonly bool[] _stuckAtOrBelow = new bool[ReputationFactions.Count];

        public ReputationPenaltyTracker(
            int firstZeroPenalty,
            int repeatBelowZeroPenalty,
            int belowZeroHealthLoss)
        {
            _firstZeroPenalty = firstZeroPenalty;
            _repeatBelowZeroPenalty = repeatBelowZeroPenalty;
            _belowZeroHealthLoss = belowZeroHealthLoss;
        }

        public void ResetCampaign()
        {
            for (var i = 0; i < ReputationFactions.Count; i++)
            {
                _firstZeroApplied[i] = false;
                _stuckAtOrBelow[i] = false;
            }
        }

        /// <summary>
        /// First fall from above 0 costs −50 once per scale. A later step that starts at 0 or
        /// below, without a rise above 0 in between, costs −10 and health. Rising above 0
        /// clears that streak, but the −50 does not happen again.
        /// </summary>
        public PenaltyHit Register(ReputationFaction faction, int previous, int attemptedNext) =>
            Advance(faction, previous, attemptedNext, _firstZeroApplied, _stuckAtOrBelow);

        public void CopyFlags(bool[] firstZeroApplied, bool[] stuckAtOrBelow)
        {
            Array.Copy(_firstZeroApplied, firstZeroApplied, ReputationFactions.Count);
            Array.Copy(_stuckAtOrBelow, stuckAtOrBelow, ReputationFactions.Count);
        }

        public void RestoreFlags(bool[] firstZeroApplied, bool[] stuckAtOrBelow)
        {
            Array.Copy(firstZeroApplied, _firstZeroApplied, ReputationFactions.Count);
            Array.Copy(stuckAtOrBelow, _stuckAtOrBelow, ReputationFactions.Count);
        }

        public PenaltyHit Advance(
            ReputationFaction faction,
            int previous,
            int attemptedNext,
            bool[] firstZeroApplied,
            bool[] stuckAtOrBelow)
        {
            var index = (int)faction;
            if (attemptedNext > 0)
            {
                stuckAtOrBelow[index] = false;
                return default;
            }

            if (previous > 0)
            {
                stuckAtOrBelow[index] = true;
                if (firstZeroApplied[index])
                    return default;

                firstZeroApplied[index] = true;
                return new PenaltyHit(_firstZeroPenalty, 0);
            }

            if (!stuckAtOrBelow[index] || attemptedNext >= previous)
                return default;

            return new PenaltyHit(_repeatBelowZeroPenalty, _belowZeroHealthLoss);
        }
    }
}

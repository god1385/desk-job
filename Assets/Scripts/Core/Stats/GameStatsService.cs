using System;
using System.Collections.Generic;
using UniRx;

namespace Desk.Core.Stats
{
    public class GameStatsService : IDisposable
    {
        private readonly GameLoop.GameLoopConfig _config;
        private readonly PlayerStatState _state;
        private readonly ReputationPenaltyTracker _penalties;
        private readonly ReactiveProperty<int>[] _reputation;
        private readonly ReactiveProperty<int> _health = new();
        private readonly ReactiveProperty<int> _dayScore = new();
        private readonly ReactiveProperty<int> _weekScore = new();
        private readonly ReactiveProperty<int> _weekPenalty = new();
        private readonly ReactiveProperty<int> _weekRating = new();
        private readonly ReactiveProperty<int> _readinessLevel = new();
        private readonly int[] _weekStartReputation = new int[ReputationFactions.Count];
        private readonly int[] _dayStartReputation = new int[ReputationFactions.Count];
        private int _dayStartHealth;

        private bool _dayOpen;
        private int _readinessSampleSum;
        private int _readinessSampleCount;
        private int _publishBatchDepth;

        public GameStatsService(GameLoop.GameLoopConfig config)
        {
            _config = config;
            _state = new PlayerStatState(config.MondayReputationSeed, config.StartingHealth);
            _penalties = new ReputationPenaltyTracker(
                config.FirstZeroWeekPenalty,
                config.RepeatBelowZeroWeekPenalty,
                config.BelowZeroHealthLoss);
            _reputation = new ReactiveProperty<int>[ReputationFactions.Count];
            for (var i = 0; i < _reputation.Length; i++)
                _reputation[i] = new ReactiveProperty<int>();

            PublishAll();
        }

        public int MaxHealth => _config.MaxHealth;
        public int MaxReputation => _config.MaxReputation;
        public bool IsExhausted => _state.Health <= 0;
        public IReadOnlyReactiveProperty<int> Students => Reputation(ReputationFaction.Students);
        public IReadOnlyReactiveProperty<int> Colleagues => Reputation(ReputationFaction.Colleagues);
        public IReadOnlyReactiveProperty<int> Parents => Reputation(ReputationFaction.Parents);
        public IReadOnlyReactiveProperty<int> Administration => Reputation(ReputationFaction.Administration);
        public IReadOnlyReactiveProperty<int> Partners => Reputation(ReputationFaction.Partners);
        public IReadOnlyReactiveProperty<int> Health => _health;
        public IReadOnlyReactiveProperty<int> DayScore => _dayScore;
        public IReadOnlyReactiveProperty<int> WeekScore => _weekScore;
        public IReadOnlyReactiveProperty<int> WeekPenalty => _weekPenalty;
        public IReadOnlyReactiveProperty<int> WeekRating => _weekRating;
        public IReadOnlyReactiveProperty<int> ReadinessLevel => _readinessLevel;
        public IMutableStatState MutableState => _state;

        public IReadOnlyReactiveProperty<int> Reputation(ReputationFaction faction) =>
            _reputation[(int)faction];

        public void ResetForMonday()
        {
            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
                _state.SetReputation(ReputationFactions.DisplayOrder[i], _config.MondayReputationSeed);

            _state.Health = _config.StartingHealth;
            _dayScore.Value = 0;
            _weekScore.Value = 0;
            _weekPenalty.Value = 0;
            _dayOpen = false;
            _penalties.ResetCampaign();
            CaptureWeekBaseline();
            PublishAll();
        }

        /// <summary>
        /// Starts the next campaign week: weekly score resets, reputation and health carry over.
        /// </summary>
        public void StartNextCampaignWeek()
        {
            _dayScore.Value = 0;
            _weekScore.Value = 0;
            _weekPenalty.Value = 0;
            _dayOpen = false;
            CaptureWeekBaseline();
            PublishAll();
        }

        public int ReputationDelta(ReputationFaction faction) =>
            _state.GetReputation(faction) - _weekStartReputation[(int)faction];

        public int DayReputationDelta(ReputationFaction faction) =>
            _state.GetReputation(faction) - _dayStartReputation[(int)faction];

        public int DayHealthDelta => _state.Health - _dayStartHealth;

        public int AverageReadiness =>
            _readinessSampleCount == 0
                ? _readinessLevel.Value
                : (int)Math.Round(_readinessSampleSum / (double)_readinessSampleCount, MidpointRounding.AwayFromZero);

        public void BeginDay()
        {
            _dayOpen = true;
            _dayStartHealth = _state.Health;
            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
            {
                var faction = ReputationFactions.DisplayOrder[i];
                _dayStartReputation[(int)faction] = _state.GetReputation(faction);
            }

            PublishAll();
        }

        public void ApplyDelta(StatDelta delta)
        {
            if (delta.Target == StatTarget.Health)
            {
                ApplyHealth(delta.Value);
                return;
            }

            ApplyReputationChange(SubjectMapping.ToFaction(delta.Target), delta.Value);
        }

        public IReadOnlyList<StatDelta> PreviewConflictConsequences(IReadOnlyList<StatDelta> written) =>
            WalkConflict(written, false);

        public IReadOnlyList<StatDelta> ApplyConflictConsequences(IReadOnlyList<StatDelta> written) =>
            WalkConflict(written, true);

        public void ApplyReputation(ReputationFaction faction, int delta) =>
            ApplyReputationChange(faction, delta);

        private int ScaleExhaustedPositive(int value)
        {
            var divisor = Math.Max(1, _config.ExhaustedPositiveEffectDivisor);
            return Math.Max(1, (value + divisor - 1) / divisor);
        }

        public void ApplyHealth(int delta)
        {
            _state.Health = Math.Clamp(_state.Health + delta, 0, _config.MaxHealth);
            PublishAll();
        }

        public int FinalizeDayScore()
        {
            var score = ComputeBaseScore();
            _dayOpen = false;
            _weekScore.Value += score;
            _dayScore.Value = score;
            PublishAll();
            _readinessSampleSum += _readinessLevel.Value;
            _readinessSampleCount++;
            return score;
        }

        private List<StatDelta> WalkConflict(IReadOnlyList<StatDelta> written, bool apply)
        {
            var reputation = CopyReputation();
            var health = _state.Health;
            var firstZero = new bool[ReputationFactions.Count];
            var stuck = new bool[ReputationFactions.Count];
            _penalties.CopyFlags(firstZero, stuck);

            var result = new List<StatDelta>(written.Count);
            var weekPenalty = 0;
            for (var i = 0; i < written.Count; i++)
            {
                var delta = written[i];
                var value = delta.Value;
                if (health <= 0 && value > 0)
                    value = ScaleExhaustedPositive(value);

                if (delta.Target == StatTarget.Health)
                {
                    var nextHealth = Math.Clamp(health + value, 0, _config.MaxHealth);
                    var healthChange = nextHealth - health;
                    if (healthChange != 0)
                        result.Add(new StatDelta(StatTarget.Health, healthChange));

                    health = nextHealth;
                    continue;
                }

                var faction = SubjectMapping.ToFaction(delta.Target);
                var current = reputation[(int)faction];
                var attempted = current + value;
                var next = Math.Clamp(attempted, _config.MinReputation, _config.MaxReputation);
                var change = next - current;
                if (change != 0)
                    result.Add(new StatDelta(SubjectMapping.ToStatTarget(faction), change));

                reputation[(int)faction] = next;

                var hit = _penalties.Advance(faction, current, attempted, firstZero, stuck);
                weekPenalty += hit.WeekPenalty;
                if (hit.HealthLoss == 0)
                    continue;

                var penalized = Math.Clamp(health - hit.HealthLoss, 0, _config.MaxHealth);
                var penaltyChange = penalized - health;
                if (penaltyChange != 0)
                    result.Add(new StatDelta(StatTarget.Health, penaltyChange));

                health = penalized;
            }

            if (!apply)
                return result;

            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
            {
                var faction = ReputationFactions.DisplayOrder[i];
                _state.SetReputation(faction, reputation[(int)faction]);
            }

            _state.Health = health;
            _penalties.RestoreFlags(firstZero, stuck);
            _weekPenalty.Value += weekPenalty;
            PublishAll();
            return result;
        }

        private void ApplyReputationChange(ReputationFaction faction, int delta)
        {
            var current = _state.GetReputation(faction);
            var attempted = current + delta;
            var next = Math.Clamp(attempted, _config.MinReputation, _config.MaxReputation);
            _state.SetReputation(faction, next);

            var hit = _penalties.Register(faction, current, attempted);
            _weekPenalty.Value += hit.WeekPenalty;
            if (hit.HealthLoss != 0)
                _state.Health = Math.Clamp(_state.Health - hit.HealthLoss, 0, _config.MaxHealth);

            PublishAll();
        }

        private int ComputeBaseScore() => Score(CopyReputation(), _state.Health);

        private int[] CopyReputation()
        {
            var reputation = new int[ReputationFactions.Count];
            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
            {
                var faction = ReputationFactions.DisplayOrder[i];
                reputation[(int)faction] = _state.GetReputation(faction);
            }

            return reputation;
        }

        private int Score(int[] reputation, int health)
        {
            var score = _config.ScorePerHealthPoint * Math.Max(0, health);
            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
            {
                var value = reputation[(int)ReputationFactions.DisplayOrder[i]];
                score += _config.ScorePerReputationPoint * Math.Clamp(value, 0, _config.MaxReputation);
            }

            return score;
        }

        private void CaptureWeekBaseline()
        {
            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
            {
                var faction = ReputationFactions.DisplayOrder[i];
                _weekStartReputation[(int)faction] = _state.GetReputation(faction);
            }

            _readinessSampleSum = 0;
            _readinessSampleCount = 0;
        }

        private int ComputeWeekRating()
        {
            var openDay = _dayOpen ? ComputeBaseScore() : 0;
            return _weekScore.Value + openDay - _weekPenalty.Value;
        }

        /// <summary>
        /// Coalesces PublishAll while many deltas apply in one gameplay step (day-end fails).
        /// </summary>
        public void BeginBatch() => _publishBatchDepth++;

        public void EndBatch()
        {
            if (_publishBatchDepth <= 0)
                return;

            _publishBatchDepth--;
            if (_publishBatchDepth == 0)
                PublishAll();
        }

        private void PublishAll()
        {
            if (_publishBatchDepth > 0)
                return;

            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
            {
                var faction = ReputationFactions.DisplayOrder[i];
                _reputation[(int)faction].Value = _state.GetReputation(faction);
            }

            _health.Value = _state.Health;
            if (_dayOpen)
                _dayScore.Value = ComputeBaseScore();

            var rating = ComputeWeekRating();
            _weekRating.Value = rating;
            _readinessLevel.Value = (int)ReadinessScale.FromWeekRating(rating);
        }

        public void Dispose()
        {
            for (var i = 0; i < _reputation.Length; i++)
                _reputation[i].Dispose();

            _health.Dispose();
            _dayScore.Dispose();
            _weekScore.Dispose();
            _weekPenalty.Dispose();
            _weekRating.Dispose();
            _readinessLevel.Dispose();
        }
    }
}

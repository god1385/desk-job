using System;
using UniRx;

namespace Desk.Core.Stats
{
    public class GameStatsService : IDisposable
    {
        private readonly GameLoop.GameLoopConfig _config;
        private readonly PlayerStatState _state;
        private readonly ReactiveProperty<int> _students = new();
        private readonly ReactiveProperty<int> _colleagues = new();
        private readonly ReactiveProperty<int> _administration = new();
        private readonly ReactiveProperty<int> _health = new();
        private readonly ReactiveProperty<int> _dayScore = new();
        private readonly ReactiveProperty<int> _weekScore = new();

        private bool _studentsHitZero;
        private bool _colleaguesHitZero;
        private bool _administrationHitZero;

        public GameStatsService(GameLoop.GameLoopConfig config)
        {
            _config = config;
            _state = new PlayerStatState(config.MondayReputationSeed, config.StartingHealth);
            PublishAll();
        }

        public int MaxHealth => _config.MaxHealth;
        public int MaxReputation => _config.MaxReputation;
        public IReadOnlyReactiveProperty<int> Students => _students;
        public IReadOnlyReactiveProperty<int> Colleagues => _colleagues;
        public IReadOnlyReactiveProperty<int> Administration => _administration;
        public IReadOnlyReactiveProperty<int> Health => _health;
        public IReadOnlyReactiveProperty<int> DayScore => _dayScore;
        public IReadOnlyReactiveProperty<int> WeekScore => _weekScore;
        public IMutableStatState MutableState => _state;

        public void ResetForMonday()
        {
            _state.SetReputation(ReputationFaction.Students, _config.MondayReputationSeed);
            _state.SetReputation(ReputationFaction.Colleagues, _config.MondayReputationSeed);
            _state.SetReputation(ReputationFaction.Administration, _config.MondayReputationSeed);
            _state.Health = _config.StartingHealth;
            _dayScore.Value = 0;
            _weekScore.Value = 0;
            ClearZeroFlags();
            PublishAll();
        }

        public void BeginDay()
        {
            _dayScore.Value = 0;
            ClearZeroFlags();
            PublishAll();
        }

        public void ApplyDelta(StatDelta delta)
        {
            if (delta.Target == StatTarget.Health)
            {
                ApplyHealth(delta.Value);
                return;
            }

            ApplyReputationChange(ToFaction(delta.Target), delta.Value);
        }

        public void ApplyReputation(ReputationFaction faction, int delta) =>
            ApplyReputationChange(faction, delta);

        public void ApplyHealth(int delta)
        {
            _state.Health = Math.Clamp(_state.Health + delta, 0, _config.MaxHealth);
            PublishAll();
        }

        public int FinalizeDayScore()
        {
            var score =
                _config.ScorePerReputationPoint * Math.Max(0, _state.GetReputation(ReputationFaction.Students)) +
                _config.ScorePerReputationPoint * Math.Max(0, _state.GetReputation(ReputationFaction.Colleagues)) +
                _config.ScorePerReputationPoint * Math.Max(0, _state.GetReputation(ReputationFaction.Administration)) +
                _config.ScorePerHealthPoint * Math.Max(0, _state.Health);

            score += _dayScore.Value;
            _weekScore.Value += score;
            _dayScore.Value = score;
            PublishAll();
            return score;
        }

        private void ApplyReputationChange(ReputationFaction faction, int delta)
        {
            var current = _state.GetReputation(faction);
            var next = current + delta;

            if (next > 0)
            {
                _state.SetReputation(faction, Math.Min(next, _config.MaxReputation));
                PublishAll();
                return;
            }

            if (current > 0 && next <= 0)
            {
                _state.SetReputation(faction, 0);
                _dayScore.Value -= _config.ReputationZeroPenalty;
                SetHitZero(faction, true);
                PublishAll();
                return;
            }

            if (GetHitZero(faction) && next < 0)
            {
                _dayScore.Value -= _config.ReputationZeroPenalty;
                _state.Health = Math.Clamp(_state.Health - 1, 0, _config.MaxHealth);
                _state.SetReputation(faction, 0);
            }
            else
            {
                _state.SetReputation(faction, 0);
            }

            PublishAll();
        }

        private void ClearZeroFlags()
        {
            _studentsHitZero = false;
            _colleaguesHitZero = false;
            _administrationHitZero = false;
        }

        private bool GetHitZero(ReputationFaction faction) => faction switch
        {
            ReputationFaction.Students => _studentsHitZero,
            ReputationFaction.Colleagues => _colleaguesHitZero,
            ReputationFaction.Administration => _administrationHitZero,
            _ => false
        };

        private void SetHitZero(ReputationFaction faction, bool value)
        {
            switch (faction)
            {
                case ReputationFaction.Students:
                    _studentsHitZero = value;
                    break;
                case ReputationFaction.Colleagues:
                    _colleaguesHitZero = value;
                    break;
                case ReputationFaction.Administration:
                    _administrationHitZero = value;
                    break;
            }
        }

        private static ReputationFaction ToFaction(StatTarget target) => target switch
        {
            StatTarget.Students => ReputationFaction.Students,
            StatTarget.Colleagues => ReputationFaction.Colleagues,
            StatTarget.Administration => ReputationFaction.Administration,
            _ => ReputationFaction.Students
        };

        private void PublishAll()
        {
            _students.Value = _state.GetReputation(ReputationFaction.Students);
            _colleagues.Value = _state.GetReputation(ReputationFaction.Colleagues);
            _administration.Value = _state.GetReputation(ReputationFaction.Administration);
            _health.Value = _state.Health;
        }

        public void Dispose()
        {
            _students.Dispose();
            _colleagues.Dispose();
            _administration.Dispose();
            _health.Dispose();
            _dayScore.Dispose();
            _weekScore.Dispose();
        }
    }
}

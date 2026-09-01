using System;
using Desk.Core.Conflict;
using Desk.Core.Stats;
using Desk.Core.Time;
using UniRx;
using UnityEngine;
using Zenject;

namespace Desk.Core.GameLoop
{
    public class WeekLoopController : IInitializable, IDisposable
    {
        private readonly GameTimeService _time;
        private readonly GameStatsService _stats;
        private readonly GameLoopConfig _config;
        private readonly ReactiveProperty<SchoolWeekDay> _currentDay = new(SchoolWeekDay.Monday);
        private readonly ReactiveProperty<TeacherGender> _gender = new(TeacherGender.Male);
        private readonly ReactiveProperty<bool> _isPlaying = new(false);
        private readonly ReactiveProperty<bool> _isSaturdaySummary = new(false);
        private readonly CompositeDisposable _disposables = new();

        private Action _onConflictSpawnTick;

        public WeekLoopController(GameTimeService time, GameStatsService stats, GameLoopConfig config)
        {
            _time = time;
            _stats = stats;
            _config = config;
        }

        public IReadOnlyReactiveProperty<SchoolWeekDay> CurrentDay => _currentDay;
        public IReadOnlyReactiveProperty<TeacherGender> Gender => _gender;
        public IReadOnlyReactiveProperty<bool> IsPlaying => _isPlaying;
        public IReadOnlyReactiveProperty<bool> IsSaturdaySummary => _isSaturdaySummary;

        public void SetConflictSpawnHandler(Action handler) => _onConflictSpawnTick = handler;

        public void Initialize()
        {
            _time.DayEnded.Subscribe(_ => OnDayEnded()).AddTo(_disposables);

            var interval = Mathf.Max(1, _config.ConflictSpawnIntervalGameSeconds);
            _time.CurrentTotalSeconds
                .Pairwise()
                .Where(pair => _isPlaying.Value && pair.Current > pair.Previous)
                .Subscribe(pair =>
                {
                    var elapsed = pair.Current - GameTimeService.DayStartSeconds;
                    if (elapsed > 0 && elapsed % interval == 0)
                        _onConflictSpawnTick?.Invoke();
                })
                .AddTo(_disposables);
        }

        public void SelectGender(TeacherGender gender) => _gender.Value = gender;

        public void StartWeek()
        {
            _currentDay.Value = SchoolWeekDay.Monday;
            _isSaturdaySummary.Value = false;
            _stats.ResetForMonday();
            StartCurrentDay();
        }

        public void ContinueFromSaturday()
        {
            _isSaturdaySummary.Value = false;
            StartWeek();
        }

        private void StartCurrentDay()
        {
            _stats.BeginDay();
            _isPlaying.Value = true;
            _time.StartDay();
            _onConflictSpawnTick?.Invoke();
        }

        private void OnDayEnded()
        {
            _stats.FinalizeDayScore();
            _isPlaying.Value = false;

            var next = NextDay(_currentDay.Value);
            if (next == SchoolWeekDay.Saturday)
            {
                _currentDay.Value = SchoolWeekDay.Saturday;
                _isSaturdaySummary.Value = true;
                return;
            }

            _currentDay.Value = next;
            StartCurrentDay();
        }

        private static SchoolWeekDay NextDay(SchoolWeekDay day) => day switch
        {
            SchoolWeekDay.Monday => SchoolWeekDay.Tuesday,
            SchoolWeekDay.Tuesday => SchoolWeekDay.Wednesday,
            SchoolWeekDay.Wednesday => SchoolWeekDay.Thursday,
            SchoolWeekDay.Thursday => SchoolWeekDay.Friday,
            SchoolWeekDay.Friday => SchoolWeekDay.Saturday,
            _ => SchoolWeekDay.Saturday
        };

        public void Dispose()
        {
            _disposables.Dispose();
            _currentDay.Dispose();
            _gender.Dispose();
            _isPlaying.Dispose();
            _isSaturdaySummary.Dispose();
        }
    }
}

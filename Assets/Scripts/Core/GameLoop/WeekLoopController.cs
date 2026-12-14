using System;
using Desk.Core.Characters;
using Desk.Core.Conflict;
using Desk.Core.Evening;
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
        private readonly EveningCarryover _carryover;
        private readonly IConflictCompletionState _completion;
        private readonly NpcRoster _roster;
        private readonly DayJournal _journal;
        private readonly ReactiveProperty<SchoolWeekDay> _currentDay = new(SchoolWeekDay.Monday);
        private readonly ReactiveProperty<int> _campaignWeek = new(1);
        private readonly ReactiveProperty<TeacherGender> _gender = new(TeacherGender.Male);
        private readonly ReactiveProperty<bool> _isPlaying = new(false);
        private readonly ReactiveProperty<bool> _isEvening = new(false);
        private readonly ReactiveProperty<bool> _isDayReport = new(false);
        private readonly ReactiveProperty<bool> _isSaturdaySummary = new(false);
        private readonly CompositeDisposable _disposables = new();

        private Action _onConflictSpawnTick;
        private Action _onActivePoolReset;
        private Action _onDayEnding;

        public WeekLoopController(
            GameTimeService time,
            GameStatsService stats,
            GameLoopConfig config,
            EveningCarryover carryover,
            IConflictCompletionState completion,
            NpcRoster roster,
            DayJournal journal)
        {
            _time = time;
            _stats = stats;
            _config = config;
            _carryover = carryover;
            _completion = completion;
            _roster = roster;
            _journal = journal;
        }

        public IReadOnlyReactiveProperty<SchoolWeekDay> CurrentDay => _currentDay;
        public IReadOnlyReactiveProperty<int> CampaignWeek => _campaignWeek;
        public IReadOnlyReactiveProperty<TeacherGender> Gender => _gender;
        public IReadOnlyReactiveProperty<bool> IsPlaying => _isPlaying;
        public IReadOnlyReactiveProperty<bool> IsEvening => _isEvening;
        public IReadOnlyReactiveProperty<bool> IsDayReport => _isDayReport;
        public IReadOnlyReactiveProperty<bool> IsSaturdaySummary => _isSaturdaySummary;

        public void SetConflictSpawnHandler(Action handler) => _onConflictSpawnTick = handler;

        /// <summary>
        /// Clears leftover markers when a campaign week starts.
        /// </summary>
        public void SetActivePoolResetHandler(Action handler) => _onActivePoolReset = handler;

        public void SetDayEndingHandler(Action handler) => _onDayEnding = handler;

        /// <summary>
        /// Returns the day that will start after the current evening.
        /// </summary>
        public SchoolWeekDay PeekNextDay() => NextDay(_currentDay.Value);

        public void Initialize()
        {
            _time.DayEnded.Subscribe(_ => OnDayEnded()).AddTo(_disposables);

            var interval = Mathf.Max(1, _config.ConflictSpawnIntervalGameSeconds);
            _time.CurrentTotalSeconds
                .Pairwise()
                .Where(pair => _isPlaying.Value && pair.Current > pair.Previous)
                .Subscribe(pair =>
                {
                    if (pair.Current >= GameTimeService.DayEndSeconds)
                        return;

                    var previousElapsed = Math.Max(0, pair.Previous - GameTimeService.DayStartSeconds);
                    var currentElapsed = pair.Current - GameTimeService.DayStartSeconds;
                    var crossed = currentElapsed / interval - previousElapsed / interval;
                    for (var step = 0; step < crossed; step++)
                        _onConflictSpawnTick?.Invoke();
                })
                .AddTo(_disposables);
        }

        public void SelectGender(TeacherGender gender) => _gender.Value = gender;

        public void StartWeek()
        {
            _campaignWeek.Value = 1;
            _currentDay.Value = SchoolWeekDay.Monday;
            _isEvening.Value = false;
            _isDayReport.Value = false;
            _isSaturdaySummary.Value = false;
            _completion.Clear();
            _roster.ResetRatings();
            _onActivePoolReset?.Invoke();
            _carryover.ResetForMonday();
            _stats.ResetForMonday();
            StartCurrentDay();
        }

        public void ContinueFromSaturday()
        {
            if (!_isSaturdaySummary.Value)
                return;

            _isSaturdaySummary.Value = false;

            if (_campaignWeek.Value < _config.CampaignWeeks)
            {
                _campaignWeek.Value++;
                _currentDay.Value = SchoolWeekDay.Monday;
                _isEvening.Value = false;
                _isDayReport.Value = false;
                _onActivePoolReset?.Invoke();
                _stats.StartNextCampaignWeek();
                StartCurrentDay();
                return;
            }

            StartWeek();
        }

        /// <summary>
        /// Closes the after-work phase and either starts the next weekday or the Saturday summary.
        /// </summary>
        public void CompleteEvening()
        {
            if (!_isEvening.Value)
                return;

            _isEvening.Value = false;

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

        /// <summary>
        /// Closes the day report and opens the evening.
        /// </summary>
        public void CompleteDayReport()
        {
            if (!_isDayReport.Value)
                return;

            _isDayReport.Value = false;
            _isEvening.Value = true;
        }

        private void StartCurrentDay()
        {
            _journal.Clear();
            _stats.BeginDay();
            _isPlaying.Value = true;
            _time.StartDay();
            _onConflictSpawnTick?.Invoke();
        }

        private void OnDayEnded()
        {
            if (!_isPlaying.Value)
                return;

            _onDayEnding?.Invoke();
            _stats.FinalizeDayScore();
            _isPlaying.Value = false;
            _isDayReport.Value = true;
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
            _campaignWeek.Dispose();
            _gender.Dispose();
            _isPlaying.Dispose();
            _isEvening.Dispose();
            _isDayReport.Dispose();
            _isSaturdaySummary.Dispose();
        }
    }
}

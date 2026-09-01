using System;
using System.Collections.Generic;
using Desk.Core.Actions;
using Desk.Core.Characters;
using Desk.Core.Conflict;
using Desk.Core.GameLoop;
using Desk.Core.Stats;
using Desk.Core.Time;
using UniRx;
using UnityEngine;
using Zenject;

namespace Desk.Core.Hud
{
    public class HudPresenter : IInitializable, IDisposable
    {
        private readonly HudView _hud;
        private readonly MainMenuView _mainMenu;
        private readonly GenderSelectView _genderSelect;
        private readonly SaturdaySummaryView _saturdaySummary;
        private readonly TeacherAvatarView _avatar;
        private readonly IntroAnimationView _introAnimation;
        private readonly GameTimeService _time;
        private readonly GameStatsService _stats;
        private readonly WeekLoopController _week;
        private readonly ActiveConflictService _conflicts;
        private readonly IActionBusyGate _busyGate;
        private readonly NpcRoster _roster;
        private readonly GameLoopConfig _config;
        private readonly CompositeDisposable _disposables = new();

        private bool _sessionStarted;

        public HudPresenter(
            HudView hud,
            MainMenuView mainMenu,
            GenderSelectView genderSelect,
            SaturdaySummaryView saturdaySummary,
            TeacherAvatarView avatar,
            IntroAnimationView introAnimation,
            GameTimeService time,
            GameStatsService stats,
            WeekLoopController week,
            ActiveConflictService conflicts,
            IActionBusyGate busyGate,
            NpcRoster roster,
            GameLoopConfig config)
        {
            _hud = hud;
            _mainMenu = mainMenu;
            _genderSelect = genderSelect;
            _saturdaySummary = saturdaySummary;
            _avatar = avatar;
            _introAnimation = introAnimation;
            _time = time;
            _stats = stats;
            _week = week;
            _conflicts = conflicts;
            _busyGate = busyGate;
            _roster = roster;
            _config = config;
        }

        public void Initialize()
        {
            _genderSelect.Hide();
            _mainMenu.Show();

            _avatar.Configure(_config.AvatarIdleIntervalSeconds, _config.AvatarFrameDurationSeconds);

            _mainMenu.PlayClicked.Subscribe(_ => OnPlayClicked()).AddTo(_disposables);
            _mainMenu.ExitClicked.Subscribe(_ => QuitGame()).AddTo(_disposables);

            _genderSelect.MaleSelected.Subscribe(_ => BeginIntro(TeacherGender.Male)).AddTo(_disposables);
            _genderSelect.FemaleSelected.Subscribe(_ => BeginIntro(TeacherGender.Female)).AddTo(_disposables);

            _hud.SettingsClicked.Subscribe(_ => OpenSettingsMenu()).AddTo(_disposables);
            _hud.SpeedX1Clicked.Subscribe(_ => _time.SetSpeed(GameSpeed.X1)).AddTo(_disposables);
            _hud.SpeedX2Clicked.Subscribe(_ => _time.SetSpeed(GameSpeed.X2)).AddTo(_disposables);
            _hud.SpeedX3Clicked.Subscribe(_ => _time.SetSpeed(GameSpeed.X3)).AddTo(_disposables);
            _hud.PauseClicked.Subscribe(_ => _time.ToggleUserPause()).AddTo(_disposables);
            _hud.ConflictTrackerClicked.Subscribe(index => _conflicts.OpenFromTracker(index)).AddTo(_disposables);

            Observable.CombineLatest(_time.CurrentTotalSeconds, _week.CurrentDay, (_, __) => Unit.Default)
                .Subscribe(_ => RefreshTimeLabel())
                .AddTo(_disposables);

            Observable.CombineLatest(_stats.Students, _stats.Colleagues, _stats.Administration,
                    (s, c, a) => (s, c, a))
                .Subscribe(tuple => _hud.SetReputationFills(
                    tuple.s,
                    tuple.c,
                    tuple.a,
                    _stats.MaxReputation))
                .AddTo(_disposables);

            _stats.Health.Subscribe(hp => _hud.SetHealth(hp, _stats.MaxHealth)).AddTo(_disposables);
            _stats.DayScore.Subscribe(_hud.SetDayScore).AddTo(_disposables);
            _stats.Students.Subscribe(_ => RefreshNpcList()).AddTo(_disposables);

            _conflicts.ActiveChanged.Subscribe(_ => RefreshConflictTracker()).AddTo(_disposables);

            _week.IsSaturdaySummary.Subscribe(isSummary =>
            {
                if (!isSummary)
                {
                    _saturdaySummary.Hide();
                    return;
                }

                _saturdaySummary.Show(
                    _stats.Students.Value,
                    _stats.Colleagues.Value,
                    _stats.Administration.Value,
                    _stats.Health.Value,
                    _stats.WeekScore.Value);
            }).AddTo(_disposables);

            _saturdaySummary.ContinueClicked.Subscribe(_ => _week.ContinueFromSaturday()).AddTo(_disposables);
        }

        private void OnPlayClicked()
        {
            if (_sessionStarted)
            {
                ResumeSession();
                return;
            }

            _mainMenu.Hide();
            _genderSelect.Show();
        }

        private void OpenSettingsMenu()
        {
            if (!_sessionStarted)
                return;

            _time.SetPaused(true);
            _mainMenu.Show();
        }

        private void ResumeSession()
        {
            _mainMenu.Hide();

            if (!_conflicts.IsShellOpen.Value && !_busyGate.IsBusy)
                _time.SetPaused(false);
        }

        private void BeginIntro(TeacherGender gender)
        {
            var isMale = gender == TeacherGender.Male;
            _week.SelectGender(gender);
            _avatar.SetGender(isMale);
            _avatar.SetAnimationEnabled(false);

            _genderSelect.Hide();
            _introAnimation.Play(() => StartGame());
        }

        private void StartGame()
        {
            _avatar.SetAnimationEnabled(true);
            RefreshNpcList();
            _week.StartWeek();
            _sessionStarted = true;
            RefreshTimeLabel();
        }

        private void RefreshTimeLabel()
        {
            var t = _time.CurrentTime;
            _hud.SetTimeLabel($"{FormatDay(_week.CurrentDay.Value)}. {t.Hour:00}:{t.Minute:00}");
            _hud.SetDayPeriod(ResolveDayPeriod(t));
        }

        private static DayPeriod ResolveDayPeriod(GameTimeOfDay time)
        {
            if (time.TotalMinutes < GameTimeOfDay.NoonMinutes)
                return DayPeriod.Morning;

            if (time.TotalMinutes < GameTimeOfDay.NightStartMinutes)
                return DayPeriod.Day;

            return DayPeriod.Night;
        }

        private static string FormatDay(SchoolWeekDay day) => day switch
        {
            SchoolWeekDay.Monday => "ПН",
            SchoolWeekDay.Tuesday => "ВТ",
            SchoolWeekDay.Wednesday => "СР",
            SchoolWeekDay.Thursday => "ЧТ",
            SchoolWeekDay.Friday => "ПТ",
            SchoolWeekDay.Saturday => "СБ",
            SchoolWeekDay.Sunday => "ВС",
            _ => "--"
        };

        private void RefreshConflictTracker()
        {
            var entries = new List<string>();
            var active = _conflicts.Active;
            for (var i = 0; i < active.Count; i++)
                entries.Add(active[i].Definition.Title);
            _hud.SetConflictTracker(entries);
        }

        private void RefreshNpcList()
        {
            var students = new List<(Sprite icon, int rating)>(_roster.Students.Count);
            for (var i = 0; i < _roster.Students.Count; i++)
            {
                var npc = _roster.Students[i];
                students.Add((npc.Definition.Portrait, (int)npc.Rating));
            }

            var colleagues = new List<(Sprite icon, int rating)>(_roster.Colleagues.Count);
            for (var i = 0; i < _roster.Colleagues.Count; i++)
            {
                var npc = _roster.Colleagues[i];
                colleagues.Add((npc.Definition.Portrait, (int)npc.Rating));
            }

            _hud.SetNpcLists(students, colleagues);
        }

        private static void QuitGame() => Application.Quit();

        public void Dispose() => _disposables.Dispose();
    }
}

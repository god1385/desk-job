using System;
using System.Collections.Generic;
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
        private readonly DayReportView _dayReport;
        private readonly DayJournal _journal;
        private readonly TeacherAvatarView _avatar;
        private readonly IntroAnimationView _introAnimation;
        private readonly GameTimeService _time;
        private readonly GameStatsService _stats;
        private readonly WeekLoopController _week;
        private readonly ActiveConflictService _conflicts;
        private readonly NpcRoster _roster;
        private readonly GameLoopConfig _config;
        private readonly CompositeDisposable _disposables = new();

        private bool _sessionStarted;

        public HudPresenter(
            HudView hud,
            MainMenuView mainMenu,
            GenderSelectView genderSelect,
            SaturdaySummaryView saturdaySummary,
            DayReportView dayReport,
            DayJournal journal,
            TeacherAvatarView avatar,
            IntroAnimationView introAnimation,
            GameTimeService time,
            GameStatsService stats,
            WeekLoopController week,
            ActiveConflictService conflicts,
            NpcRoster roster,
            GameLoopConfig config)
        {
            _hud = hud;
            _mainMenu = mainMenu;
            _genderSelect = genderSelect;
            _saturdaySummary = saturdaySummary;
            _dayReport = dayReport;
            _journal = journal;
            _avatar = avatar;
            _introAnimation = introAnimation;
            _time = time;
            _stats = stats;
            _week = week;
            _conflicts = conflicts;
            _roster = roster;
            _config = config;
        }

        public void Initialize()
        {
            Application.runInBackground = true;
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

            Observable.CombineLatest(
                    _time.CurrentTotalSeconds,
                    _week.CurrentDay,
                    _week.CampaignWeek,
                    (_, __, ___) => Unit.Default)
                .Subscribe(_ => RefreshTimeLabel())
                .AddTo(_disposables);

            Observable.CombineLatest(
                    _stats.Students,
                    _stats.Colleagues,
                    _stats.Parents,
                    _stats.Administration,
                    _stats.Partners,
                    (s, c, p, a, r) => (s, c, p, a, r))
                .Subscribe(tuple =>
                {
                    var values = new[] { tuple.s, tuple.c, tuple.p, tuple.a, tuple.r };
                    for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
                    {
                        var faction = ReputationFactions.DisplayOrder[i];
                        _hud.SetReputation(faction, values[i], _stats.MaxReputation);
                        _hud.RefreshNpcRatings(faction, Collect(_roster.OfKind(SubjectMapping.ToCharacterKind(faction))));
                    }
                })
                .AddTo(_disposables);

            _stats.Health.Subscribe(hp => _hud.SetHealth(hp, _stats.MaxHealth)).AddTo(_disposables);
            _time.Speed.Subscribe(_hud.SetSpeedHighlight).AddTo(_disposables);
            _time.UserPaused.Subscribe(_hud.SetPauseHighlight).AddTo(_disposables);
            _hud.SubjectTabClicked.Subscribe(_hud.SetSubjectTab).AddTo(_disposables);

            _conflicts.ActiveChanged.Subscribe(_ => RefreshConflictTracker()).AddTo(_disposables);

            _week.IsDayReport.Subscribe(isReport =>
            {
                if (!isReport)
                {
                    _dayReport.Hide();
                    return;
                }

                _dayReport.Show(BuildChoiceRows(), BuildDayTotals());
            }).AddTo(_disposables);

            _dayReport.ContinueClicked.Subscribe(_ => _week.CompleteDayReport()).AddTo(_disposables);

            _week.IsSaturdaySummary.Subscribe(isSummary =>
            {
                if (!isSummary)
                {
                    _saturdaySummary.Hide();
                    return;
                }

                var factionLines = new string[ReputationFactions.Count];
                for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
                {
                    var faction = ReputationFactions.DisplayOrder[i];
                    factionLines[i] = Scale(_stats.Reputation(faction).Value, _stats.ReputationDelta(faction));
                }

                _saturdaySummary.Show(
                    factionLines,
                    _stats.Health.Value.ToString(),
                    _stats.WeekScore.Value.ToString(),
                    (-_stats.WeekPenalty.Value).ToString(),
                    _stats.WeekRating.Value.ToString(),
                    ReadinessScale.GradeCaption((ReadinessLevel)_stats.ReadinessLevel.Value));
            }).AddTo(_disposables);

            _saturdaySummary.ContinueClicked.Subscribe(_ =>
            {
                _week.ContinueFromSaturday();
                RefreshNpcList();
            }).AddTo(_disposables);
        }

        private List<(string title, string result)> BuildChoiceRows()
        {
            var rows = new List<(string title, string result)>(_journal.Entries.Count);
            for (var i = 0; i < _journal.Entries.Count; i++)
            {
                var entry = _journal.Entries[i];
                var title = string.IsNullOrEmpty(entry.Choice)
                    ? entry.Title
                    : $"{entry.Title} — {entry.Choice}";
                rows.Add((title, StatConsequenceFormatter.Format(entry.Applied)));
            }

            if (rows.Count == 0)
                rows.Add(("За день выборов не было", string.Empty));

            return rows;
        }

        private string BuildDayTotals()
        {
            var lines = new System.Text.StringBuilder();
            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
            {
                var faction = ReputationFactions.DisplayOrder[i];
                if (i > 0)
                    lines.Append('\n');

                lines.Append(SubjectMapping.DisplayName(faction));
                lines.Append(' ');
                lines.Append(Scale(_stats.Reputation(faction).Value, _stats.DayReputationDelta(faction)));
            }

            lines.Append('\n');
            lines.Append(SubjectMapping.HealthCaption);
            lines.Append(' ');
            lines.Append(_stats.Health.Value);
            lines.Append('/');
            lines.Append(_stats.MaxHealth);
            lines.Append(" (");
            if (_stats.DayHealthDelta > 0)
                lines.Append('+');
            lines.Append(_stats.DayHealthDelta);
            lines.Append(')');
            return lines.ToString();
        }

        private static string Scale(int value, int delta) =>
            $"{value} ({(delta > 0 ? "+" : string.Empty)}{delta})";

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

            _time.SetMenuPaused(true);
            _mainMenu.Show();
        }

        private void ResumeSession()
        {
            _mainMenu.Hide();
            _time.SetMenuPaused(false);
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
            _hud.SetTimeLabel(
                $"Н{_week.CampaignWeek.Value} {_hud.DayShortName(_week.CurrentDay.Value)}. {t.Hour:00}:{t.Minute:00}");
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
            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
            {
                var faction = ReputationFactions.DisplayOrder[i];
                var kind = SubjectMapping.ToCharacterKind(faction);
                _hud.SetNpcList(faction, Collect(_roster.OfKind(kind)));
            }
        }

        private static List<(Sprite icon, int rating)> Collect(
            IReadOnlyReactiveCollection<NpcRuntimeState> npcs)
        {
            var list = new List<(Sprite icon, int rating)>(npcs.Count);
            for (var i = 0; i < npcs.Count; i++)
            {
                var npc = npcs[i];
                list.Add((npc.Definition.Portrait, (int)npc.Rating));
            }

            return list;
        }

        private static void QuitGame() => Application.Quit();

        public void Dispose() => _disposables.Dispose();
    }
}

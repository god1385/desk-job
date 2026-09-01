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

namespace Desk.Core.Actions
{
    public class ExtraActionsController : IInitializable, ITickable, IDisposable, IActionBusyGate
    {
        private readonly ExtraActionView _buttons;
        private readonly GradebookSelectionView _gradebookSelection;
        private readonly NpcRoster _roster;
        private readonly GameStatsService _stats;
        private readonly GameTimeService _time;
        private readonly GameLoopConfig _config;
        private readonly ActiveConflictService _conflicts;
        private readonly CompositeDisposable _disposables = new();
        private readonly ReactiveProperty<bool> _isBusy = new(false);

        private readonly int[] _cooldownReadyAtMinutes = new int[4];

        private ExtraActionType _activeType;
        private string _selectedNpcId;
        private float _castElapsedSeconds;
        private int _castDurationGameMinutes;
        private bool _casting;
        private bool _awaitingTarget;

        public ExtraActionsController(
            ExtraActionView buttons,
            GradebookSelectionView gradebookSelection,
            NpcRoster roster,
            GameStatsService stats,
            GameTimeService time,
            GameLoopConfig config,
            ActiveConflictService conflicts)
        {
            _buttons = buttons;
            _gradebookSelection = gradebookSelection;
            _roster = roster;
            _stats = stats;
            _time = time;
            _config = config;
            _conflicts = conflicts;
        }

        public bool IsBusy => _isBusy.Value;
        public IReadOnlyReactiveProperty<bool> IsBusyProperty => _isBusy;

        public void Initialize()
        {
            _buttons.TeaButton.Clicked.Subscribe(_ => RequestTea()).AddTo(_disposables);
            _buttons.PlanningButton.Clicked.Subscribe(_ => RequestPlanning()).AddTo(_disposables);
            _buttons.GradebookButton.Clicked.Subscribe(_ => RequestGradebook()).AddTo(_disposables);
            _gradebookSelection.TargetSelected.Subscribe(OnTargetSelected).AddTo(_disposables);
            _gradebookSelection.Cancelled.Subscribe(_ => CancelSelection()).AddTo(_disposables);
            _conflicts.IsShellOpen.Subscribe(_ => RefreshButtonVisuals()).AddTo(_disposables);

            for (var i = 0; i < _cooldownReadyAtMinutes.Length; i++)
                _cooldownReadyAtMinutes[i] = 0;

            RefreshButtonVisuals();
        }

        public void RequestTea()
        {
            if (!CanStart(ExtraActionType.Tea))
                return;

            BeginCast(ExtraActionType.Tea, _config.TeaDurationGameMinutes);
        }

        public void RequestPlanning()
        {
            if (!CanStart(ExtraActionType.Planning))
                return;

            BeginCast(ExtraActionType.Planning, _config.PlanningDurationGameMinutes);
        }

        public void RequestGradebook()
        {
            if (!CanStart(ExtraActionType.Gradebook))
                return;

            _activeType = ExtraActionType.Gradebook;
            _awaitingTarget = true;
            _isBusy.Value = true;
            _time.SetPaused(true);

            var targets = new List<(string id, Sprite icon, int rating)>(_roster.Students.Count);
            for (var i = 0; i < _roster.Students.Count; i++)
            {
                var student = _roster.Students[i];
                targets.Add((student.Definition.Id, student.Definition.Portrait, (int)student.Rating));
            }

            _gradebookSelection.Show("Ведомость: выберите ученика", targets);
            RefreshButtonVisuals();
        }

        private bool CanStart(ExtraActionType type) =>
            !_isBusy.Value &&
            !_conflicts.IsShellOpen.Value &&
            !IsOnCooldown(type);

        private bool IsOnCooldown(ExtraActionType type) =>
            _time.CurrentTotalMinutes < _cooldownReadyAtMinutes[(int)type];

        private void OnTargetSelected(string npcId)
        {
            if (!_awaitingTarget)
                return;

            _selectedNpcId = npcId;
            _awaitingTarget = false;
            _gradebookSelection.Hide();
            _time.SetPaused(false);
            BeginCast(ExtraActionType.Gradebook, _config.GradebookDurationGameMinutes);
        }

        private void CancelSelection()
        {
            if (!_awaitingTarget)
                return;

            _time.SetPaused(false);
            _awaitingTarget = false;
            _activeType = ExtraActionType.None;
            _selectedNpcId = null;
            _isBusy.Value = false;
            _gradebookSelection.Hide();
            RefreshButtonVisuals();
        }

        private void BeginCast(ExtraActionType type, int durationGameMinutes)
        {
            _activeType = type;
            _castDurationGameMinutes = durationGameMinutes;
            _castElapsedSeconds = 0f;
            _casting = true;
            _isBusy.Value = true;
            _time.SetPaused(true);
            _buttons.GetButton(type).SetCastProgress(0f);
            RefreshButtonVisuals();
        }

        public void Tick()
        {
            if (_casting)
            {
                TickCast();
                return;
            }

            RefreshCooldownVisuals();
        }

        private void TickCast()
        {
            _castElapsedSeconds += UnityEngine.Time.deltaTime;
            var duration = UnityEngine.Mathf.Max(0.01f, _config.ActionProgressRealSeconds);
            var progress = UnityEngine.Mathf.Clamp01(_castElapsedSeconds / duration);
            _buttons.GetButton(_activeType).SetCastProgress(progress);

            if (progress < 1f)
                return;

            CompleteCast();
        }

        private void CompleteCast()
        {
            _time.AdvanceMinutes(_castDurationGameMinutes);
            ApplyEffects();

            _cooldownReadyAtMinutes[(int)_activeType] =
                _time.CurrentTotalMinutes + _config.ActionCooldownGameMinutes;

            _casting = false;
            _activeType = ExtraActionType.None;
            _selectedNpcId = null;
            _castElapsedSeconds = 0f;
            _isBusy.Value = false;
            _time.SetPaused(false);
            RefreshButtonVisuals();
        }

        private void ApplyEffects()
        {
            switch (_activeType)
            {
                case ExtraActionType.Tea:
                    _stats.ApplyReputation(ReputationFaction.Colleagues, 1);
                    break;
                case ExtraActionType.Gradebook:
                    _roster.GetById(_selectedNpcId).RaiseRating();
                    _stats.ApplyReputation(ReputationFaction.Students, 1);
                    break;
                case ExtraActionType.Planning:
                    _stats.ApplyReputation(ReputationFaction.Administration, 1);
                    _stats.ApplyHealth(-1);
                    break;
            }
        }

        private void RefreshButtonVisuals()
        {
            RefreshButton(ExtraActionType.Tea);
            RefreshButton(ExtraActionType.Planning);
            RefreshButton(ExtraActionType.Gradebook);
        }

        private void RefreshCooldownVisuals()
        {
            if (_isBusy.Value)
                return;

            RefreshButton(ExtraActionType.Tea);
            RefreshButton(ExtraActionType.Planning);
            RefreshButton(ExtraActionType.Gradebook);
        }

        private void RefreshButton(ExtraActionType type)
        {
            var button = _buttons.GetButton(type);

            if (_casting && _activeType == type)
                return;

            if (_isBusy.Value || _conflicts.IsShellOpen.Value)
            {
                if (IsOnCooldown(type))
                    button.SetCooldownProgress(CooldownProgress(type));
                else
                    button.SetLocked();
                return;
            }

            if (IsOnCooldown(type))
            {
                button.SetCooldownProgress(CooldownProgress(type));
                return;
            }

            button.SetReady();
        }

        private float CooldownProgress(ExtraActionType type)
        {
            var readyAt = _cooldownReadyAtMinutes[(int)type];
            var startAt = readyAt - _config.ActionCooldownGameMinutes;
            var current = _time.CurrentTotalMinutes;
            if (current <= startAt)
                return 0f;

            return UnityEngine.Mathf.Clamp01((current - startAt) / (float)_config.ActionCooldownGameMinutes);
        }

        public void Dispose()
        {
            _disposables.Dispose();
            _isBusy.Dispose();
        }
    }
}

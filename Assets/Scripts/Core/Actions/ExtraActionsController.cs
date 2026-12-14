using System;
using System.Collections.Generic;
using Desk.Core.Characters;
using Desk.Core.Conflict;
using Desk.Core.Evening;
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
        private static readonly ExtraActionType[] AllTypes =
        {
            ExtraActionType.Tea,
            ExtraActionType.Planning,
            ExtraActionType.Gradebook,
            ExtraActionType.Feedback,
            ExtraActionType.PhoneCall,
            ExtraActionType.JointEvent,
            ExtraActionType.ProjectPrep
        };

        private readonly ExtraActionView _buttons;
        private readonly GradebookSelectionView _gradebookSelection;
        private readonly ActionBusyView _busyView;
        private readonly NpcRoster _roster;
        private readonly GameStatsService _stats;
        private readonly GameTimeService _time;
        private readonly GameLoopConfig _config;
        private readonly ActiveConflictService _conflicts;
        private readonly WeekLoopController _week;
        private readonly EveningCarryover _carryover;
        private readonly CompositeDisposable _disposables = new();
        private readonly ReactiveProperty<bool> _isBusy = new(false);

        private ExtraActionType _activeType;
        private string _selectedNpcId;
        private float _castElapsedSeconds;
        private int _castDurationGameMinutes;
        private int _cooldownUntilGameSeconds;
        private bool _casting;
        private bool _awaitingTarget;

        public ExtraActionsController(
            ExtraActionView buttons,
            GradebookSelectionView gradebookSelection,
            ActionBusyView busyView,
            NpcRoster roster,
            GameStatsService stats,
            GameTimeService time,
            GameLoopConfig config,
            ActiveConflictService conflicts,
            WeekLoopController week,
            EveningCarryover carryover)
        {
            _buttons = buttons;
            _gradebookSelection = gradebookSelection;
            _busyView = busyView;
            _roster = roster;
            _stats = stats;
            _time = time;
            _config = config;
            _conflicts = conflicts;
            _week = week;
            _carryover = carryover;
        }

        public bool IsBusy => _isBusy.Value;
        public IReadOnlyReactiveProperty<bool> IsBusyProperty => _isBusy;

        public void Initialize()
        {
            Bind(ExtraActionType.Tea);
            Bind(ExtraActionType.Planning);
            Bind(ExtraActionType.Gradebook);
            Bind(ExtraActionType.Feedback);
            Bind(ExtraActionType.PhoneCall);
            Bind(ExtraActionType.JointEvent);
            Bind(ExtraActionType.ProjectPrep);
            _gradebookSelection.TargetSelected.Subscribe(OnTargetSelected).AddTo(_disposables);
            _gradebookSelection.Cancelled.Subscribe(_ => CancelSelection()).AddTo(_disposables);
            _conflicts.IsShellOpen.Subscribe(_ => RefreshButtonVisuals()).AddTo(_disposables);
            _stats.Health.Subscribe(_ => RefreshButtonVisuals()).AddTo(_disposables);
            _week.IsPlaying.Subscribe(playing =>
            {
                if (playing)
                {
                    _cooldownUntilGameSeconds = 0;
                }
                else
                {
                    // Day/evening transition must not leave system pause or busy gate stuck.
                    AbortBusyState();
                }

                RefreshButtonVisuals();
            }).AddTo(_disposables);
            _time.CurrentTotalSeconds.Subscribe(_ =>
            {
                if (_cooldownUntilGameSeconds > 0)
                    RefreshButtonVisuals();
            }).AddTo(_disposables);
            RefreshButtonVisuals();
        }

        private void Bind(ExtraActionType type)
        {
            var button = _buttons.GetButton(type);
            if (button == null)
                return;

            button.Clicked.Subscribe(_ => OnClicked(type)).AddTo(_disposables);
        }

        private void OnClicked(ExtraActionType type)
        {
            if (_casting && _activeType == type)
            {
                CancelCast();
                return;
            }

            switch (type)
            {
                case ExtraActionType.Tea:
                    RequestTargeted(type, "Чай: выберите коллегу", _roster.Colleagues);
                    return;
                case ExtraActionType.Planning:
                    RequestTargeted(type, "Планирование: выберите администрацию", _roster.Administration);
                    return;
                case ExtraActionType.Gradebook:
                    RequestTargeted(type, "Журнал: выберите ученика", _roster.Students);
                    return;
                case ExtraActionType.Feedback:
                    RequestTargeted(type, "Обратная связь: выберите родителя", _roster.Parents);
                    return;
                case ExtraActionType.JointEvent:
                    RequestTargeted(type, "Мероприятие: выберите партнёра", _roster.Partners);
                    return;
                case ExtraActionType.PhoneCall:
                case ExtraActionType.ProjectPrep:
                    RequestImmediate(type);
                    return;
            }
        }

        private void RequestTargeted(
            ExtraActionType type,
            string title,
            IReadOnlyReactiveCollection<NpcRuntimeState> npcs)
        {
            if (!CanStart())
                return;

            _activeType = type;
            _awaitingTarget = true;
            _isBusy.Value = true;
            _time.SetPaused(true);
            _gradebookSelection.Show(title, CollectTargets(npcs));
            RefreshButtonVisuals();
        }

        private void RequestImmediate(ExtraActionType type)
        {
            if (!CanStart())
                return;

            BeginCast(type, DurationFor(type));
        }

        private bool OnCooldown =>
            _cooldownUntilGameSeconds > 0 &&
            _time.CurrentTotalSeconds.Value < _cooldownUntilGameSeconds;

        private bool CanStart() =>
            !_isBusy.Value &&
            !OnCooldown &&
            _week.IsPlaying.Value &&
            !_conflicts.IsShellOpen.Value &&
            !_stats.IsExhausted;

        private void OnTargetSelected(string npcId)
        {
            if (!_awaitingTarget)
                return;

            _selectedNpcId = npcId;
            _awaitingTarget = false;
            _gradebookSelection.Hide();
            _time.SetPaused(false);
            BeginCast(_activeType, DurationFor(_activeType));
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

        /// <summary>
        /// Clears cast/picker and releases system pause when the school day is no longer active.
        /// </summary>
        private void AbortBusyState()
        {
            if (_awaitingTarget)
            {
                _awaitingTarget = false;
                _gradebookSelection.Hide();
            }

            if (_casting)
                ResetCastState();
            else
            {
                _activeType = ExtraActionType.None;
                _selectedNpcId = null;
                _isBusy.Value = false;
            }

            _time.SetPaused(false);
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
            _busyView.Show(ActionCaption(type));
            _busyView.SetRemaining(_config.ActionProgressRealSeconds);
            RefreshButtonVisuals();
        }

        public void Tick()
        {
            if (_casting)
                TickCast();
        }

        private void TickCast()
        {
            if (_time.UserPaused.Value || _time.MenuPaused.Value)
                return;

            _castElapsedSeconds += UnityEngine.Time.deltaTime;
            var duration = UnityEngine.Mathf.Max(0.01f, _config.ActionProgressRealSeconds);
            _busyView.SetRemaining(duration - _castElapsedSeconds);
            var progress = UnityEngine.Mathf.Clamp01(_castElapsedSeconds / duration);
            _buttons.GetButton(_activeType).SetCastProgress(progress);

            if (progress < 1f)
                return;

            CompleteCast();
        }

        private void CompleteCast()
        {
            ApplyEffects();
            var minutes = _castDurationGameMinutes;
            ResetCastState();
            _time.AdvanceMinutes(minutes);
            _cooldownUntilGameSeconds = _time.CurrentTotalSeconds.Value +
                                       _config.ExtraActionCooldownGameMinutes * 60;
            _time.SetPaused(false);
            RefreshButtonVisuals();
        }

        private void CancelCast()
        {
            if (!_casting)
                return;

            ResetCastState();
            _time.SetPaused(false);
            RefreshButtonVisuals();
        }

        private void ResetCastState()
        {
            _casting = false;
            _activeType = ExtraActionType.None;
            _selectedNpcId = null;
            _castElapsedSeconds = 0f;
            _isBusy.Value = false;
            _busyView.Hide();
        }

        private static string ActionCaption(ExtraActionType type) => type switch
        {
            ExtraActionType.Tea => "пьёт чай с коллегой",
            ExtraActionType.Planning => "планирует с администрацией",
            ExtraActionType.Gradebook => "заполняет журнал",
            ExtraActionType.Feedback => "говорит с родителем",
            ExtraActionType.PhoneCall => "звонит родителю",
            ExtraActionType.JointEvent => "проводит мероприятие с партнёром",
            ExtraActionType.ProjectPrep => "готовит проект с партнёром",
            _ => "занят делом"
        };

        private void ApplyEffects()
        {
            switch (_activeType)
            {
                case ExtraActionType.PhoneCall:
                    _stats.ApplyReputation(ReputationFaction.Parents, 1);
                    _stats.ApplyHealth(-1);
                    return;
                case ExtraActionType.ProjectPrep:
                    _stats.ApplyReputation(ReputationFaction.Partners, 1);
                    _stats.ApplyHealth(-1);
                    return;
                case ExtraActionType.Gradebook:
                    ApplyTargeted();
                    _carryover.ConsumeStudentFreeAction();
                    return;
                default:
                    ApplyTargeted();
                    return;
            }
        }

        private void ApplyTargeted()
        {
            var npc = _roster.GetById(_selectedNpcId);
            if (npc == null)
                return;

            npc.RaiseRating();
            _stats.ApplyReputation(SubjectMapping.ToFaction(npc.Definition.Kind), 1);
        }

        private int DurationFor(ExtraActionType type) => type switch
        {
            ExtraActionType.Tea => _config.TeaDurationGameMinutes,
            ExtraActionType.Gradebook => _carryover.FirstStudentActionFree
                ? 0
                : _config.GradebookDurationGameMinutes,
            ExtraActionType.Planning => _config.PlanningDurationGameMinutes,
            ExtraActionType.Feedback => _config.FeedbackDurationGameMinutes,
            ExtraActionType.PhoneCall => _config.PhoneCallDurationGameMinutes,
            ExtraActionType.JointEvent => _config.JointEventDurationGameMinutes,
            ExtraActionType.ProjectPrep => _config.ProjectPrepDurationGameMinutes,
            _ => 0
        };

        private static List<(string id, Sprite icon, int rating)> CollectTargets(
            IReadOnlyReactiveCollection<NpcRuntimeState> npcs)
        {
            var targets = new List<(string id, Sprite icon, int rating)>(npcs.Count);
            for (var i = 0; i < npcs.Count; i++)
            {
                var npc = npcs[i];
                targets.Add((npc.Definition.Id, npc.Definition.Portrait, (int)npc.Rating));
            }

            return targets;
        }

        private void RefreshButtonVisuals()
        {
            if (_cooldownUntilGameSeconds > 0 && !OnCooldown)
                _cooldownUntilGameSeconds = 0;

            for (var i = 0; i < AllTypes.Length; i++)
                RefreshButton(AllTypes[i]);
        }

        private void RefreshButton(ExtraActionType type)
        {
            var button = _buttons.GetButton(type);
            if (button == null)
                return;

            if (_casting && _activeType == type)
                return;

            if (_isBusy.Value || !_week.IsPlaying.Value || _conflicts.IsShellOpen.Value || _stats.IsExhausted)
            {
                button.SetLocked();
                return;
            }

            if (OnCooldown)
            {
                var total = Mathf.Max(1, _config.ExtraActionCooldownGameMinutes * 60);
                var remaining = (_cooldownUntilGameSeconds - _time.CurrentTotalSeconds.Value) / (float)total;
                button.SetCooldownProgress(remaining);
                return;
            }

            button.SetReady();
        }

        public void Dispose()
        {
            _disposables.Dispose();
            _isBusy.Dispose();
        }
    }
}

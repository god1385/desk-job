using System;
using System.Collections.Generic;
using Desk.Core.Actions;
using Desk.Core.Characters;
using Desk.Core.Conflict;
using Desk.Core.GameLoop;
using Desk.Core.Stats;
using UniRx;
using UnityEngine;
using Zenject;

namespace Desk.Core.Evening
{
    public class EveningController : IInitializable, IDisposable
    {
        private readonly IEveningView _view;
        private readonly EveningActionCatalog _actions;
        private readonly WeekLoopController _week;
        private readonly GameStatsService _stats;
        private readonly NpcRoster _roster;
        private readonly GradebookSelectionView _selection;
        private readonly EveningCarryover _carryover;
        private readonly GameLoopConfig _config;
        private readonly CompositeDisposable _disposables = new();

        private int _tokens;
        private bool _slept;
        private bool _awaitingColleague;
        private bool _awaitingProjectFaction;

        public EveningController(
            IEveningView view,
            EveningActionCatalog actions,
            WeekLoopController week,
            GameStatsService stats,
            NpcRoster roster,
            GradebookSelectionView selection,
            EveningCarryover carryover,
            GameLoopConfig config)
        {
            _view = view;
            _actions = actions;
            _week = week;
            _stats = stats;
            _roster = roster;
            _selection = selection;
            _carryover = carryover;
            _config = config;
        }

        public void Initialize()
        {
            _week.IsEvening.Subscribe(OnEveningFlag).AddTo(_disposables);
            _view.ActionClicked.Subscribe(OnActionClicked).AddTo(_disposables);
            _view.FinishedClicked.Subscribe(_ => Finish()).AddTo(_disposables);
            _view.ProjectFactionSelected.Subscribe(OnProjectFactionSelected).AddTo(_disposables);
            _view.SelectionDismissed.Subscribe(_ => DismissPending()).AddTo(_disposables);
            _selection.TargetSelected.Subscribe(OnColleagueSelected).AddTo(_disposables);
            _selection.Cancelled.Subscribe(_ => OnColleagueCancelled()).AddTo(_disposables);
        }

        private void OnEveningFlag(bool isEvening)
        {
            if (!isEvening)
            {
                _view.Hide();
                return;
            }

            Begin();
        }

        private void Begin()
        {
            _tokens = _config.EveningTokens;
            _slept = false;
            _awaitingColleague = false;
            _awaitingProjectFaction = false;
            _carryover.BeginEvening(_stats.Health.Value);

            var finishLabel = _week.PeekNextDay() == SchoolWeekDay.Saturday
                ? "К итогам недели"
                : "К следующему дню";

            _view.Show(_tokens, finishLabel, _week.Gender.Value == TeacherGender.Male);
            RefreshStats();
            RefreshActions();
        }

        private void OnActionClicked(EveningActionType type)
        {
            if (_awaitingColleague || _awaitingProjectFaction)
                return;

            if (type == EveningActionType.Sleep && _slept)
                return;

            if (_tokens < _actions.Get(type).TokenCost)
            {
                _view.ShowNotice(EveningNotice.NotEnoughTime);
                return;
            }

            switch (type)
            {
                case EveningActionType.Sleep:
                    Spend(type);
                    _slept = true;
                    _carryover.MarkRest();
                    _stats.ApplyHealth(_config.EveningSleepHealth);
                    _view.SetStatus("Сон: здоровье +2");
                    _view.ShowNotice(EveningNotice.Slept);
                    RefreshStats();
                    break;
                case EveningActionType.PrepareLessons:
                    Spend(type);
                    _carryover.MarkPrepareLessons();
                    _stats.ApplyReputation(ReputationFaction.Administration, 1);
                    _view.SetStatus("Уроки подготовлены: администрация +1");
                    _view.ShowNotice(EveningNotice.Done);
                    RefreshStats();
                    break;
                case EveningActionType.CallColleague:
                    BeginColleaguePick();
                    break;
                case EveningActionType.Leisure:
                    Spend(type);
                    _carryover.MarkRest();
                    _stats.ApplyHealth(_config.EveningLeisureHealth);
                    _view.SetStatus("Досуг: здоровье +1");
                    _view.ShowNotice(EveningNotice.Done);
                    RefreshStats();
                    break;
                case EveningActionType.ExtraProject:
                    BeginProjectPick();
                    break;
            }

            RefreshActions();
        }

        private void BeginColleaguePick()
        {
            _awaitingColleague = true;
            _view.SetAwaitingChoice(true);
            _selection.Show("Позвонить коллеге", Collect(_roster.Colleagues));
            RefreshActions();
        }

        private void OnColleagueSelected(string npcId)
        {
            if (!_awaitingColleague)
                return;

            var npc = _roster.GetById(npcId);
            if (npc == null)
                return;

            _awaitingColleague = false;
            _selection.Hide();
            _view.SetAwaitingChoice(false);
            Spend(EveningActionType.CallColleague);
            npc.RaiseRating();
            _view.SetStatus("Звонок коллеге: личные отношения +1");
            _view.ShowNotice(EveningNotice.Done);
            RefreshStats();
            RefreshActions();
        }

        private void OnColleagueCancelled()
        {
            if (!_awaitingColleague)
                return;

            _awaitingColleague = false;
            _selection.Hide();
            _view.SetAwaitingChoice(false);
            RefreshActions();
        }

        private void BeginProjectPick()
        {
            _awaitingProjectFaction = true;
            _view.ShowProjectChoice();
            _view.SetAwaitingChoice(true);
            RefreshActions();
        }

        private void OnProjectFactionSelected(ReputationFaction faction)
        {
            if (!_awaitingProjectFaction)
                return;

            _awaitingProjectFaction = false;
            _view.HideProjectChoice();
            _view.SetAwaitingChoice(false);
            ApplyExtraProject(faction);
        }

        private void DismissPending()
        {
            if (!_awaitingColleague && !_awaitingProjectFaction)
                return;

            _awaitingColleague = false;
            _awaitingProjectFaction = false;
            _selection.Hide();
            _view.HideProjectChoice();
            _view.SetAwaitingChoice(false);
            RefreshActions();
        }

        private void ApplyExtraProject(ReputationFaction faction)
        {
            var healthWasEmpty = _stats.IsExhausted;
            Spend(EveningActionType.ExtraProject);
            _stats.ApplyReputation(faction, 1);
            if (!healthWasEmpty)
                _stats.ApplyHealth(-1);

            var healthNote = healthWasEmpty ? "здоровье уже на нуле" : "здоровье −1";
            _view.SetStatus($"Проект: {SubjectMapping.DisplayName(faction)} +1, {healthNote}");
            _view.ShowNotice(EveningNotice.Done);
            RefreshStats();
            RefreshActions();
        }

        private void Spend(EveningActionType type)
        {
            _tokens -= _actions.Get(type).TokenCost;
            _view.SetTokens(_tokens, _config.EveningTokens);
        }

        private void RefreshStats()
        {
            _view.SetDayScore(_stats.DayScore.Value);
            _view.SetHealth(_stats.Health.Value, _stats.MaxHealth);
            for (var i = 0; i < ReputationFactions.DisplayOrder.Length; i++)
            {
                var faction = ReputationFactions.DisplayOrder[i];
                _view.SetReputation(faction, _stats.Reputation(faction).Value, _stats.MaxReputation);
            }
        }

        private void RefreshActions()
        {
            for (var i = 0; i < _actions.Actions.Count; i++)
            {
                var type = _actions.Actions[i].Type;
                var sleptAgain = type == EveningActionType.Sleep && _slept;
                _view.SetActionEnabled(type, !_awaitingColleague && !_awaitingProjectFaction && !sleptAgain);
            }
        }

        private void Finish()
        {
            if (!_week.IsEvening.Value)
                return;
            if (_awaitingColleague)
            {
                _awaitingColleague = false;
                _selection.Hide();
            }

            _awaitingProjectFaction = false;
            _view.HideProjectChoice();
            _view.SetAwaitingChoice(false);
            ApplyOvernightHealth();
            _view.Hide();
            _week.CompleteEvening();
        }

        /// <summary>
        /// Applies overnight recovery and fatigue: prepare-lessons reduces rest;
        /// unrested low HP or two unrested nights in a row cost extra health.
        /// </summary>
        private void ApplyOvernightHealth()
        {
            var recovery = _config.OvernightHealthRecovery + _carryover.OvernightRecoveryModifier;

            if (_carryover.DidRest)
            {
                _carryover.RegisterRestedNight();
            }
            else
            {
                _carryover.RegisterUnrestedNight();
                if (_carryover.DayEndHealth <= _config.LowHealthThreshold ||
                    _carryover.ConsecutiveUnrestedDays >= 2)
                    recovery -= _config.FatigueHealthLoss;
            }

            _stats.ApplyHealth(recovery);
        }

        private static List<(string id, Sprite icon, int rating)> Collect(
            IReadOnlyReactiveCollection<NpcRuntimeState> npcs)
        {
            var list = new List<(string id, Sprite icon, int rating)>(npcs.Count);
            for (var i = 0; i < npcs.Count; i++)
            {
                var npc = npcs[i];
                list.Add((npc.Definition.Id, npc.Definition.Portrait, (int)npc.Rating));
            }

            return list;
        }

        public void Dispose() => _disposables.Dispose();
    }
}

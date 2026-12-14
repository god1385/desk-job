using System;
using System.Collections.Generic;
using Desk.Core.Actions;
using Desk.Core.Characters;
using Desk.Core.GameLoop;
using Desk.Core.School;
using Desk.Core.Stats;
using Desk.Core.Time;
using UniRx;
using UnityEngine;
using Zenject;

namespace Desk.Core.Conflict
{
    public class ActiveConflict
    {
        public ConflictDefinition Definition { get; }
        public SchoolLocationId LocationId { get; }
        public float RemainingSeconds { get; set; }

        public ActiveConflict(ConflictDefinition definition, SchoolLocationId locationId, float remainingSeconds)
        {
            Definition = definition;
            LocationId = locationId;
            RemainingSeconds = remainingSeconds;
        }
    }

    public class ActiveConflictService : IInitializable, ITickable, IDisposable
    {
        private readonly ConflictCatalogAsset _catalogAsset;
        private readonly WeekLoopController _week;
        private readonly LocationMarkerController _markers;
        private readonly IConflictShellView _shell;
        private readonly GameTimeService _time;
        private readonly NpcRoster _roster;
        private readonly GameStatsService _stats;
        private readonly IConflictCompletionState _completion;
        private readonly IConflictResolver _resolver;
        private readonly GradebookSelectionView _helperPicker;
        private readonly LazyInject<IActionBusyGate> _busyGate;
        private readonly List<ActiveConflict> _active = new();
        private readonly Subject<Unit> _activeChanged = new();
        private readonly ReactiveProperty<bool> _isShellOpen = new(false);
        private readonly CompositeDisposable _disposables = new();

        private IConflictCatalog _catalog;
        private IConflictSpawnSelector _selector;
        private ActiveConflict _opened;
        private int _pendingHelperChoiceIndex = -1;
        private bool _visualsDirty;
        private GameSpeed _speedBeforeShell;
        private bool _speedOverridden;

        public ActiveConflictService(
            ConflictCatalogAsset catalogAsset,
            WeekLoopController week,
            LocationMarkerController markers,
            IConflictShellView shell,
            GameTimeService time,
            NpcRoster roster,
            GameStatsService stats,
            IConflictCompletionState completion,
            IConflictResolver resolver,
            GradebookSelectionView helperPicker,
            LazyInject<IActionBusyGate> busyGate)
        {
            _catalogAsset = catalogAsset;
            _week = week;
            _markers = markers;
            _shell = shell;
            _time = time;
            _roster = roster;
            _stats = stats;
            _completion = completion;
            _resolver = resolver;
            _helperPicker = helperPicker;
            _busyGate = busyGate;
        }

        public IReadOnlyList<ActiveConflict> Active => _active;
        public IObservable<Unit> ActiveChanged => _activeChanged;
        public IReadOnlyReactiveProperty<bool> IsShellOpen => _isShellOpen;

        private bool IsPlayerBusy => _busyGate.Value.IsBusy;

        public void Initialize()
        {
            _catalog = _catalogAsset.CreateCatalog();
            _selector = new ConflictSpawnSelector(_catalog, _completion);

            _week.SetConflictSpawnHandler(TrySpawn);
            _week.SetActivePoolResetHandler(ClearActives);
            _week.SetDayEndingHandler(FailUnresolved);

            _markers.MarkerClicked.Subscribe(OnMarkerClicked).AddTo(_disposables);
            _shell.Closed.Subscribe(_ => CloseShell(false)).AddTo(_disposables);
            _shell.Declined.Subscribe(_ => DeclineOpened()).AddTo(_disposables);
            _shell.ChoiceClicked.Subscribe(OnChoiceClicked).AddTo(_disposables);
            _shell.ParticipantSelected.Subscribe(OnParticipantSelected).AddTo(_disposables);
            _helperPicker.TargetSelected.Subscribe(OnHelperSelected).AddTo(_disposables);
            _helperPicker.Cancelled.Subscribe(_ => CancelHelperPick()).AddTo(_disposables);
        }

        public void Tick()
        {
            if (_week.IsPlaying.Value && !_time.IsPaused.Value)
                TickTimers();

            if (_opened != null)
                _shell.SetTimer(_opened.RemainingSeconds);

            FlushVisuals();
        }

        private void TickTimers()
        {
            var delta = UnityEngine.Mathf.Min(UnityEngine.Time.deltaTime, GameTimeService.MaxFrameSeconds);
            for (var i = _active.Count - 1; i >= 0; i--)
            {
                if (i >= _active.Count)
                    continue;

                var conflict = _active[i];
                conflict.RemainingSeconds -= delta;

                if (conflict.RemainingSeconds > 0f)
                    continue;

                if (conflict == _opened)
                    FailOpened();
                else
                    ExpireConflict(conflict);
            }
        }

        /// <summary>
        /// Drops every active conflict and closes the shell. Used when a campaign week starts.
        /// </summary>
        public void ClearActives()
        {
            if (_opened != null)
                CloseShell(false);

            _active.Clear();
            RequestVisuals();
        }

        private void ExpireConflict(ActiveConflict conflict)
        {
            _resolver.Fail(conflict.Definition, _stats);
            _active.Remove(conflict);
            RequestVisuals();
        }

        private void FailOpened()
        {
            _resolver.Fail(_opened.Definition, _stats);
            CloseShell(true);
        }

        private void DeclineOpened()
        {
            if (_opened == null)
                return;

            FailOpened();
        }

        public void OpenFromTracker(int index)
        {
            if (_isShellOpen.Value || IsPlayerBusy)
                return;

            if (index < 0 || index >= _active.Count)
                return;

            OpenShell(_active[index]);
        }

        private void FailUnresolved()
        {
            if (_opened != null)
                CloseShell(false);

            // One PublishAll after the whole pool fails — avoids HUD rebuild storms at day end.
            _stats.BeginBatch();
            try
            {
                for (var i = 0; i < _active.Count; i++)
                    _resolver.Fail(_active[i].Definition, _stats);
            }
            finally
            {
                _stats.EndBatch();
            }

            _active.Clear();
            RequestVisuals();
        }

        private void TrySpawn()
        {
            var definition = _selector.Select(
                _week.CurrentDay.Value,
                _time.CurrentTime,
                _week.CampaignWeek.Value,
                IsSlotFree);
            if (definition == null)
                return;

            _active.Add(new ActiveConflict(
                definition,
                definition.ResolvedLocationId,
                definition.ReactionSeconds));
            if (definition.IsOneShot)
                _completion.MarkCompleted(definition.Id);

            RequestVisuals();
        }

        private bool IsSlotFree(ConflictDefinition conflict)
        {
            var locationId = conflict.ResolvedLocationId;
            for (var i = 0; i < _active.Count; i++)
            {
                if (_active[i].Definition.Id == conflict.Id || _active[i].LocationId == locationId)
                    return false;
            }

            return true;
        }

        private void OnMarkerClicked(string conflictId)
        {
            if (_isShellOpen.Value || IsPlayerBusy)
                return;

            for (var i = 0; i < _active.Count; i++)
            {
                if (_active[i].Definition.Id != conflictId)
                    continue;

                OpenShell(_active[i]);
                return;
            }
        }

        private void OpenShell(ActiveConflict conflict)
        {
            _opened = conflict;
            _isShellOpen.Value = true;
            if (!_speedOverridden)
            {
                _speedBeforeShell = _time.Speed.Value;
                _speedOverridden = true;
            }

            _time.SetSpeed(GameSpeed.X1);

            var locationName =
                $"{conflict.Definition.LocationDisplayName} · {SubjectMapping.DisplayName(conflict.Definition.Subject)}";
            PlaySfx(conflict.Definition.Sfx);

            if (conflict.Definition.PanelType == ConflictPanelType.Participant)
            {
                _shell.ShowParticipant(
                    conflict.Definition.Title,
                    locationName,
                    conflict.Definition.Description,
                    conflict.Definition.Illustration,
                    BuildParticipantCards(conflict.Definition));
            }
            else
            {
                var choices = new List<ConflictChoiceViewData>(conflict.Definition.Choices.Count);
                for (var i = 0; i < conflict.Definition.Choices.Count; i++)
                {
                    var choice = conflict.Definition.Choices[i];
                    choices.Add(ConflictChoiceViewData.FromChoice(
                        choice,
                        IsChoiceAvailable(choice),
                        _stats.PreviewConflictConsequences(choice.Consequences)));
                }

                _shell.ShowStandard(
                    conflict.Definition.Title,
                    locationName,
                    conflict.Definition.Description,
                    conflict.Definition.Illustration,
                    choices);
            }

            _shell.SetTimer(conflict.RemainingSeconds);
        }

        private bool IsChoiceAvailable(ConflictChoice choice) =>
            !choice.Helper.IsRequired || _roster.HasMatch(choice.Helper);

        private List<ConflictParticipantCardData> BuildParticipantCards(ConflictDefinition conflict)
        {
            var source = _roster.OfKind(SubjectMapping.ToCharacterKind(conflict.ParticipantType));

            var cards = new List<ConflictParticipantCardData>(source.Count);
            for (var i = 0; i < source.Count; i++)
                cards.Add(new ConflictParticipantCardData(
                    source[i],
                    _stats.PreviewConflictConsequences(conflict.GetParticipantConsequences(source[i].Rating))));

            return cards;
        }

        private void OnChoiceClicked(int index)
        {
            if (_opened == null || _pendingHelperChoiceIndex >= 0)
                return;

            if (index < 0 || index >= _opened.Definition.Choices.Count)
                return;

            var choice = _opened.Definition.Choices[index];
            if (!IsChoiceAvailable(choice))
                return;

            if (choice.Helper.IsRequired)
            {
                BeginHelperPick(index);
                return;
            }

            var definition = _opened.Definition;
            _resolver.ResolveStandard(definition, choice, _stats);
            CloseShell(true);
        }

        private void BeginHelperPick(int choiceIndex)
        {
            _pendingHelperChoiceIndex = choiceIndex;
            var helper = _opened.Definition.Choices[choiceIndex].Helper;
            var matches = _roster.Matching(helper);
            _helperPicker.Show(helper.PickerTitle, CollectHelperTargets(matches));
        }

        private void OnHelperSelected(string npcId)
        {
            if (_opened == null || _pendingHelperChoiceIndex < 0)
                return;

            var npc = _roster.GetById(npcId);
            if (npc == null)
                return;

            npc.RaiseRating();

            var choice = _opened.Definition.Choices[_pendingHelperChoiceIndex];
            _pendingHelperChoiceIndex = -1;
            _helperPicker.Hide();
            _resolver.ResolveStandard(_opened.Definition, choice, _stats);
            CloseShell(true);
        }

        private void CancelHelperPick()
        {
            if (_pendingHelperChoiceIndex < 0)
                return;

            _pendingHelperChoiceIndex = -1;
            _helperPicker.Hide();
        }

        private void OnParticipantSelected(string npcId)
        {
            if (_opened == null)
                return;

            var npc = _roster.GetById(npcId);
            if (npc == null)
                return;

            _resolver.ResolveParticipant(
                _opened.Definition,
                npc.Rating,
                _stats,
                npc.Definition.DisplayName);
            CloseShell(true);
        }

        private void CloseShell(bool removeFromPool)
        {
            if (_speedOverridden)
            {
                _speedOverridden = false;
                _time.SetSpeed(_speedBeforeShell);
            }

            if (_pendingHelperChoiceIndex >= 0)
            {
                _pendingHelperChoiceIndex = -1;
                _helperPicker.Hide();
            }

            if (_opened == null)
            {
                _shell.Hide();
                _isShellOpen.Value = false;
                return;
            }

            if (removeFromPool)
                _active.Remove(_opened);

            _opened = null;
            _isShellOpen.Value = false;
            _shell.Hide();
            RequestVisuals();
        }

        /// <summary>
        /// Applies marker and tracker changes once per frame, after timers and stat updates.
        /// </summary>
        private void FlushVisuals()
        {
            if (!_visualsDirty)
                return;

            _visualsDirty = false;
            RefreshMarkers();
            _activeChanged.OnNext(Unit.Default);
        }

        private void RequestVisuals() => _visualsDirty = true;

        private void RefreshMarkers()
        {
            var markers = new List<(string conflictId, SchoolLocationId locationId, string title)>(_active.Count);
            for (var i = 0; i < _active.Count; i++)
            {
                var conflict = _active[i];
                markers.Add((conflict.Definition.Id, conflict.LocationId, conflict.Definition.Title));
            }

            _markers.Sync(markers);
        }

        private static List<(string id, Sprite icon, int rating)> CollectHelperTargets(
            IReadOnlyList<NpcRuntimeState> npcs)
        {
            var targets = new List<(string id, Sprite icon, int rating)>(npcs.Count);
            for (var i = 0; i < npcs.Count; i++)
            {
                var npc = npcs[i];
                targets.Add((npc.Definition.Id, npc.Definition.Portrait, (int)npc.Rating));
            }

            return targets;
        }

        private static void PlaySfx(AudioClip clip)
        {
            if (clip == null)
                return;

            AudioSource.PlayClipAtPoint(clip, Vector3.zero);
        }

        public void Dispose()
        {
            _disposables.Dispose();
            _activeChanged.Dispose();
            _isShellOpen.Dispose();
        }
    }
}

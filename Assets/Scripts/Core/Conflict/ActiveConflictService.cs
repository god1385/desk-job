using System;
using System.Collections.Generic;
using Desk.Core.Actions;
using Desk.Core.Characters;
using Desk.Core.GameLoop;
using Desk.Core.School;
using Desk.Core.Stats;
using Desk.Core.Time;
using UniRx;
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
        private readonly LazyInject<IActionBusyGate> _busyGate;
        private readonly List<ActiveConflict> _active = new();
        private readonly Subject<Unit> _activeChanged = new();
        private readonly ReactiveProperty<bool> _isShellOpen = new(false);
        private readonly CompositeDisposable _disposables = new();

        private IConflictCatalog _catalog;
        private IConflictSpawnSelector _selector;
        private ActiveConflict _opened;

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

            _markers.MarkerClicked.Subscribe(OnMarkerClicked).AddTo(_disposables);
            _shell.Closed.Subscribe(_ => CloseShell(false)).AddTo(_disposables);
            _shell.Declined.Subscribe(_ => CloseShell(true)).AddTo(_disposables);
            _shell.ChoiceClicked.Subscribe(OnChoiceClicked).AddTo(_disposables);
            _shell.ParticipantSelected.Subscribe(OnParticipantSelected).AddTo(_disposables);
        }

        public void Tick()
        {
            if (_time.UserPaused.Value)
                return;

            var delta = UnityEngine.Time.deltaTime;
            for (var i = _active.Count - 1; i >= 0; i--)
            {
                var conflict = _active[i];
                conflict.RemainingSeconds -= delta;

                if (_opened == conflict)
                    _shell.SetTimer(conflict.RemainingSeconds);

                if (conflict.RemainingSeconds > 0f)
                    continue;

                if (_opened == conflict)
                    CloseShell(true);
                else
                    ExpireConflict(conflict);
            }
        }

        private void ExpireConflict(ActiveConflict conflict)
        {
            _active.Remove(conflict);
            RefreshMarkers();
            _activeChanged.OnNext(Unit.Default);
        }

        public void OpenFromTracker(int index)
        {
            if (_isShellOpen.Value || IsPlayerBusy)
                return;

            if (index < 0 || index >= _active.Count)
                return;

            OpenShell(_active[index]);
        }

        private void TrySpawn()
        {
            var definition = _selector.Select(_week.CurrentDay.Value, _time.CurrentTime);
            if (definition == null)
                return;

            var locationId = definition.Location.LocationId;

            for (var i = 0; i < _active.Count; i++)
            {
                if (_active[i].Definition.Id == definition.Id)
                    return;

                if (_active[i].LocationId == locationId)
                    return;
            }

            _active.Add(new ActiveConflict(definition, locationId, definition.ReactionSeconds));
            RefreshMarkers();
            _activeChanged.OnNext(Unit.Default);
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
            _time.SetPaused(true);

            var locationName = conflict.Definition.Location.DisplayName;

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
                    choices.Add(ConflictChoiceViewData.FromChoice(conflict.Definition.Choices[i]));

                _shell.ShowStandard(
                    conflict.Definition.Title,
                    locationName,
                    conflict.Definition.Description,
                    conflict.Definition.Illustration,
                    choices);
            }

            _shell.SetTimer(conflict.RemainingSeconds);
        }

        private List<ConflictParticipantCardData> BuildParticipantCards(ConflictDefinition conflict)
        {
            var source = conflict.ParticipantType == ConflictParticipantType.Colleague
                ? _roster.Colleagues
                : _roster.Students;

            var cards = new List<ConflictParticipantCardData>(source.Count);
            for (var i = 0; i < source.Count; i++)
                cards.Add(new ConflictParticipantCardData(source[i], conflict));

            return cards;
        }

        private void OnChoiceClicked(int index)
        {
            if (_opened == null)
                return;

            if (index < 0 || index >= _opened.Definition.Choices.Count)
                return;

            _resolver.ResolveStandard(_opened.Definition, _opened.Definition.Choices[index], _stats);
            CloseShell(true);
        }

        private void OnParticipantSelected(string npcId)
        {
            if (_opened == null)
                return;

            var npc = _roster.GetById(npcId);
            _resolver.ResolveParticipant(_opened.Definition, npc.Rating, _stats);
            CloseShell(true);
        }

        private void CloseShell(bool removeFromPool)
        {
            if (_opened == null)
            {
                _shell.Hide();
                _isShellOpen.Value = false;
                _time.SetPaused(false);
                return;
            }

            if (removeFromPool)
                _active.Remove(_opened);

            _opened = null;
            _isShellOpen.Value = false;
            _shell.Hide();
            _time.SetPaused(false);
            RefreshMarkers();
            _activeChanged.OnNext(Unit.Default);
        }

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

        public void Dispose()
        {
            _disposables.Dispose();
            _activeChanged.Dispose();
            _isShellOpen.Dispose();
        }
    }
}

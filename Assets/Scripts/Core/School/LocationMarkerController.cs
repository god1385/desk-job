using System;
using System.Collections.Generic;
using UniRx;
using Zenject;

namespace Desk.Core.School
{
    public class LocationMarkerController : IInitializable, IDisposable
    {
        private readonly LocationAnchorsView _anchors;
        private readonly LocationMarkersView _markersView;
        private readonly Dictionary<string, LocationMarkerView> _byConflictId = new();
        private readonly Dictionary<string, IDisposable> _clickSubscriptions = new();
        private readonly Subject<string> _markerClicked = new();

        public LocationMarkerController(LocationAnchorsView anchors, LocationMarkersView markersView)
        {
            _anchors = anchors;
            _markersView = markersView;
        }

        public IObservable<string> MarkerClicked => _markerClicked;

        public void Initialize()
        {
        }

        public void Sync(IReadOnlyList<(string conflictId, SchoolLocationId locationId, string title)> markers)
        {
            var keep = new HashSet<string>();

            for (var i = 0; i < markers.Count; i++)
            {
                var entry = markers[i];
                keep.Add(entry.conflictId);
                var anchor = _anchors.GetAnchor(entry.locationId);

                if (_byConflictId.TryGetValue(entry.conflictId, out var existing))
                {
                    existing.RefreshAt(anchor, entry.title);
                    continue;
                }

                var view = UnityEngine.Object.Instantiate(_markersView.MarkerPrefab, _markersView.MarkersRoot);
                view.gameObject.SetActive(true);
                view.ShowAt(anchor, entry.title);

                var conflictId = entry.conflictId;
                _clickSubscriptions[conflictId] = view.Clicked.Subscribe(_ => _markerClicked.OnNext(conflictId));
                _byConflictId[conflictId] = view;
            }

            var removeIds = new List<string>();
            foreach (var pair in _byConflictId)
            {
                if (!keep.Contains(pair.Key))
                    removeIds.Add(pair.Key);
            }

            for (var i = 0; i < removeIds.Count; i++)
                RemoveMarker(removeIds[i]);
        }

        public void Clear()
        {
            var ids = new List<string>(_byConflictId.Keys);
            for (var i = 0; i < ids.Count; i++)
                RemoveMarker(ids[i]);
        }

        private void RemoveMarker(string conflictId)
        {
            if (_clickSubscriptions.TryGetValue(conflictId, out var subscription))
            {
                subscription.Dispose();
                _clickSubscriptions.Remove(conflictId);
            }

            if (_byConflictId.TryGetValue(conflictId, out var view))
            {
                if (view != null)
                    UnityEngine.Object.Destroy(view.gameObject);
                _byConflictId.Remove(conflictId);
            }
        }

        public void Dispose()
        {
            Clear();
            _markerClicked.Dispose();
        }
    }
}

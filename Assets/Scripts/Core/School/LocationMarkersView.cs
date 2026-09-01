using UnityEngine;

namespace Desk.Core.School
{
    public class LocationMarkersView : MonoBehaviour
    {
        [SerializeField] private Transform markersRoot;
        [SerializeField] private LocationMarkerView markerPrefab;

        public Transform MarkersRoot => markersRoot;
        public LocationMarkerView MarkerPrefab => markerPrefab;
    }
}

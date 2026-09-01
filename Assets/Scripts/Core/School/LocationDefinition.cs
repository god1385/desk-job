using UnityEngine;

namespace Desk.Core.School
{
    [CreateAssetMenu(fileName = "Location", menuName = "Desk Job/Location", order = 0)]
    public class LocationDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private SchoolLocationId locationId = SchoolLocationId.Hallway;

        public string Id => id;
        public string DisplayName => displayName;
        public SchoolLocationId LocationId => locationId;

        /// <summary>
        /// Assigns identity fields used by content tools and runtime lookups.
        /// </summary>
        public void SetIdentity(string id, string displayName, SchoolLocationId locationId = SchoolLocationId.Hallway)
        {
            this.id = id;
            this.displayName = displayName;
            this.locationId = locationId;
        }
    }
}

using UnityEngine;

namespace Desk.Core.School
{
    [CreateAssetMenu(fileName = "Location", menuName = "Desk Job/Location", order = 0)]
    public class LocationDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;

        public string Id => id;
        public string DisplayName => displayName;

        /// <summary>
        /// Assigns identity fields used by content tools and runtime lookups.
        /// </summary>
        public void SetIdentity(string id, string displayName)
        {
            this.id = id;
            this.displayName = displayName;
        }
    }
}

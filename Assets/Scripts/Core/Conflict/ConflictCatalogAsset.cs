using System.Collections.Generic;
using UnityEngine;

namespace Desk.Core.Conflict
{
    [CreateAssetMenu(fileName = "ConflictCatalog", menuName = "Desk Job/Conflict Catalog", order = 4)]
    public class ConflictCatalogAsset : ScriptableObject
    {
        [SerializeField] private List<ConflictDefinition> conflicts = new();

        public IReadOnlyList<ConflictDefinition> Conflicts => conflicts;

        public IConflictCatalog CreateCatalog() => new ConflictCatalog(conflicts);
    }
}

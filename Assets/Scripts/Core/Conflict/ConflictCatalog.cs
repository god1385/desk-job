using System.Collections.Generic;
using UnityEngine;

namespace Desk.Core.Conflict
{
    public class ConflictCatalog : IConflictCatalog
    {
        private readonly List<ConflictDefinition> _conflicts = new();
        private readonly Dictionary<string, ConflictDefinition> _byId = new();

        public IReadOnlyList<ConflictDefinition> All => _conflicts;

        public ConflictCatalog(IEnumerable<ConflictDefinition> conflicts)
        {
            foreach (var conflict in conflicts)
            {
                if (conflict == null)
                    continue;

                _conflicts.Add(conflict);

                if (string.IsNullOrWhiteSpace(conflict.Id))
                    continue;

                _byId[conflict.Id] = conflict;
            }
        }

        public ConflictDefinition GetById(string id) =>
            string.IsNullOrWhiteSpace(id) ? null : _byId.GetValueOrDefault(id);
    }
}

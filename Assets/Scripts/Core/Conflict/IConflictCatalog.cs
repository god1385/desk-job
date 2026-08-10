using System.Collections.Generic;

namespace Desk.Core.Conflict
{
    public interface IConflictCatalog
    {
        IReadOnlyList<ConflictDefinition> All { get; }
        ConflictDefinition GetById(string id);
    }
}

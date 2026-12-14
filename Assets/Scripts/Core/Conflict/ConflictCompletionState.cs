using System.Collections.Generic;

namespace Desk.Core.Conflict
{
    public class ConflictCompletionState : IConflictCompletionState
    {
        private readonly HashSet<string> _completedIds = new();

        public bool IsCompleted(string conflictId) =>
            !string.IsNullOrWhiteSpace(conflictId) && _completedIds.Contains(conflictId);

        public void MarkCompleted(string conflictId)
        {
            if (string.IsNullOrWhiteSpace(conflictId))
                return;

            _completedIds.Add(conflictId);
        }

        public void Clear() => _completedIds.Clear();
    }
}

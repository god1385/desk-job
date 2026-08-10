namespace Desk.Core.Conflict
{
    public interface IConflictCompletionState
    {
        bool IsCompleted(string conflictId);
        void MarkCompleted(string conflictId);
    }
}

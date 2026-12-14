namespace Desk.Core.Conflict
{
    public interface IConflictCompletionState
    {
        bool IsCompleted(string conflictId);
        void MarkCompleted(string conflictId);

        /// <summary>
        /// Clears one-shot completion so a new campaign can spawn the case bank again.
        /// </summary>
        void Clear();
    }
}

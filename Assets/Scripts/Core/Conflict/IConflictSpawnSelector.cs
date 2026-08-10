namespace Desk.Core.Conflict
{
    public interface IConflictSpawnSelector
    {
        /// <summary>
        /// Picks a conflict for the current school moment using conditioned pool first, then chance pool.
        /// </summary>
        ConflictDefinition Select(SchoolWeekDay day, GameTimeOfDay time);
    }
}

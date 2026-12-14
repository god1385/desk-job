using System;

namespace Desk.Core.Conflict
{
    public interface IConflictSpawnSelector
    {
        /// <summary>
        /// Picks a conflict for the current school moment. Rejected conflicts stay in the pool.
        /// </summary>
        ConflictDefinition Select(
            SchoolWeekDay day,
            GameTimeOfDay time,
            int campaignWeek,
            Func<ConflictDefinition, bool> accept);
    }
}

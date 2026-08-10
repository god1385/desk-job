using System;
using UnityEngine;

namespace Desk.Core.Conflict
{
    [Serializable]
    public class ConflictSpawnConfig
    {
        [SerializeField] private bool useAppearanceConditions;
        [SerializeField] private SchoolWeekDay days = SchoolWeekDay.AllWeekdays;
        [SerializeField] private GameTimeOfDay timeFrom = new(8, 30);
        [SerializeField] private GameTimeOfDay timeTo = new(17, 0);
        [SerializeField] private float weight = 1f;
        [SerializeField] private bool useConditionAppearChance;
        [SerializeField] [Range(0f, 1f)] private float cycleAppearChance = 0.5f;

        public bool UseAppearanceConditions => useAppearanceConditions;
        public SchoolWeekDay Days => days;
        public GameTimeOfDay TimeFrom => timeFrom;
        public GameTimeOfDay TimeTo => timeTo;
        public float Weight => weight;
        public bool UseConditionAppearChance => useConditionAppearChance;
        public float CycleAppearChance => cycleAppearChance;

        public void SetUseAppearanceConditions(bool value) => useAppearanceConditions = value;

        public void SetUseConditionAppearChance(bool value) => useConditionAppearChance = value;

        public void SetConditions(SchoolWeekDay days, GameTimeOfDay timeFrom, GameTimeOfDay timeTo, float weight)
        {
            this.days = days;
            this.timeFrom = timeFrom;
            this.timeTo = timeTo;
            this.weight = weight;
        }

        public void SetCycleAppearChance(float chance) => cycleAppearChance = Mathf.Clamp01(chance);

        /// <summary>
        /// Returns true when conditioned spawn matches the given weekday and clock time.
        /// </summary>
        public bool MatchesConditions(SchoolWeekDay day, GameTimeOfDay time)
        {
            if (!useAppearanceConditions)
                return false;

            if (days == SchoolWeekDay.None || (days & day) == 0)
                return false;

            var minutes = time.TotalMinutes;
            var from = timeFrom.TotalMinutes;
            var to = timeTo.TotalMinutes;

            if (from <= to)
                return minutes >= from && minutes <= to;

            return minutes >= from || minutes <= to;
        }
    }
}

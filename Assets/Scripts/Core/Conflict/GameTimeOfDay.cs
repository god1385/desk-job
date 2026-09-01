using System;
using UnityEngine;

namespace Desk.Core.Conflict
{
    /// <summary>
    /// In-game clock time within a school day (hours and minutes).
    /// </summary>
    [Serializable]
    public struct GameTimeOfDay : IEquatable<GameTimeOfDay>
    {
        public const int SchoolDayStartMinutes = 8 * 60 + 30;
        public const int SchoolDayEndMinutes = 17 * 60;
        public const int NoonMinutes = 12 * 60;
        public const int NightStartMinutes = 16 * 60;

        [SerializeField] private int hour;
        [SerializeField] private int minute;

        public int Hour => hour;
        public int Minute => minute;
        public int TotalMinutes => hour * 60 + minute;

        public GameTimeOfDay(int hour, int minute)
        {
            this.hour = hour;
            this.minute = minute;
        }

        public static GameTimeOfDay FromTotalMinutes(int totalMinutes)
        {
            var clamped = Mathf.Clamp(totalMinutes, 0, 23 * 60 + 59);
            return new GameTimeOfDay(clamped / 60, clamped % 60);
        }

        public bool Equals(GameTimeOfDay other) => TotalMinutes == other.TotalMinutes;

        public override bool Equals(object obj) => obj is GameTimeOfDay other && Equals(other);

        public override int GetHashCode() => TotalMinutes;

        public override string ToString() => $"{hour:00}:{minute:00}";
    }
}

namespace Desk.Core.Stats
{
    public enum ReadinessLevel
    {
        One = 1,
        Two = 2,
        Three = 3,
        Four = 4,
        Five = 5
    }

    public static class ReadinessScale
    {
        public const int MaxWeekScore = 1750;

        /// <summary>
        /// Maps weekly rating (day totals minus penalties) onto readiness bands from GDD 4.5.
        /// </summary>
        public static ReadinessLevel FromWeekRating(int rating)
        {
            if (rating >= 1400)
                return ReadinessLevel.Five;

            if (rating >= 1050)
                return ReadinessLevel.Four;

            if (rating >= 700)
                return ReadinessLevel.Three;

            if (rating >= 350)
                return ReadinessLevel.Two;

            return ReadinessLevel.One;
        }

        public static string GradeCaption(ReadinessLevel level) => level switch
        {
            ReadinessLevel.Five => "Полная готовность (5/5)",
            ReadinessLevel.Four => "Высокая готовность (4/5)",
            ReadinessLevel.Three => "Базовая готовность (3/5)",
            ReadinessLevel.Two => "Низкая готовность (2/5)",
            _ => "Не готов к полноценному взаимодействию (1/5)"
        };
    }
}

namespace Desk.Core.Stats
{
    public enum ReputationFaction
    {
        Students = 0,
        Colleagues = 1,
        Administration = 2,
        Parents = 3,
        Partners = 4
    }

    public static class ReputationFactions
    {
        public const int Count = 5;

        public static readonly ReputationFaction[] DisplayOrder =
        {
            ReputationFaction.Students,
            ReputationFaction.Colleagues,
            ReputationFaction.Parents,
            ReputationFaction.Administration,
            ReputationFaction.Partners
        };
    }
}

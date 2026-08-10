namespace Desk.Core.Stats
{
    public interface IMutableStatState
    {
        int GetReputation(ReputationFaction faction);
        void SetReputation(ReputationFaction faction, int value);
        int Health { get; set; }
        void Apply(StatDelta delta);
    }
}

namespace Desk.Core.Stats
{
    public class PlayerStatState : IMutableStatState
    {
        private readonly int[] _reputation = new int[ReputationFactions.Count];
        private int _health;

        public int Health
        {
            get => _health;
            set => _health = value;
        }

        public PlayerStatState(int reputationSeed, int health)
        {
            for (var i = 0; i < _reputation.Length; i++)
                _reputation[i] = reputationSeed;

            _health = health;
        }

        public int GetReputation(ReputationFaction faction) => _reputation[(int)faction];

        public void SetReputation(ReputationFaction faction, int value) =>
            _reputation[(int)faction] = value;

        public void Apply(StatDelta delta)
        {
            if (delta.Target == StatTarget.Health)
            {
                _health += delta.Value;
                return;
            }

            var faction = SubjectMapping.ToFaction(delta.Target);
            _reputation[(int)faction] += delta.Value;
        }
    }
}

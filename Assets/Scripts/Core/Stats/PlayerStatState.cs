namespace Desk.Core.Stats
{
    public class PlayerStatState : IMutableStatState
    {
        private int _students;
        private int _colleagues;
        private int _administration;
        private int _health;

        public int Health
        {
            get => _health;
            set => _health = value;
        }

        public PlayerStatState(int reputationSeed, int health)
        {
            _students = reputationSeed;
            _colleagues = reputationSeed;
            _administration = reputationSeed;
            _health = health;
        }

        public int GetReputation(ReputationFaction faction) => faction switch
        {
            ReputationFaction.Students => _students,
            ReputationFaction.Colleagues => _colleagues,
            ReputationFaction.Administration => _administration,
            _ => 0
        };

        public void SetReputation(ReputationFaction faction, int value)
        {
            switch (faction)
            {
                case ReputationFaction.Students:
                    _students = value;
                    break;
                case ReputationFaction.Colleagues:
                    _colleagues = value;
                    break;
                case ReputationFaction.Administration:
                    _administration = value;
                    break;
            }
        }

        public void Apply(StatDelta delta)
        {
            switch (delta.Target)
            {
                case StatTarget.Students:
                    _students += delta.Value;
                    break;
                case StatTarget.Colleagues:
                    _colleagues += delta.Value;
                    break;
                case StatTarget.Administration:
                    _administration += delta.Value;
                    break;
                case StatTarget.Health:
                    _health += delta.Value;
                    break;
            }
        }
    }
}

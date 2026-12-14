namespace Desk.Core.Evening
{
    public class EveningCarryover
    {
        public bool FirstStudentActionFree { get; private set; }
        public int OvernightRecoveryModifier { get; private set; }
        public bool DidRest { get; private set; }
        public int DayEndHealth { get; private set; }
        public int ConsecutiveUnrestedDays { get; private set; }

        public void ResetForMonday()
        {
            FirstStudentActionFree = false;
            OvernightRecoveryModifier = 0;
            DidRest = false;
            DayEndHealth = 0;
            ConsecutiveUnrestedDays = 0;
        }

        /// <summary>
        /// Starts a new evening and expires an unused free student action from the day that just ended.
        /// </summary>
        public void BeginEvening(int health)
        {
            FirstStudentActionFree = false;
            OvernightRecoveryModifier = 0;
            DidRest = false;
            DayEndHealth = health;
        }

        public void MarkPrepareLessons()
        {
            FirstStudentActionFree = true;
            OvernightRecoveryModifier = -1;
        }

        public void MarkRest() => DidRest = true;

        public void ConsumeStudentFreeAction() => FirstStudentActionFree = false;

        public void RegisterUnrestedNight() => ConsecutiveUnrestedDays++;

        public void RegisterRestedNight() => ConsecutiveUnrestedDays = 0;
    }
}

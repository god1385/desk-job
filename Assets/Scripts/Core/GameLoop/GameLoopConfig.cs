using UnityEngine;

namespace Desk.Core.GameLoop
{
    [CreateAssetMenu(fileName = "GameLoopConfig", menuName = "Desk Job/Game Loop Config", order = 10)]
    public class GameLoopConfig : ScriptableObject
    {
        [Header("Day timing")]
        [SerializeField] private float baseRealDaySeconds = 180f;
        [SerializeField] private int conflictSpawnIntervalGameSeconds = 1800;
        [SerializeField] private int campaignWeeks = 1;

        [Header("Teacher")]
        [SerializeField] private int startingHealth = 10;
        [SerializeField] private int maxHealth = 10;

        [Header("Reputation")]
        [SerializeField] private int mondayReputationSeed = 1;
        [SerializeField] private int minReputation = -5;
        [SerializeField] private int maxReputation = 5;
        [SerializeField] private int scorePerReputationPoint = 10;
        [SerializeField] private int scorePerHealthPoint = 10;
        [SerializeField] private int firstZeroWeekPenalty = 50;
        [SerializeField] private int repeatBelowZeroWeekPenalty = 10;
        [SerializeField] private int belowZeroHealthLoss = 1;
        [SerializeField] private int exhaustedPositiveEffectDivisor = 2;

        [Header("Extra actions")]
        [SerializeField] private int teaDurationGameMinutes = 10;
        [SerializeField] private int gradebookDurationGameMinutes = 10;
        [SerializeField] private int planningDurationGameMinutes = 10;
        [SerializeField] private int feedbackDurationGameMinutes = 10;
        [SerializeField] private int phoneCallDurationGameMinutes = 10;
        [SerializeField] private int jointEventDurationGameMinutes = 20;
        [SerializeField] private int projectPrepDurationGameMinutes = 20;
        [SerializeField] private float actionProgressRealSeconds = 2f;
        [SerializeField] private int extraActionCooldownGameMinutes = 120;

        [Header("Evening")]
        [SerializeField] private int eveningTokens = 3;
        [SerializeField] private int overnightHealthRecovery = 1;
        [SerializeField] private int lowHealthThreshold = 3;
        [SerializeField] private int fatigueHealthLoss = 1;
        [SerializeField] private int eveningSleepHealth = 2;
        [SerializeField] private int eveningLeisureHealth = 1;

        [Header("Teacher avatar animation")]
        [SerializeField] private float avatarIdleIntervalSeconds = 3f;
        [SerializeField] private float avatarFrameDurationSeconds = 0.12f;

        public float BaseRealDaySeconds => baseRealDaySeconds;
        public int ConflictSpawnIntervalGameSeconds => conflictSpawnIntervalGameSeconds;
        public int CampaignWeeks => Mathf.Max(1, campaignWeeks);
        public int StartingHealth => startingHealth;
        public int MaxHealth => maxHealth;
        public int MondayReputationSeed => mondayReputationSeed;
        public int MinReputation => minReputation;
        public int MaxReputation => maxReputation;
        public int ScorePerReputationPoint => scorePerReputationPoint;
        public int ScorePerHealthPoint => scorePerHealthPoint;
        public int FirstZeroWeekPenalty => firstZeroWeekPenalty;
        public int RepeatBelowZeroWeekPenalty => repeatBelowZeroWeekPenalty;
        public int BelowZeroHealthLoss => belowZeroHealthLoss;
        public int ExhaustedPositiveEffectDivisor => exhaustedPositiveEffectDivisor;
        public int TeaDurationGameMinutes => teaDurationGameMinutes;
        public int GradebookDurationGameMinutes => gradebookDurationGameMinutes;
        public int PlanningDurationGameMinutes => planningDurationGameMinutes;
        public int FeedbackDurationGameMinutes => feedbackDurationGameMinutes;
        public int PhoneCallDurationGameMinutes => phoneCallDurationGameMinutes;
        public int JointEventDurationGameMinutes => jointEventDurationGameMinutes;
        public int ProjectPrepDurationGameMinutes => projectPrepDurationGameMinutes;
        public float ActionProgressRealSeconds => actionProgressRealSeconds;
        public int ExtraActionCooldownGameMinutes => extraActionCooldownGameMinutes;
        public int EveningTokens => eveningTokens;
        public int OvernightHealthRecovery => overnightHealthRecovery;
        public int LowHealthThreshold => lowHealthThreshold;
        public int FatigueHealthLoss => fatigueHealthLoss;
        public int EveningSleepHealth => eveningSleepHealth;
        public int EveningLeisureHealth => eveningLeisureHealth;
        public float AvatarIdleIntervalSeconds => avatarIdleIntervalSeconds;
        public float AvatarFrameDurationSeconds => avatarFrameDurationSeconds;
    }
}

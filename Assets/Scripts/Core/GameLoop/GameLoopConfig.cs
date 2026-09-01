using UnityEngine;

namespace Desk.Core.GameLoop
{
    [CreateAssetMenu(fileName = "GameLoopConfig", menuName = "Desk Job/Game Loop Config", order = 10)]
    public class GameLoopConfig : ScriptableObject
    {
        [Header("Day timing")]
        [SerializeField] private float baseRealDaySeconds = 240f;
        [SerializeField] private int conflictSpawnIntervalGameSeconds = 30;

        [Header("Teacher")]
        [SerializeField] private int startingHealth = 10;
        [SerializeField] private int maxHealth = 10;

        [Header("Reputation")]
        [SerializeField] private int mondayReputationSeed = 1;
        [SerializeField] private int maxReputation = 5;
        [SerializeField] private int scorePerReputationPoint = 10;
        [SerializeField] private int scorePerHealthPoint = 10;
        [SerializeField] private int reputationZeroPenalty = 10;

        [Header("Extra actions")]
        [SerializeField] private int teaDurationGameMinutes = 10;
        [SerializeField] private int gradebookDurationGameMinutes = 10;
        [SerializeField] private int planningDurationGameMinutes = 30;
        [SerializeField] private float actionProgressRealSeconds = 5f;
        [SerializeField] private int actionCooldownGameMinutes = 180;

        [Header("Teacher avatar animation")]
        [SerializeField] private float avatarIdleIntervalSeconds = 3f;
        [SerializeField] private float avatarFrameDurationSeconds = 0.12f;

        public float BaseRealDaySeconds => baseRealDaySeconds;
        public int ConflictSpawnIntervalGameSeconds => conflictSpawnIntervalGameSeconds;
        public int StartingHealth => startingHealth;
        public int MaxHealth => maxHealth;
        public int MondayReputationSeed => mondayReputationSeed;
        public int MaxReputation => maxReputation;
        public int ScorePerReputationPoint => scorePerReputationPoint;
        public int ScorePerHealthPoint => scorePerHealthPoint;
        public int ReputationZeroPenalty => reputationZeroPenalty;
        public int TeaDurationGameMinutes => teaDurationGameMinutes;
        public int GradebookDurationGameMinutes => gradebookDurationGameMinutes;
        public int PlanningDurationGameMinutes => planningDurationGameMinutes;
        public float ActionProgressRealSeconds => actionProgressRealSeconds;
        public int ActionCooldownGameMinutes => actionCooldownGameMinutes;
        public float AvatarIdleIntervalSeconds => avatarIdleIntervalSeconds;
        public float AvatarFrameDurationSeconds => avatarFrameDurationSeconds;
    }
}

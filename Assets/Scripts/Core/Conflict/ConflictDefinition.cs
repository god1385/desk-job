using System.Collections.Generic;
using Desk.Core.School;
using Desk.Core.Stats;
using UnityEngine;

namespace Desk.Core.Conflict
{
    [CreateAssetMenu(fileName = "Conflict", menuName = "Desk Job/Conflict", order = 1)]
    public class ConflictDefinition : ScriptableObject
    {
        public const float NormalReactionSeconds = 30f;
        public const float UrgentReactionSeconds = 10f;

        [SerializeField] private string id;
        [SerializeField] private string title;
        [SerializeField] private ConflictPanelType panelType = ConflictPanelType.Standard;
        [SerializeField] private LocationDefinition location;
        [SerializeField] private Sprite illustration;
        [SerializeField] private AudioClip sfx;
        [SerializeField] [TextArea(3, 8)] private string description;
        [SerializeField] private ConflictUrgency urgency = ConflictUrgency.Normal;
        [SerializeField] private bool isOneShot;
        [SerializeField] private int campaignWeek;
        [SerializeField] private List<ConflictChoice> choices = new();
        [SerializeField] private ReputationFaction subject = ReputationFaction.Students;
        [SerializeField] private ConflictParticipantType participantType = ConflictParticipantType.Student;
        [SerializeField] private ParticipantRating requiredRating = ParticipantRating.Two;
        [SerializeField] private List<StatDelta> failureConsequences = new();
        [SerializeField] private List<StatDelta> neutralConsequences = new();
        [SerializeField] private List<StatDelta> successConsequences = new();
        [SerializeField] private ConflictSpawnConfig spawn = new();

        public string Id => id;
        public string Title => title;
        public ConflictPanelType PanelType => panelType;
        public LocationDefinition Location => location;
        public Sprite Illustration => illustration;
        public AudioClip Sfx => sfx;
        public string Description => description;
        public ConflictUrgency Urgency => urgency;
        public bool IsOneShot => isOneShot;
        public int CampaignWeek => campaignWeek;
        public SchoolLocationId ResolvedLocationId =>
            location != null ? location.LocationId : SubjectLocations.For(Subject);
        public string LocationDisplayName =>
            location != null
                ? location.DisplayName
                : SubjectLocations.DisplayName(ResolvedLocationId);
        public ReputationFaction Subject =>
            panelType == ConflictPanelType.Participant
                ? SubjectMapping.ToFaction(participantType)
                : subject;
        public IReadOnlyList<ConflictChoice> Choices => choices;
        public ConflictParticipantType ParticipantType => participantType;
        public ParticipantRating RequiredRating => requiredRating;
        public IReadOnlyList<StatDelta> FailureConsequences => failureConsequences;
        public IReadOnlyList<StatDelta> NeutralConsequences => neutralConsequences;
        public IReadOnlyList<StatDelta> SuccessConsequences => successConsequences;
        public ConflictSpawnConfig Spawn => spawn;

        public float ReactionSeconds => urgency == ConflictUrgency.Urgent
            ? UrgentReactionSeconds
            : NormalReactionSeconds;

        /// <summary>
        /// Assigns identity and presentation fields used by content tools.
        /// </summary>
        public void SetContent(
            string id,
            string title,
            LocationDefinition location,
            Sprite illustration,
            AudioClip sfx,
            string description,
            ConflictUrgency urgency,
            bool isOneShot = false,
            ConflictPanelType panelType = ConflictPanelType.Standard)
        {
            this.id = id;
            this.title = title;
            this.location = location;
            this.illustration = illustration;
            this.sfx = sfx;
            this.description = description;
            this.urgency = urgency;
            this.isOneShot = isOneShot;
            this.panelType = panelType;
        }

        public void SetParticipantRules(
            ConflictParticipantType type,
            ParticipantRating rating)
        {
            participantType = type;
            requiredRating = rating;
        }

        /// <summary>
        /// Sets the subject faction for a standard-panel conflict.
        /// </summary>
        public void SetSubject(ReputationFaction value) => subject = value;

        /// <summary>
        /// 0 = любая неделя кампании; 1 или 2 = только эта неделя банка кейсов.
        /// </summary>
        public void SetCampaignWeek(int week) => campaignWeek = week;

        /// <summary>
        /// 0 matches every campaign week; 1 and 2 match only that bank week.
        /// </summary>
        public bool MatchesCampaignWeek(int week) =>
            campaignWeek == 0 || campaignWeek == week;

        public List<ConflictChoice> GetChoicesMutable() => choices;
        public List<StatDelta> GetFailureConsequencesMutable() => failureConsequences;
        public List<StatDelta> GetNeutralConsequencesMutable() => neutralConsequences;
        public List<StatDelta> GetSuccessConsequencesMutable() => successConsequences;
        public ConflictSpawnConfig GetSpawnMutable() => spawn ??= new ConflictSpawnConfig();

        /// <summary>
        /// Picks participant-panel consequences by comparing selected rating to required rating.
        /// </summary>
        public IReadOnlyList<StatDelta> GetParticipantConsequences(ParticipantRating selectedRating)
        {
            var selected = (int)selectedRating;
            var required = (int)requiredRating;

            if (selected < required)
                return failureConsequences;

            if (selected > required)
                return successConsequences;

            return neutralConsequences;
        }
    }
}

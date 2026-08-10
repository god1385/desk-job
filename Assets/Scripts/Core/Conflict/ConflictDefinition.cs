using System.Collections.Generic;
using Desk.Core.School;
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
        [SerializeField] private LocationDefinition location;
        [SerializeField] private Sprite illustration;
        [SerializeField] private AudioClip sfx;
        [SerializeField] [TextArea(3, 8)] private string description;
        [SerializeField] private ConflictUrgency urgency = ConflictUrgency.Normal;
        [SerializeField] private bool isOneShot;
        [SerializeField] private List<ConflictChoice> choices = new();
        [SerializeField] private ConflictSpawnConfig spawn = new();

        public string Id => id;
        public string Title => title;
        public LocationDefinition Location => location;
        public Sprite Illustration => illustration;
        public AudioClip Sfx => sfx;
        public string Description => description;
        public ConflictUrgency Urgency => urgency;
        public bool IsOneShot => isOneShot;
        public IReadOnlyList<ConflictChoice> Choices => choices;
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
            bool isOneShot = false)
        {
            this.id = id;
            this.title = title;
            this.location = location;
            this.illustration = illustration;
            this.sfx = sfx;
            this.description = description;
            this.urgency = urgency;
            this.isOneShot = isOneShot;
        }

        public void SetOneShot(bool value) => isOneShot = value;

        public List<ConflictChoice> GetChoicesMutable() => choices;

        public ConflictSpawnConfig GetSpawnMutable() => spawn ??= new ConflictSpawnConfig();
    }
}

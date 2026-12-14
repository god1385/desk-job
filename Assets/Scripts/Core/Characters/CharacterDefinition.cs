using Desk.Core.Conflict;
using UnityEngine;

namespace Desk.Core.Characters
{
    [CreateAssetMenu(fileName = "Character", menuName = "Desk Job/Character", order = 2)]
    public class CharacterDefinition : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [SerializeField] private CharacterKind kind = CharacterKind.Student;
        [SerializeField] private CharacterRole role = CharacterRole.None;
        [SerializeField] private ParticipantRating rating = ParticipantRating.One;
        [SerializeField] private Sprite portrait;

        public string Id => id;
        public string DisplayName => displayName;
        public CharacterKind Kind => kind;
        public CharacterRole Role => role;
        public ParticipantRating Rating => rating;
        public Sprite Portrait => portrait;

        /// <summary>
        /// Assigns character identity fields used by content tools.
        /// </summary>
        public void SetContent(
            string id,
            string displayName,
            CharacterKind kind,
            ParticipantRating rating,
            Sprite portrait)
        {
            this.id = id;
            this.displayName = displayName;
            this.kind = kind;
            this.rating = rating;
            this.portrait = portrait;
        }

        /// <summary>
        /// Assigns a case-bank helper role tag (psychologist, deputy, and so on).
        /// </summary>
        public void SetRole(CharacterRole value) => role = value;
    }
}

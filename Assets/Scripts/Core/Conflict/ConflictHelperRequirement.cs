using System;
using Desk.Core.Characters;
using Desk.Core.Stats;
using UnityEngine;

namespace Desk.Core.Conflict
{
    [Serializable]
    public class ConflictHelperRequirement
    {
        [SerializeField] private bool required;
        [SerializeField] private CharacterKind kind = CharacterKind.Colleague;
        [SerializeField] private CharacterRole role = CharacterRole.None;
        [SerializeField] private ParticipantRating minRating = ParticipantRating.One;

        public bool IsRequired => required;
        public CharacterKind Kind => kind;
        public CharacterRole Role => role;
        public ParticipantRating MinRating => minRating;

        public string DisplayName =>
            role != CharacterRole.None
                ? CharacterRoles.DisplayName(role)
                : SubjectMapping.DisplayName(SubjectMapping.ToFaction(kind));

        public string PickerTitle => $"Нужен: {DisplayName}";

        /// <summary>
        /// True when the NPC matches the required role, or kind if no role is set.
        /// </summary>
        public bool Matches(CharacterDefinition definition)
        {
            if (role != CharacterRole.None)
                return definition.Role == role;

            return definition.Kind == kind;
        }

        public void Set(
            bool required,
            CharacterKind kind,
            CharacterRole role = CharacterRole.None,
            ParticipantRating minRating = ParticipantRating.One)
        {
            this.required = required;
            this.kind = kind;
            this.role = role;
            this.minRating = minRating;
        }

        /// <summary>
        /// Maps a bank-case "Требует участия" label onto kind/role filters.
        /// </summary>
        public void SetFromCaseLabel(string label)
        {
            if (string.IsNullOrWhiteSpace(label) || label.Trim() == "—")
            {
                required = false;
                role = CharacterRole.None;
                kind = CharacterKind.Colleague;
                minRating = ParticipantRating.One;
                return;
            }

            required = true;
            minRating = ParticipantRating.One;
            role = CharacterRole.None;
            kind = CharacterKind.Colleague;

            switch (label.Trim().ToLowerInvariant())
            {
                case "школьный психолог":
                    role = CharacterRole.Psychologist;
                    return;
                case "завуч":
                    role = CharacterRole.Deputy;
                    return;
                case "администрация":
                    kind = CharacterKind.Administration;
                    return;
                case "родители ученика":
                case "родители учеников":
                    kind = CharacterKind.Parent;
                    return;
                case "классный руководитель":
                    role = CharacterRole.HomeroomTeacher;
                    return;
                case "методист/коллега":
                    role = CharacterRole.Methodist;
                    return;
                case "методобъединение":
                    role = CharacterRole.Methodist;
                    return;
                case "специалист по инклюзии":
                    role = CharacterRole.InclusionSpecialist;
                    return;
                case "коллега-репетитор":
                    role = CharacterRole.Tutor;
                    return;
                case "коллега-ассистент":
                    role = CharacterRole.Assistant;
                    return;
                case "партнёр-спонсор":
                    kind = CharacterKind.Partner;
                    role = CharacterRole.Sponsor;
                    return;
                case "внешний партнёр":
                    kind = CharacterKind.Partner;
                    return;
                case "коллеги-предметники":
                    role = CharacterRole.SubjectTeacher;
                    return;
                case "коллеги":
                case "коллега":
                    kind = CharacterKind.Colleague;
                    return;
            }
        }
    }
}

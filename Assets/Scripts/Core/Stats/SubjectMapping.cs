using Desk.Core.Characters;
using Desk.Core.Conflict;

namespace Desk.Core.Stats
{
    public static class SubjectMapping
    {
        public static StatTarget ToStatTarget(ReputationFaction faction) => faction switch
        {
            ReputationFaction.Colleagues => StatTarget.Colleagues,
            ReputationFaction.Administration => StatTarget.Administration,
            ReputationFaction.Parents => StatTarget.Parents,
            ReputationFaction.Partners => StatTarget.Partners,
            _ => StatTarget.Students
        };

        public static ReputationFaction ToFaction(StatTarget target) => target switch
        {
            StatTarget.Colleagues => ReputationFaction.Colleagues,
            StatTarget.Administration => ReputationFaction.Administration,
            StatTarget.Parents => ReputationFaction.Parents,
            StatTarget.Partners => ReputationFaction.Partners,
            _ => ReputationFaction.Students
        };

        public static ReputationFaction ToFaction(CharacterKind kind) => kind switch
        {
            CharacterKind.Colleague => ReputationFaction.Colleagues,
            CharacterKind.Parent => ReputationFaction.Parents,
            CharacterKind.Administration => ReputationFaction.Administration,
            CharacterKind.Partner => ReputationFaction.Partners,
            _ => ReputationFaction.Students
        };

        public static ReputationFaction ToFaction(ConflictParticipantType type) => type switch
        {
            ConflictParticipantType.Colleague => ReputationFaction.Colleagues,
            ConflictParticipantType.Parent => ReputationFaction.Parents,
            ConflictParticipantType.Administration => ReputationFaction.Administration,
            ConflictParticipantType.Partner => ReputationFaction.Partners,
            _ => ReputationFaction.Students
        };

        public static CharacterKind ToCharacterKind(ConflictParticipantType type) => type switch
        {
            ConflictParticipantType.Colleague => CharacterKind.Colleague,
            ConflictParticipantType.Parent => CharacterKind.Parent,
            ConflictParticipantType.Administration => CharacterKind.Administration,
            ConflictParticipantType.Partner => CharacterKind.Partner,
            _ => CharacterKind.Student
        };

        public static CharacterKind ToCharacterKind(ReputationFaction faction) => faction switch
        {
            ReputationFaction.Colleagues => CharacterKind.Colleague,
            ReputationFaction.Parents => CharacterKind.Parent,
            ReputationFaction.Administration => CharacterKind.Administration,
            ReputationFaction.Partners => CharacterKind.Partner,
            _ => CharacterKind.Student
        };

        public const string HealthCaption = "Здоровье";

        public static string DisplayName(ReputationFaction faction) => faction switch
        {
            ReputationFaction.Colleagues => "Коллеги",
            ReputationFaction.Parents => "Родители",
            ReputationFaction.Administration => "Администрация",
            ReputationFaction.Partners => "Партнёры",
            _ => "Ученики"
        };

        public static string DisplayName(StatTarget target) =>
            target == StatTarget.Health ? HealthCaption : DisplayName(ToFaction(target));
    }
}

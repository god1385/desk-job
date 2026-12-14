namespace Desk.Core.Characters
{
    public enum CharacterRole
    {
        None = 0,
        Psychologist = 1,
        Deputy = 2,
        HomeroomTeacher = 3,
        Methodist = 4,
        InclusionSpecialist = 5,
        Tutor = 6,
        Assistant = 7,
        Sponsor = 8,
        SubjectTeacher = 9,
        MethodAssociation = 10
    }

    public static class CharacterRoles
    {
        public static string DisplayName(CharacterRole role) => role switch
        {
            CharacterRole.Psychologist => "Школьный психолог",
            CharacterRole.Deputy => "Завуч",
            CharacterRole.HomeroomTeacher => "Классный руководитель",
            CharacterRole.Methodist => "Методист",
            CharacterRole.InclusionSpecialist => "Специалист по инклюзии",
            CharacterRole.Tutor => "Коллега-репетитор",
            CharacterRole.Assistant => "Коллега-ассистент",
            CharacterRole.Sponsor => "Партнёр-спонсор",
            CharacterRole.SubjectTeacher => "Коллега-предметник",
            CharacterRole.MethodAssociation => "Методобъединение",
            _ => "Участник"
        };
    }
}

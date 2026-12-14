using Desk.Core.Stats;

namespace Desk.Core.School
{
    public static class SubjectLocations
    {
        public static SchoolLocationId For(ReputationFaction subject) => subject switch
        {
            ReputationFaction.Colleagues => SchoolLocationId.StaffRoom,
            ReputationFaction.Parents => SchoolLocationId.Hallway,
            ReputationFaction.Administration => SchoolLocationId.Admin,
            ReputationFaction.Partners => SchoolLocationId.Yard,
            _ => SchoolLocationId.Classroom
        };

        public static string DisplayName(SchoolLocationId location) => location switch
        {
            SchoolLocationId.StaffRoom => "Учительская",
            SchoolLocationId.Hallway => "Коридор",
            SchoolLocationId.Admin => "Администрация",
            SchoolLocationId.Yard => "Двор",
            SchoolLocationId.Classroom => "Класс",
            _ => "Школа"
        };
    }
}

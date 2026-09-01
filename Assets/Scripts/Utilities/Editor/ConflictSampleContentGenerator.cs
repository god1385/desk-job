using Desk.Core.Conflict;
using Desk.Core.School;
using Desk.Core.Stats;
using UnityEditor;
using UnityEngine;

namespace Desk.Utilities.Editor
{
    public static class ConflictSampleContentGenerator
    {
        private const string ConflictsFolder = "Assets/Content/Conflicts";
        private const string LocationsFolder = "Assets/Content/Locations";

        [MenuItem("Desk Job/Generate Sample Conflicts")]
        public static void Generate()
        {
            EnsureFolders();

            var hallway = LoadOrCreateLocation("hallway", "Школьный коридор", SchoolLocationId.Hallway);
            var classroom = LoadOrCreateLocation("classroom", "Класс 7Б", SchoolLocationId.Classroom);
            var staffRoom = LoadOrCreateLocation("staff_room", "Учительская", SchoolLocationId.StaffRoom);
            var yard = LoadOrCreateLocation("yard", "Школьный двор", SchoolLocationId.Yard);

            CreateNoiseConflict(hallway);
            CreateFightConflict(yard);
            CreatePhoneConflict(classroom);
            CreateCheatingConflict(classroom);
            CreateStaffDutyConflict(staffRoom);

            ConflictCatalogGenerator.Generate();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Sample conflicts generated in Content/Conflicts.");
        }

        private static LocationDefinition LoadOrCreateLocation(string id, string displayName, SchoolLocationId locationId)
        {
            var path = $"{LocationsFolder}/{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<LocationDefinition>(path);

            if (existing != null)
            {
                existing.SetIdentity(id, displayName, locationId);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var location = ScriptableObject.CreateInstance<LocationDefinition>();
            AssetDatabase.CreateAsset(location, path);
            location.SetIdentity(id, displayName, locationId);
            EditorUtility.SetDirty(location);
            return location;
        }

        private static void CreateNoiseConflict(LocationDefinition location)
        {
            var conflict = LoadOrCreateConflict($"{ConflictsFolder}/noise_in_hallway.asset");
            conflict.SetContent(
                "noise_in_hallway",
                "Шум в коридоре",
                location,
                null,
                null,
                "Двое учеников шумят у окон и мешают соседнему классу.",
                ConflictUrgency.Normal,
                false,
                ConflictPanelType.Standard);

            var choices = conflict.GetChoicesMutable();
            choices.Clear();
            choices.Add(MakeChoice("Сделать замечание",
                new StatDelta(StatTarget.Students, -1),
                new StatDelta(StatTarget.Administration, 1)));
            choices.Add(MakeChoice("Пройти мимо",
                new StatDelta(StatTarget.Students, 1),
                new StatDelta(StatTarget.Administration, -1)));
            choices.Add(MakeChoice("Отвести к директору",
                new StatDelta(StatTarget.Students, -2),
                new StatDelta(StatTarget.Administration, 2),
                new StatDelta(StatTarget.Health, -1)));

            SetHighCycleChance(conflict);
            EditorUtility.SetDirty(conflict);
        }

        private static void CreateFightConflict(LocationDefinition location)
        {
            var conflict = LoadOrCreateConflict($"{ConflictsFolder}/yard_fight.asset");
            conflict.SetContent(
                "yard_fight",
                "Драка во дворе",
                location,
                null,
                null,
                "Двое старшеклассников дерутся на площадке. Вокруг собирается толпа.",
                ConflictUrgency.Urgent,
                false,
                ConflictPanelType.Standard);

            var choices = conflict.GetChoicesMutable();
            choices.Clear();
            choices.Add(MakeChoice("Разнять самому",
                new StatDelta(StatTarget.Students, 1),
                new StatDelta(StatTarget.Administration, 1),
                new StatDelta(StatTarget.Health, -2)));
            choices.Add(MakeChoice("Позвать охрану",
                new StatDelta(StatTarget.Administration, 2),
                new StatDelta(StatTarget.Students, -1)));
            choices.Add(MakeChoice("Сделать вид, что не заметил",
                new StatDelta(StatTarget.Students, 2),
                new StatDelta(StatTarget.Administration, -2)));

            SetHighCycleChance(conflict, 0.9f);
            EditorUtility.SetDirty(conflict);
        }

        private static void CreatePhoneConflict(LocationDefinition location)
        {
            var conflict = LoadOrCreateConflict($"{ConflictsFolder}/phone_in_class.asset");
            conflict.SetContent(
                "phone_in_class",
                "Телефон на уроке",
                location,
                null,
                null,
                "Ученик сидит в телефоне во время объяснения темы и отвлекает соседей.",
                ConflictUrgency.Normal,
                false,
                ConflictPanelType.Standard);

            var choices = conflict.GetChoicesMutable();
            choices.Clear();
            choices.Add(MakeChoice("Забрать телефон до конца дня",
                new StatDelta(StatTarget.Students, -1),
                new StatDelta(StatTarget.Administration, 1)));
            choices.Add(MakeChoice("Попросить убрать",
                new StatDelta(StatTarget.Students, 1)));
            choices.Add(MakeChoice("Игнорировать",
                new StatDelta(StatTarget.Students, 1),
                new StatDelta(StatTarget.Administration, -1),
                new StatDelta(StatTarget.Colleagues, -1)));

            SetHighCycleChance(conflict, 0.85f);
            EditorUtility.SetDirty(conflict);
        }

        private static void CreateCheatingConflict(LocationDefinition location)
        {
            var conflict = LoadOrCreateConflict($"{ConflictsFolder}/test_cheating.asset");
            conflict.SetContent(
                "test_cheating",
                "Списывание на самостоятельной",
                location,
                null,
                null,
                "Ученик пытается списать. Нужно отправить подходящего коллегу.",
                ConflictUrgency.Urgent,
                true,
                ConflictPanelType.Participant);

            conflict.SetParticipantRules(ConflictParticipantType.Colleague, ParticipantRating.Two);
            conflict.GetChoicesMutable().Clear();
            conflict.GetFailureConsequencesMutable().Clear();
            conflict.GetNeutralConsequencesMutable().Clear();
            conflict.GetSuccessConsequencesMutable().Clear();

            conflict.GetFailureConsequencesMutable().Add(new StatDelta(StatTarget.Students, 1));
            conflict.GetFailureConsequencesMutable().Add(new StatDelta(StatTarget.Administration, -2));
            conflict.GetNeutralConsequencesMutable().Add(new StatDelta(StatTarget.Students, 1));
            conflict.GetNeutralConsequencesMutable().Add(new StatDelta(StatTarget.Administration, 1));
            conflict.GetSuccessConsequencesMutable().Add(new StatDelta(StatTarget.Students, 2));
            conflict.GetSuccessConsequencesMutable().Add(new StatDelta(StatTarget.Administration, 2));

            var spawn = conflict.GetSpawnMutable();
            spawn.SetUseAppearanceConditions(false);
            spawn.SetCycleAppearChance(0.8f);
            EditorUtility.SetDirty(conflict);
        }

        private static void CreateStaffDutyConflict(LocationDefinition location)
        {
            var conflict = LoadOrCreateConflict($"{ConflictsFolder}/staff_duty.asset");
            conflict.SetContent(
                "staff_duty",
                "Дежурство в учительской",
                location,
                null,
                null,
                "Нужно срочно закрыть кабинет и провести короткий обход. Выберите ученика на помощь.",
                ConflictUrgency.Normal,
                false,
                ConflictPanelType.Participant);

            conflict.SetParticipantRules(ConflictParticipantType.Student, ParticipantRating.Two);
            conflict.GetChoicesMutable().Clear();
            conflict.GetFailureConsequencesMutable().Clear();
            conflict.GetNeutralConsequencesMutable().Clear();
            conflict.GetSuccessConsequencesMutable().Clear();

            conflict.GetFailureConsequencesMutable().Add(new StatDelta(StatTarget.Colleagues, -1));
            conflict.GetFailureConsequencesMutable().Add(new StatDelta(StatTarget.Administration, -1));
            conflict.GetNeutralConsequencesMutable().Add(new StatDelta(StatTarget.Colleagues, 1));
            conflict.GetSuccessConsequencesMutable().Add(new StatDelta(StatTarget.Colleagues, 1));
            conflict.GetSuccessConsequencesMutable().Add(new StatDelta(StatTarget.Administration, 1));

            SetHighCycleChance(conflict, 0.75f);
            EditorUtility.SetDirty(conflict);
        }

        private static ConflictChoice MakeChoice(string label, params StatDelta[] deltas)
        {
            var choice = new ConflictChoice();
            choice.SetLabel(label);
            for (var i = 0; i < deltas.Length; i++)
                choice.GetConsequencesMutable().Add(deltas[i]);
            return choice;
        }

        private static void SetHighCycleChance(ConflictDefinition conflict, float chance = 1f)
        {
            var spawn = conflict.GetSpawnMutable();
            spawn.SetUseAppearanceConditions(false);
            spawn.SetCycleAppearChance(chance);
        }

        private static ConflictDefinition LoadOrCreateConflict(string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<ConflictDefinition>(path);
            if (existing != null)
                return existing;

            var conflict = ScriptableObject.CreateInstance<ConflictDefinition>();
            AssetDatabase.CreateAsset(conflict, path);
            return conflict;
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Content"))
                AssetDatabase.CreateFolder("Assets", "Content");

            if (!AssetDatabase.IsValidFolder(ConflictsFolder))
                AssetDatabase.CreateFolder("Assets/Content", "Conflicts");

            if (!AssetDatabase.IsValidFolder(LocationsFolder))
                AssetDatabase.CreateFolder("Assets/Content", "Locations");
        }
    }
}

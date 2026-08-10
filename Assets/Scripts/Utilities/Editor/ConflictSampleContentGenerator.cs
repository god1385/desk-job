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

            var hallway = LoadOrCreateLocation("hallway", "Школьный коридор");
            var classroom = LoadOrCreateLocation("classroom", "Класс 7Б");

            CreateChanceConflict(hallway);
            CreateConditionedConflict(classroom);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Sample conflicts generated in Content/Conflicts.");
        }

        private static LocationDefinition LoadOrCreateLocation(string id, string displayName)
        {
            var path = $"{LocationsFolder}/{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<LocationDefinition>(path);
            if (existing != null)
            {
                existing.SetIdentity(id, displayName);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            var location = ScriptableObject.CreateInstance<LocationDefinition>();
            AssetDatabase.CreateAsset(location, path);
            location.SetIdentity(id, displayName);
            EditorUtility.SetDirty(location);
            return location;
        }

        private static void CreateChanceConflict(LocationDefinition location)
        {
            var path = $"{ConflictsFolder}/noise_in_hallway.asset";
            var conflict = LoadOrCreateConflict(path);

            conflict.SetContent(
                "noise_in_hallway",
                "Шум в коридоре",
                location,
                null,
                null,
                "Двое учеников шумят у окон и мешают соседнему классу.",
                ConflictUrgency.Normal,
                false);

            var choices = conflict.GetChoicesMutable();
            choices.Clear();

            var calm = new ConflictChoice();
            calm.SetLabel("Сделать замечание");
            calm.GetConsequencesMutable().Add(new StatDelta(StatTarget.Students, -1));
            calm.GetConsequencesMutable().Add(new StatDelta(StatTarget.Administration, 1));
            choices.Add(calm);

            var ignore = new ConflictChoice();
            ignore.SetLabel("Пройти мимо");
            ignore.GetConsequencesMutable().Add(new StatDelta(StatTarget.Students, 1));
            ignore.GetConsequencesMutable().Add(new StatDelta(StatTarget.Administration, -1));
            choices.Add(ignore);

            var spawn = conflict.GetSpawnMutable();
            spawn.SetUseAppearanceConditions(false);
            spawn.SetCycleAppearChance(0.65f);

            EditorUtility.SetDirty(conflict);
        }

        private static void CreateConditionedConflict(LocationDefinition location)
        {
            var path = $"{ConflictsFolder}/test_cheating.asset";
            var conflict = LoadOrCreateConflict(path);

            conflict.SetContent(
                "test_cheating",
                "Списывание на самостоятельной",
                location,
                null,
                null,
                "Ученик пытается списать у соседа во время самостоятельной работы.",
                ConflictUrgency.Urgent,
                true);

            var choices = conflict.GetChoicesMutable();
            choices.Clear();

            var takeAway = new ConflictChoice();
            takeAway.SetLabel("Забрать работу");
            takeAway.GetConsequencesMutable().Add(new StatDelta(StatTarget.Students, -2));
            takeAway.GetConsequencesMutable().Add(new StatDelta(StatTarget.Administration, 1));
            choices.Add(takeAway);

            var callColleague = new ConflictChoice();
            callColleague.SetLabel("Позвать коллегу");
            callColleague.SetParticipant(true, ConflictParticipantType.Colleague, ParticipantRating.Two);
            callColleague.GetFailureConsequencesMutable().Add(new StatDelta(StatTarget.Students, 1));
            callColleague.GetFailureConsequencesMutable().Add(new StatDelta(StatTarget.Administration, -2));
            callColleague.GetNeutralConsequencesMutable().Add(new StatDelta(StatTarget.Students, 1));
            callColleague.GetNeutralConsequencesMutable().Add(new StatDelta(StatTarget.Administration, 1));
            callColleague.GetSuccessConsequencesMutable().Add(new StatDelta(StatTarget.Students, 2));
            callColleague.GetSuccessConsequencesMutable().Add(new StatDelta(StatTarget.Administration, 2));
            choices.Add(callColleague);

            var warn = new ConflictChoice();
            warn.SetLabel("Сделать предупреждение");
            warn.GetConsequencesMutable().Add(new StatDelta(StatTarget.Students, -1));
            warn.GetConsequencesMutable().Add(new StatDelta(StatTarget.Health, -1));
            choices.Add(warn);

            var spawn = conflict.GetSpawnMutable();
            spawn.SetUseAppearanceConditions(true);
            spawn.SetUseConditionAppearChance(false);
            spawn.SetConditions(
                SchoolWeekDay.Monday | SchoolWeekDay.Wednesday | SchoolWeekDay.Friday,
                new GameTimeOfDay(9, 0),
                new GameTimeOfDay(12, 30),
                2f);

            EditorUtility.SetDirty(conflict);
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

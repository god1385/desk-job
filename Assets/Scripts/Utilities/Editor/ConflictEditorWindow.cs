using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Desk.Core.Conflict;
using Desk.Core.School;
using Desk.Core.Stats;
using UnityEditor;
using UnityEngine;

namespace Desk.Utilities.Editor
{
    public class ConflictEditorWindow : EditorWindow
    {
        private const string ConflictsFolder = "Assets/Content/Conflicts";
        private const string LocationsFolder = "Assets/Content/Locations";
        private const float ListWidth = 280f;

        private readonly List<ConflictDefinition> _conflicts = new();
        private readonly List<string> _validationMessages = new();

        private string _search = string.Empty;
        private Vector2 _listScroll;
        private Vector2 _formScroll;
        private Vector2 _previewScroll;
        private ConflictDefinition _selected;
        private SerializedObject _serialized;
        private int _previewChoiceIndex;

        [MenuItem("Desk Job/Conflict Editor")]
        public static void Open() => GetWindow<ConflictEditorWindow>("Conflict Editor");

        private void OnEnable() => RefreshConflictList();

        private void OnFocus() => RefreshConflictList();

        private void OnGUI()
        {
            EnsureFolders();

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawListPanel();
                DrawFormPanel();
                DrawPreviewPanel();
            }
        }

        private void DrawListPanel()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(ListWidth)))
            {
                EditorGUILayout.LabelField("Conflicts", EditorStyles.boldLabel);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Create", GUILayout.Height(22)))
                        CreateConflict();

                    using (new EditorGUI.DisabledScope(_selected == null))
                    {
                        if (GUILayout.Button("Duplicate", GUILayout.Height(22)))
                            DuplicateSelected();

                        if (GUILayout.Button("Delete", GUILayout.Height(22)))
                            DeleteSelected();
                    }
                }

                _search = EditorGUILayout.TextField("Search", _search);

                _listScroll = EditorGUILayout.BeginScrollView(_listScroll);

                foreach (var conflict in FilteredConflicts())
                {
                    var label = string.IsNullOrWhiteSpace(conflict.Title)
                        ? conflict.name
                        : conflict.Title;

                    if (!string.IsNullOrWhiteSpace(conflict.Id))
                        label = $"[{conflict.Id}] {label}";

                    var selected = conflict == _selected;
                    var next = GUILayout.Toggle(selected, label, "Button");
                    if (next && !selected)
                        Select(conflict);
                }

                EditorGUILayout.EndScrollView();

                if (GUILayout.Button("Refresh"))
                    RefreshConflictList();
            }
        }

        private void DrawFormPanel()
        {
            using (new EditorGUILayout.VerticalScope())
            {
                EditorGUILayout.LabelField("Conflict Data", EditorStyles.boldLabel);

                if (_selected == null || _serialized == null)
                {
                    EditorGUILayout.HelpBox("Select or create a conflict.", MessageType.Info);
                    return;
                }

                _serialized.Update();
                _formScroll = EditorGUILayout.BeginScrollView(_formScroll);

                DrawIdentityAndPresentation();
                EditorGUILayout.Space(8);
                DrawChoices();
                EditorGUILayout.Space(8);
                DrawSpawnBlock();
                EditorGUILayout.Space(8);
                DrawValidation();

                EditorGUILayout.EndScrollView();

                if (_serialized.ApplyModifiedProperties())
                {
                    EditorUtility.SetDirty(_selected);
                    ValidateSelected();
                }
            }
        }

        private void DrawIdentityAndPresentation()
        {
            EditorGUILayout.PropertyField(_serialized.FindProperty("id"));
            EditorGUILayout.PropertyField(_serialized.FindProperty("title"));
            EditorGUILayout.PropertyField(_serialized.FindProperty("urgency"));
            EditorGUILayout.PropertyField(
                _serialized.FindProperty("isOneShot"),
                new GUIContent("Одноразовый конфликт", "Если пройден — больше не появится."));
            EditorGUILayout.PropertyField(_serialized.FindProperty("description"));
            EditorGUILayout.PropertyField(_serialized.FindProperty("illustration"));
            EditorGUILayout.PropertyField(_serialized.FindProperty("sfx"));

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(_serialized.FindProperty("location"));
                if (GUILayout.Button("New Location", GUILayout.Width(110)))
                    CreateLocationAndAssign();
            }
        }

        private void DrawChoices()
        {
            var choices = _serialized.FindProperty("choices");
            EditorGUILayout.LabelField("Choices", EditorStyles.boldLabel);

            for (var i = 0; i < choices.arraySize; i++)
            {
                var choice = choices.GetArrayElementAtIndex(i);
                using (new EditorGUILayout.VerticalScope("box"))
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField($"Choice {i + 1}", EditorStyles.boldLabel);
                        if (GUILayout.Button("↑", GUILayout.Width(24)) && i > 0)
                            choices.MoveArrayElement(i, i - 1);
                        if (GUILayout.Button("↓", GUILayout.Width(24)) && i < choices.arraySize - 1)
                            choices.MoveArrayElement(i, i + 1);
                        if (GUILayout.Button("X", GUILayout.Width(24)))
                        {
                            choices.DeleteArrayElementAtIndex(i);
                            break;
                        }
                    }

                    EditorGUILayout.PropertyField(choice.FindPropertyRelative("label"));
                    var requires = choice.FindPropertyRelative("requiresParticipant");
                    EditorGUILayout.PropertyField(requires, new GUIContent("Requires Participant"));

                    if (requires.boolValue)
                    {
                        EditorGUILayout.PropertyField(
                            choice.FindPropertyRelative("participantType"),
                            new GUIContent("Participant Type"));

                        EditorGUILayout.PropertyField(
                            choice.FindPropertyRelative("requiredRating"),
                            new GUIContent(
                                "Required Rating",
                                "1–3. Ниже = негативный исход, равно = нейтральный, выше = успешный."));

                        EditorGUILayout.HelpBox(
                            "Рейтинг участника ниже требуемого → Failure, равен → Neutral, выше → Success.",
                            MessageType.None);

                        EditorGUILayout.PropertyField(
                            choice.FindPropertyRelative("failureConsequences"),
                            new GUIContent("Failure Consequences (rating < required)"),
                            true);
                        EditorGUILayout.PropertyField(
                            choice.FindPropertyRelative("neutralConsequences"),
                            new GUIContent("Neutral Consequences (rating = required)"),
                            true);
                        EditorGUILayout.PropertyField(
                            choice.FindPropertyRelative("successConsequences"),
                            new GUIContent("Success Consequences (rating > required)"),
                            true);
                    }
                    else
                    {
                        EditorGUILayout.PropertyField(choice.FindPropertyRelative("consequences"), true);
                    }
                }
            }

            if (GUILayout.Button("Add Choice"))
            {
                choices.arraySize++;
                var added = choices.GetArrayElementAtIndex(choices.arraySize - 1);
                added.FindPropertyRelative("label").stringValue = "New choice";
                added.FindPropertyRelative("requiresParticipant").boolValue = false;
                added.FindPropertyRelative("participantType").enumValueIndex = (int)ConflictParticipantType.None;
                added.FindPropertyRelative("requiredRating").enumValueIndex = 1;
                added.FindPropertyRelative("consequences").arraySize = 0;
                added.FindPropertyRelative("failureConsequences").arraySize = 0;
                added.FindPropertyRelative("neutralConsequences").arraySize = 0;
                added.FindPropertyRelative("successConsequences").arraySize = 0;
            }
        }

        private void DrawSpawnBlock()
        {
            var spawn = _serialized.FindProperty("spawn");
            EditorGUILayout.LabelField("Appearance", EditorStyles.boldLabel);

            using (new EditorGUILayout.VerticalScope("box"))
            {
                var useConditions = spawn.FindPropertyRelative("useAppearanceConditions");
                useConditions.boolValue = EditorGUILayout.ToggleLeft(
                    "Будут ли условия появления?",
                    useConditions.boolValue);

                EditorGUILayout.Space(4);

                if (useConditions.boolValue)
                {
                    EditorGUILayout.HelpBox(
                        "Если не выставить шанс появления, то каждый раз при выполнении условий конфликт будет появляться.",
                        MessageType.Info);

                    DrawDaysMask(spawn.FindPropertyRelative("days"));
                    DrawTimeOfDay(spawn.FindPropertyRelative("timeFrom"), "Time From");
                    DrawTimeOfDay(spawn.FindPropertyRelative("timeTo"), "Time To");
                    EditorGUILayout.PropertyField(spawn.FindPropertyRelative("weight"));

                    var useConditionChance = spawn.FindPropertyRelative("useConditionAppearChance");
                    useConditionChance.boolValue = EditorGUILayout.ToggleLeft(
                        "Есть шанс появления?",
                        useConditionChance.boolValue);

                    if (useConditionChance.boolValue)
                    {
                        var chance = spawn.FindPropertyRelative("cycleAppearChance");
                        chance.floatValue = EditorGUILayout.Slider(
                            "Шанс появления при условиях",
                            chance.floatValue,
                            0f,
                            1f);
                    }
                }
                else
                {
                    EditorGUILayout.HelpBox(
                        "Конфликт появляется в обычном игровом цикле по заданному шансу.",
                        MessageType.None);

                    var chance = spawn.FindPropertyRelative("cycleAppearChance");
                    chance.floatValue = EditorGUILayout.Slider(
                        "Шанс появления в обычном цикле",
                        chance.floatValue,
                        0f,
                        1f);
                }
            }
        }

        private static void DrawDaysMask(SerializedProperty daysProperty)
        {
            var current = (SchoolWeekDay)daysProperty.intValue;
            var next = (SchoolWeekDay)EditorGUILayout.EnumFlagsField("Days", current);
            daysProperty.intValue = (int)next;
        }

        private static void DrawTimeOfDay(SerializedProperty property, string label)
        {
            var hour = property.FindPropertyRelative("hour");
            var minute = property.FindPropertyRelative("minute");

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PrefixLabel(label);
                hour.intValue = Mathf.Clamp(EditorGUILayout.IntField(hour.intValue, GUILayout.Width(40)), 0, 23);
                GUILayout.Label(":", GUILayout.Width(10));
                minute.intValue = Mathf.Clamp(EditorGUILayout.IntField(minute.intValue, GUILayout.Width(40)), 0, 59);
            }
        }

        private void DrawValidation()
        {
            ValidateSelected();

            if (_validationMessages.Count == 0)
            {
                EditorGUILayout.HelpBox("Validation OK", MessageType.Info);
                return;
            }

            var builder = new StringBuilder();
            for (var i = 0; i < _validationMessages.Count; i++)
                builder.AppendLine("• " + _validationMessages[i]);

            EditorGUILayout.HelpBox(builder.ToString(), MessageType.Warning);
        }

        private void DrawPreviewPanel()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(320f)))
            {
                EditorGUILayout.LabelField("Conflict Preview", EditorStyles.boldLabel);

                if (_selected == null)
                {
                    EditorGUILayout.HelpBox("Nothing selected.", MessageType.None);
                    return;
                }

                _previewScroll = EditorGUILayout.BeginScrollView(_previewScroll);

                using (new EditorGUILayout.VerticalScope("box"))
                {
                    var locationName = _selected.Location != null
                        ? _selected.Location.DisplayName
                        : "—";

                    EditorGUILayout.LabelField(_selected.Title, EditorStyles.boldLabel);
                    EditorGUILayout.LabelField($"Location: {locationName}");
                    EditorGUILayout.LabelField($"Urgency: {_selected.Urgency} ({_selected.ReactionSeconds:0}s)");
                    EditorGUILayout.LabelField(_selected.IsOneShot ? "One-shot: yes" : "One-shot: no");
                    EditorGUILayout.Space(4);
                    EditorGUILayout.LabelField("Description", EditorStyles.miniBoldLabel);
                    EditorGUILayout.LabelField(_selected.Description, EditorStyles.wordWrappedLabel);
                    EditorGUILayout.Space(8);
                    EditorGUILayout.LabelField("Actions", EditorStyles.miniBoldLabel);

                    for (var i = 0; i < _selected.Choices.Count; i++)
                    {
                        var choice = _selected.Choices[i];
                        var pressed = GUILayout.Toggle(_previewChoiceIndex == i, choice.Label, "Button");
                        if (pressed)
                            _previewChoiceIndex = i;

                        EditorGUILayout.LabelField(FormatConsequences(choice), EditorStyles.miniLabel);

                        if (choice.RequiresParticipant)
                        {
                            EditorGUILayout.LabelField(
                                $"Requires: {choice.ParticipantType}, rating {choice.RequiredRating}",
                                EditorStyles.miniLabel);
                        }
                    }

                    EditorGUILayout.Space(8);
                    EditorGUILayout.LabelField("Spawn", EditorStyles.miniBoldLabel);
                    EditorGUILayout.LabelField(FormatSpawn(_selected.Spawn), EditorStyles.wordWrappedMiniLabel);
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private static string FormatConsequences(ConflictChoice choice)
        {
            if (!choice.RequiresParticipant)
            {
                if (choice.Consequences.Count == 0)
                    return "No consequences";

                return string.Join(", ", choice.Consequences.Select(FormatDelta));
            }

            return
                $"Fail(<{choice.RequiredRating}): {FormatDeltaList(choice.FailureConsequences)}\n" +
                $"Neutral(={choice.RequiredRating}): {FormatDeltaList(choice.NeutralConsequences)}\n" +
                $"Success(>{choice.RequiredRating}): {FormatDeltaList(choice.SuccessConsequences)}";
        }

        private static string FormatDeltaList(IReadOnlyList<StatDelta> deltas)
        {
            if (deltas.Count == 0)
                return "—";

            return string.Join(", ", deltas.Select(FormatDelta));
        }

        private static string FormatDelta(StatDelta delta)
        {
            var sign = delta.Value > 0 ? "+" : string.Empty;
            return $"{delta.Target} {sign}{delta.Value}";
        }

        private static string FormatSpawn(ConflictSpawnConfig spawn)
        {
            if (spawn.UseAppearanceConditions)
            {
                var chanceText = spawn.UseConditionAppearChance
                    ? $", chance {spawn.CycleAppearChance:0.##}"
                    : ", chance off (always when conditions match)";

                return $"Conditions: {spawn.Days}, {spawn.TimeFrom}-{spawn.TimeTo}, weight {spawn.Weight:0.##}{chanceText}";
            }

            return $"Cycle chance: {spawn.CycleAppearChance:0.##}";
        }

        private IEnumerable<ConflictDefinition> FilteredConflicts()
        {
            if (string.IsNullOrWhiteSpace(_search))
                return _conflicts;

            var query = _search.Trim();
            return _conflicts.Where(conflict =>
                ContainsIgnoreCase(conflict.Id, query) ||
                ContainsIgnoreCase(conflict.Title, query) ||
                ContainsIgnoreCase(conflict.name, query) ||
                ContainsIgnoreCase(conflict.Description, query));
        }

        private static bool ContainsIgnoreCase(string source, string query) =>
            !string.IsNullOrEmpty(source) &&
            source.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        private void RefreshConflictList()
        {
            EnsureFolders();
            _conflicts.Clear();

            var guids = AssetDatabase.FindAssets("t:ConflictDefinition", new[] { ConflictsFolder });
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var asset = AssetDatabase.LoadAssetAtPath<ConflictDefinition>(path);
                if (asset != null)
                    _conflicts.Add(asset);
            }

            _conflicts.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase));

            if (_selected != null && !_conflicts.Contains(_selected))
                Select(null);
            else if (_selected != null)
                Select(_selected);
        }

        private void Select(ConflictDefinition conflict)
        {
            _selected = conflict;
            _serialized = conflict != null ? new SerializedObject(conflict) : null;
            _previewChoiceIndex = 0;
            ValidateSelected();
        }

        private void CreateConflict()
        {
            EnsureFolders();

            var asset = CreateInstance<ConflictDefinition>();
            var path = AssetDatabase.GenerateUniqueAssetPath($"{ConflictsFolder}/Conflict.asset");
            AssetDatabase.CreateAsset(asset, path);

            asset.SetContent(
                Path.GetFileNameWithoutExtension(path).ToLowerInvariant(),
                "New Conflict",
                null,
                null,
                null,
                "Describe the conflict.",
                ConflictUrgency.Normal);

            asset.GetChoicesMutable().Add(new ConflictChoice());
            asset.GetChoicesMutable()[0].SetLabel("Option A");
            asset.GetSpawnMutable().SetUseAppearanceConditions(false);
            asset.GetSpawnMutable().SetCycleAppearChance(0.5f);

            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            RefreshConflictList();
            Select(asset);
            Selection.activeObject = asset;
        }

        private void DuplicateSelected()
        {
            if (_selected == null)
                return;

            var sourcePath = AssetDatabase.GetAssetPath(_selected);
            var newPath = AssetDatabase.GenerateUniqueAssetPath(sourcePath);
            if (!AssetDatabase.CopyAsset(sourcePath, newPath))
                return;

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            RefreshConflictList();

            var copy = AssetDatabase.LoadAssetAtPath<ConflictDefinition>(newPath);
            if (copy != null)
            {
                copy.SetContent(
                    copy.Id + "_copy",
                    copy.Title + " Copy",
                    copy.Location,
                    copy.Illustration,
                    copy.Sfx,
                    copy.Description,
                    copy.Urgency);
                EditorUtility.SetDirty(copy);
                AssetDatabase.SaveAssets();
                Select(copy);
            }
        }

        private void DeleteSelected()
        {
            if (_selected == null)
                return;

            var path = AssetDatabase.GetAssetPath(_selected);
            if (!EditorUtility.DisplayDialog("Delete Conflict", $"Delete {_selected.name}?", "Delete", "Cancel"))
                return;

            AssetDatabase.DeleteAsset(path);
            AssetDatabase.Refresh();
            Select(null);
            RefreshConflictList();
        }

        private void CreateLocationAndAssign()
        {
            EnsureFolders();

            var location = CreateInstance<LocationDefinition>();
            var path = AssetDatabase.GenerateUniqueAssetPath($"{LocationsFolder}/Location.asset");
            AssetDatabase.CreateAsset(location, path);
            location.SetIdentity(Path.GetFileNameWithoutExtension(path).ToLowerInvariant(), "New Location");
            EditorUtility.SetDirty(location);
            AssetDatabase.SaveAssets();

            _serialized.FindProperty("location").objectReferenceValue = location;
            _serialized.ApplyModifiedProperties();
            EditorUtility.SetDirty(_selected);
        }

        private void ValidateSelected()
        {
            _validationMessages.Clear();
            if (_selected == null)
                return;

            if (string.IsNullOrWhiteSpace(_selected.Id))
                _validationMessages.Add("Id is empty.");

            if (string.IsNullOrWhiteSpace(_selected.Description))
                _validationMessages.Add("Description is empty.");

            if (_selected.Location == null)
                _validationMessages.Add("Location is not assigned.");

            if (_selected.Choices.Count == 0)
                _validationMessages.Add("At least one choice is required.");

            for (var i = 0; i < _selected.Choices.Count; i++)
            {
                var choice = _selected.Choices[i];
                if (string.IsNullOrWhiteSpace(choice.Label))
                    _validationMessages.Add($"Choice {i + 1}: label is empty.");

                if (choice.RequiresParticipant && choice.ParticipantType == ConflictParticipantType.None)
                    _validationMessages.Add($"Choice {i + 1}: participant type is None.");

                if (choice.RequiresParticipant)
                {
                    if (choice.FailureConsequences.Count == 0 &&
                        choice.NeutralConsequences.Count == 0 &&
                        choice.SuccessConsequences.Count == 0)
                    {
                        _validationMessages.Add($"Choice {i + 1}: participant outcomes have no consequences.");
                    }
                }
            }

            var spawn = _selected.Spawn;
            if (spawn.UseAppearanceConditions)
            {
                if (spawn.Days == SchoolWeekDay.None)
                    _validationMessages.Add("Appearance conditions: no days selected.");

                if (spawn.Weight <= 0f)
                    _validationMessages.Add("Appearance conditions: weight must be > 0.");
            }
            else if (spawn.CycleAppearChance is < 0f or > 1f)
            {
                _validationMessages.Add("Cycle appear chance must be in range 0..1.");
            }

            if (!string.IsNullOrWhiteSpace(_selected.Id))
            {
                var duplicates = _conflicts.Count(conflict =>
                    conflict != _selected &&
                    string.Equals(conflict.Id, _selected.Id, StringComparison.OrdinalIgnoreCase));

                if (duplicates > 0)
                    _validationMessages.Add($"Duplicate Id '{_selected.Id}'.");
            }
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

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Desk.Core.Characters;
using Desk.Core.Conflict;
using UnityEditor;
using UnityEngine;

namespace Desk.Utilities.Editor
{
    public class CharacterEditorWindow : EditorWindow
    {
        private const string CharactersFolder = "Assets/Content/Characters";
        private const float ListWidth = 260f;

        private readonly List<CharacterDefinition> _characters = new();
        private string _search = string.Empty;
        private Vector2 _listScroll;
        private Vector2 _formScroll;
        private CharacterDefinition _selected;
        private SerializedObject _serialized;

        [MenuItem("Desk Job/Character Editor")]
        public static void Open() => GetWindow<CharacterEditorWindow>("Character Editor");

        private void OnEnable() => RefreshList();

        private void OnFocus() => RefreshList();

        private void OnGUI()
        {
            EnsureFolders();

            using (new EditorGUILayout.HorizontalScope())
            {
                DrawList();
                DrawForm();
            }
        }

        private void DrawList()
        {
            using (new EditorGUILayout.VerticalScope(GUILayout.Width(ListWidth)))
            {
                EditorGUILayout.LabelField("Characters", EditorStyles.boldLabel);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Create"))
                        CreateCharacter();

                    using (new EditorGUI.DisabledScope(_selected == null))
                    {
                        if (GUILayout.Button("Delete"))
                            DeleteSelected();
                    }
                }

                _search = EditorGUILayout.TextField("Search", _search);
                _listScroll = EditorGUILayout.BeginScrollView(_listScroll);

                foreach (var character in Filtered())
                {
                    var label = string.IsNullOrWhiteSpace(character.DisplayName)
                        ? character.name
                        : character.Role == CharacterRole.None
                            ? $"{character.DisplayName} ({character.Kind})"
                            : $"{character.DisplayName} ({character.Kind}, {character.Role})";

                    var selected = character == _selected;
                    if (GUILayout.Toggle(selected, label, "Button") && !selected)
                        Select(character);
                }

                EditorGUILayout.EndScrollView();
            }
        }

        private void DrawForm()
        {
            using (new EditorGUILayout.VerticalScope())
            {
                EditorGUILayout.LabelField("Character Data", EditorStyles.boldLabel);

                if (_selected == null || _serialized == null)
                {
                    EditorGUILayout.HelpBox("Select or create a character.", MessageType.Info);
                    return;
                }

                _serialized.Update();
                _formScroll = EditorGUILayout.BeginScrollView(_formScroll);
                EditorGUILayout.PropertyField(_serialized.FindProperty("id"));
                EditorGUILayout.PropertyField(_serialized.FindProperty("displayName"));
                EditorGUILayout.PropertyField(_serialized.FindProperty("kind"));
                EditorGUILayout.PropertyField(
                    _serialized.FindProperty("role"),
                    new GUIContent("Role", "Тег для кейсов «Требует участия»: психолог, завуч, методобъединение…"));
                EditorGUILayout.PropertyField(_serialized.FindProperty("rating"));
                EditorGUILayout.PropertyField(_serialized.FindProperty("portrait"));
                EditorGUILayout.EndScrollView();

                if (_serialized.ApplyModifiedProperties())
                    EditorUtility.SetDirty(_selected);
            }
        }

        private IEnumerable<CharacterDefinition> Filtered()
        {
            if (string.IsNullOrWhiteSpace(_search))
                return _characters;

            var query = _search.Trim();
            return _characters.Where(character =>
                Contains(character.Id, query) ||
                Contains(character.DisplayName, query) ||
                Contains(character.name, query));
        }

        private static bool Contains(string source, string query) =>
            !string.IsNullOrEmpty(source) &&
            source.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;

        private void RefreshList()
        {
            EnsureFolders();
            _characters.Clear();

            var guids = AssetDatabase.FindAssets("t:CharacterDefinition", new[] { CharactersFolder });
            for (var i = 0; i < guids.Length; i++)
            {
                var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                var asset = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
                if (asset != null)
                    _characters.Add(asset);
            }

            _characters.Sort((a, b) => string.Compare(a.Id, b.Id, StringComparison.OrdinalIgnoreCase));

            if (_selected != null && !_characters.Contains(_selected))
                Select(null);
            else if (_selected != null)
                Select(_selected);
        }

        private void Select(CharacterDefinition character)
        {
            _selected = character;
            _serialized = character != null ? new SerializedObject(character) : null;
        }

        private void CreateCharacter()
        {
            EnsureFolders();
            var asset = CreateInstance<CharacterDefinition>();
            var path = AssetDatabase.GenerateUniqueAssetPath($"{CharactersFolder}/Character.asset");
            AssetDatabase.CreateAsset(asset, path);
            asset.SetContent(
                Path.GetFileNameWithoutExtension(path).ToLowerInvariant(),
                "New Character",
                CharacterKind.Student,
                ParticipantRating.One,
                null);
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            RefreshList();
            Select(asset);
        }

        private void DeleteSelected()
        {
            if (_selected == null)
                return;

            var path = AssetDatabase.GetAssetPath(_selected);
            if (!EditorUtility.DisplayDialog("Delete Character", $"Delete {_selected.name}?", "Delete", "Cancel"))
                return;

            AssetDatabase.DeleteAsset(path);
            Select(null);
            RefreshList();
        }

        private static void EnsureFolders()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Content"))
                AssetDatabase.CreateFolder("Assets", "Content");

            if (!AssetDatabase.IsValidFolder(CharactersFolder))
                AssetDatabase.CreateFolder("Assets/Content", "Characters");
        }
    }
}

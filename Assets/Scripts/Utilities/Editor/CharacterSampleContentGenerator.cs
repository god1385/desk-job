using System.Collections.Generic;
using Desk.Core.Characters;
using Desk.Core.Conflict;
using UnityEditor;
using UnityEngine;

namespace Desk.Utilities.Editor
{
    public static class CharacterSampleContentGenerator
    {
        private const string CharactersFolder = "Assets/Content/Characters";

        [MenuItem("Desk Job/Generate Sample Characters")]
        public static void Generate()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Content"))
                AssetDatabase.CreateFolder("Assets", "Content");

            if (!AssetDatabase.IsValidFolder(CharactersFolder))
                AssetDatabase.CreateFolder("Assets/Content", "Characters");

            var students = new[]
            {
                ("student_anna", "Анна", ParticipantRating.Two),
                ("student_ivan", "Иван", ParticipantRating.One),
                ("student_masha", "Маша", ParticipantRating.Three),
                ("student_petya", "Петя", ParticipantRating.One),
                ("student_lena", "Лена", ParticipantRating.Two),
                ("student_kolya", "Коля", ParticipantRating.Three)
            };

            var colleagues = new[]
            {
                ("colleague_olga", "Ольга Петровна", ParticipantRating.Two),
                ("colleague_sergey", "Сергей Иванович", ParticipantRating.Three),
                ("colleague_marina", "Марина Викторовна", ParticipantRating.One),
                ("colleague_igor", "Игорь Степанович", ParticipantRating.Two)
            };

            var list = new List<CharacterDefinition>();

            for (var i = 0; i < students.Length; i++)
                list.Add(CreateCharacter(students[i].Item1, students[i].Item2, CharacterKind.Student, students[i].Item3));

            for (var i = 0; i < colleagues.Length; i++)
                list.Add(CreateCharacter(colleagues[i].Item1, colleagues[i].Item2, CharacterKind.Colleague, colleagues[i].Item3));

            var catalogPath = $"{CharactersFolder}/CharacterCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<CharacterCatalog>(catalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<CharacterCatalog>();
                AssetDatabase.CreateAsset(catalog, catalogPath);
            }

            var mutable = catalog.GetMutable();
            mutable.Clear();
            mutable.AddRange(list);
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"Sample characters generated: {list.Count}.");
        }

        private static CharacterDefinition CreateCharacter(
            string id,
            string displayName,
            CharacterKind kind,
            ParticipantRating rating)
        {
            var path = $"{CharactersFolder}/{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<CharacterDefinition>();
                AssetDatabase.CreateAsset(existing, path);
            }

            existing.SetContent(id, displayName, kind, rating, null);
            EditorUtility.SetDirty(existing);
            return existing;
        }
    }
}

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
                ("colleague_olga", "Ольга Петровна", ParticipantRating.Two, CharacterRole.None),
                ("colleague_sergey", "Сергей Иванович", ParticipantRating.Three, CharacterRole.None),
                ("colleague_marina", "Марина Викторовна", ParticipantRating.One, CharacterRole.HomeroomTeacher),
                ("colleague_igor", "Игорь Степанович", ParticipantRating.Two, CharacterRole.None),
                ("colleague_psychologist", "Анна Львовна", ParticipantRating.Two, CharacterRole.Psychologist),
                ("colleague_methodist", "Татьяна Борисовна", ParticipantRating.Two, CharacterRole.Methodist),
                ("colleague_inclusion", "Надежда Юрьевна", ParticipantRating.Two, CharacterRole.InclusionSpecialist),
                ("colleague_tutor", "Виктор Павлович", ParticipantRating.Two, CharacterRole.Tutor),
                ("colleague_assistant", "Елена Игоревна", ParticipantRating.One, CharacterRole.Assistant),
                ("colleague_subject", "Дмитрий Олегович", ParticipantRating.Two, CharacterRole.SubjectTeacher)
            };

            var parents = new[]
            {
                ("parent_elena", "Елена Сергеевна", ParticipantRating.Two),
                ("parent_dmitry", "Дмитрий Павлов", ParticipantRating.One)
            };

            var administration = new[]
            {
                ("admin_director", "Ирина Валерьевна", ParticipantRating.Three, CharacterRole.None),
                ("admin_zavuch", "Павел Николаевич", ParticipantRating.Two, CharacterRole.Deputy)
            };

            var partners = new[]
            {
                ("partner_museum", "Музей «Город»", ParticipantRating.Two, CharacterRole.None),
                ("partner_factory", "Завод «Горизонт»", ParticipantRating.One, CharacterRole.Sponsor)
            };

            var list = new List<CharacterDefinition>();

            for (var i = 0; i < students.Length; i++)
                list.Add(CreateCharacter(students[i].Item1, students[i].Item2, CharacterKind.Student, students[i].Item3));

            for (var i = 0; i < colleagues.Length; i++)
                list.Add(CreateCharacter(
                    colleagues[i].Item1,
                    colleagues[i].Item2,
                    CharacterKind.Colleague,
                    colleagues[i].Item3,
                    colleagues[i].Item4));

            for (var i = 0; i < parents.Length; i++)
                list.Add(CreateCharacter(parents[i].Item1, parents[i].Item2, CharacterKind.Parent, parents[i].Item3));

            for (var i = 0; i < administration.Length; i++)
                list.Add(CreateCharacter(
                    administration[i].Item1,
                    administration[i].Item2,
                    CharacterKind.Administration,
                    administration[i].Item3,
                    administration[i].Item4));

            for (var i = 0; i < partners.Length; i++)
                list.Add(CreateCharacter(
                    partners[i].Item1,
                    partners[i].Item2,
                    CharacterKind.Partner,
                    partners[i].Item3,
                    partners[i].Item4));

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
            ParticipantRating rating,
            CharacterRole role = CharacterRole.None)
        {
            var path = $"{CharactersFolder}/{id}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<CharacterDefinition>(path);
            if (existing == null)
            {
                existing = ScriptableObject.CreateInstance<CharacterDefinition>();
                AssetDatabase.CreateAsset(existing, path);
            }

            existing.SetContent(id, displayName, kind, rating, null);
            existing.SetRole(role);
            EditorUtility.SetDirty(existing);
            return existing;
        }
    }
}

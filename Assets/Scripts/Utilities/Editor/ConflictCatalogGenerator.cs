using System.Collections.Generic;
using Desk.Core.Conflict;
using UnityEditor;
using UnityEngine;

namespace Desk.Utilities.Editor
{
    public static class ConflictCatalogGenerator
    {
        [MenuItem("Desk Job/Generate Conflict Catalog")]
        public static void Generate()
        {
            const string folder = "Assets/Content/Conflicts";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets/Content", "Conflicts");

            var path = $"{folder}/ConflictCatalog.asset";
            var catalog = AssetDatabase.LoadAssetAtPath<ConflictCatalogAsset>(path);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<ConflictCatalogAsset>();
                AssetDatabase.CreateAsset(catalog, path);
            }

            var guids = AssetDatabase.FindAssets("t:ConflictDefinition", new[] { folder });
            var list = new List<ConflictDefinition>();
            for (var i = 0; i < guids.Length; i++)
            {
                var assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);
                var conflict = AssetDatabase.LoadAssetAtPath<ConflictDefinition>(assetPath);
                if (conflict != null)
                    list.Add(conflict);
            }

            var so = new SerializedObject(catalog);
            var prop = so.FindProperty("conflicts");
            prop.arraySize = list.Count;
            for (var i = 0; i < list.Count; i++)
                prop.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log($"Conflict catalog updated with {list.Count} conflicts.");
        }
    }
}

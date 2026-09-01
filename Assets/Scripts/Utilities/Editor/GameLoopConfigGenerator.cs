using Desk.Core.GameLoop;
using UnityEditor;
using UnityEngine;

namespace Desk.Utilities.Editor
{
    public static class GameLoopConfigGenerator
    {
        [MenuItem("Desk Job/Create Default Game Loop Config")]
        public static void Create()
        {
            const string folder = "Assets/Content";
            if (!AssetDatabase.IsValidFolder(folder))
                AssetDatabase.CreateFolder("Assets", "Content");

            var path = $"{folder}/GameLoopConfig.asset";
            var existing = AssetDatabase.LoadAssetAtPath<GameLoopConfig>(path);
            if (existing != null)
            {
                Selection.activeObject = existing;
                EditorGUIUtility.PingObject(existing);
                return;
            }

            var config = ScriptableObject.CreateInstance<GameLoopConfig>();
            AssetDatabase.CreateAsset(config, path);
            AssetDatabase.SaveAssets();
            Selection.activeObject = config;
            Debug.Log($"Created {path}");
        }
    }
}

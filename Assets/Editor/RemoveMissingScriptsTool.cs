#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TimeShooter
{
    public static class RemoveMissingScriptsTool
    {
        private const string DefaultMapPrefabPath = "Assets/Resources/Maps/DefaultMap.prefab";

        [MenuItem("Tools/TimeShooter/Remove Missing Scripts (DefaultMap Prefab)")]
        public static void RemoveMissingScriptsFromDefaultMap()
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(DefaultMapPrefabPath))
            {
                Debug.LogWarning("DefaultMap prefab not found at: " + DefaultMapPrefabPath);
                return;
            }

            int removed = RemoveMissingScriptsFromPrefab(DefaultMapPrefabPath);
            Debug.Log($"Removed {removed} missing script(s) from {DefaultMapPrefabPath}.");
        }

        [MenuItem("Tools/TimeShooter/Remove Missing Scripts (Selected Prefabs)")]
        public static void RemoveMissingScriptsFromSelectedPrefabs()
        {
            var selected = Selection.assetGUIDs;
            if (selected == null || selected.Length == 0)
            {
                Debug.LogWarning("Select one or more prefab assets in the Project window.");
                return;
            }

            int totalRemoved = 0;
            int processed = 0;
            foreach (var guid in selected)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                totalRemoved += RemoveMissingScriptsFromPrefab(path);
                processed++;
            }

            Debug.Log($"Processed {processed} prefab(s). Removed {totalRemoved} missing script(s).");
        }

        [MenuItem("Tools/TimeShooter/Remove Missing Scripts (All Prefabs)")]
        public static void RemoveMissingScriptsFromAllPrefabs()
        {
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            int totalRemoved = 0;

            try
            {
                for (int i = 0; i < prefabGuids.Length; i++)
                {
                    string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                    if (string.IsNullOrEmpty(path))
                    {
                        continue;
                    }

                    float progress = prefabGuids.Length > 0 ? (float)i / prefabGuids.Length : 1f;
                    EditorUtility.DisplayProgressBar("Removing Missing Scripts", path, progress);
                    totalRemoved += RemoveMissingScriptsFromPrefab(path);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            Debug.Log($"Removed {totalRemoved} missing script(s) from all prefabs.");
        }

        private static int RemoveMissingScriptsFromPrefab(string path)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            int removed = RemoveMissingScriptsInHierarchy(root);

            if (removed > 0)
            {
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }

            PrefabUtility.UnloadPrefabContents(root);
            return removed;
        }

        private static int RemoveMissingScriptsInHierarchy(GameObject root)
        {
            int removed = 0;
            if (root == null)
            {
                return removed;
            }

            var stack = new Stack<Transform>();
            stack.Push(root.transform);
            while (stack.Count > 0)
            {
                var current = stack.Pop();
                if (current == null)
                {
                    continue;
                }

                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(current.gameObject);

                for (int i = 0; i < current.childCount; i++)
                {
                    stack.Push(current.GetChild(i));
                }
            }

            return removed;
        }
    }
}
#endif

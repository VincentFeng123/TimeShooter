#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TimeShooter
{
    public static class SciFiWarehouseScriptDisabler
    {
        private const string PackageRoot = "Assets/SciFi Warehouse Kit";

        [MenuItem("Tools/TimeShooter/Disable SciFi Warehouse Kit Scripts (Scene + Prefabs)")]
        public static void DisableAll()
        {
            var scriptTypes = GetSciFiWarehouseScriptTypes();
            if (scriptTypes.Count == 0)
            {
                Debug.LogWarning("No MonoBehaviour scripts found under: " + PackageRoot);
                return;
            }

            int disabledInScene = DisableInOpenScenes(scriptTypes);
            int disabledInPrefabs = DisableInPrefabs(scriptTypes);

            Debug.Log($"Disabled {disabledInScene} component(s) in open scenes and {disabledInPrefabs} in prefabs.");
        }

        [MenuItem("Tools/TimeShooter/Disable SciFi Warehouse Kit Scripts (Scene Only)")]
        public static void DisableSceneOnly()
        {
            var scriptTypes = GetSciFiWarehouseScriptTypes();
            if (scriptTypes.Count == 0)
            {
                Debug.LogWarning("No MonoBehaviour scripts found under: " + PackageRoot);
                return;
            }

            int disabledInScene = DisableInOpenScenes(scriptTypes);
            Debug.Log($"Disabled {disabledInScene} component(s) in open scenes.");
        }

        [MenuItem("Tools/TimeShooter/Disable SciFi Warehouse Kit Scripts (Prefabs Only)")]
        public static void DisablePrefabsOnly()
        {
            var scriptTypes = GetSciFiWarehouseScriptTypes();
            if (scriptTypes.Count == 0)
            {
                Debug.LogWarning("No MonoBehaviour scripts found under: " + PackageRoot);
                return;
            }

            int disabledInPrefabs = DisableInPrefabs(scriptTypes);
            Debug.Log($"Disabled {disabledInPrefabs} component(s) in prefabs.");
        }

        private static HashSet<Type> GetSciFiWarehouseScriptTypes()
        {
            var result = new HashSet<Type>();
            if (!AssetDatabase.IsValidFolder(PackageRoot))
            {
                return result;
            }

            string[] guids = AssetDatabase.FindAssets("t:MonoScript", new[] { PackageRoot });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(path);
                if (script == null)
                {
                    continue;
                }

                var type = script.GetClass();
                if (type == null)
                {
                    continue;
                }

                if (typeof(MonoBehaviour).IsAssignableFrom(type))
                {
                    result.Add(type);
                }
            }

            return result;
        }

        private static int DisableInOpenScenes(HashSet<Type> types)
        {
            int disabled = 0;
            var allBehaviours = Resources.FindObjectsOfTypeAll<MonoBehaviour>();
            foreach (var behaviour in allBehaviours)
            {
                if (behaviour == null)
                {
                    continue;
                }

                if (EditorUtility.IsPersistent(behaviour))
                {
                    continue; // asset/prefab, not scene
                }

                if (behaviour.gameObject == null || !behaviour.gameObject.scene.IsValid() || !behaviour.gameObject.scene.isLoaded)
                {
                    continue;
                }

                if (!types.Contains(behaviour.GetType()))
                {
                    continue;
                }

                if (behaviour.enabled)
                {
                    Undo.RecordObject(behaviour, "Disable SciFi Warehouse Script");
                    behaviour.enabled = false;
                    EditorUtility.SetDirty(behaviour);
                    disabled++;
                }
            }

            return disabled;
        }

        private static int DisableInPrefabs(HashSet<Type> types)
        {
            int disabled = 0;
            string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });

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
                    EditorUtility.DisplayProgressBar("Disabling SciFi Warehouse Scripts", path, progress);

                    var root = PrefabUtility.LoadPrefabContents(path);
                    bool changed = false;

                    var behaviours = root.GetComponentsInChildren<MonoBehaviour>(true);
                    foreach (var behaviour in behaviours)
                    {
                        if (behaviour == null)
                        {
                            continue;
                        }

                        if (!types.Contains(behaviour.GetType()))
                        {
                            continue;
                        }

                        if (behaviour.enabled)
                        {
                            behaviour.enabled = false;
                            EditorUtility.SetDirty(behaviour);
                            changed = true;
                            disabled++;
                        }
                    }

                    if (changed)
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                    }

                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            return disabled;
        }
    }
}
#endif

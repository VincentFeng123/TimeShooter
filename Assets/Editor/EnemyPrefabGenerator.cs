#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TimeShooter
{
    public static class EnemyPrefabGenerator
    {
        private const string ResourcesFolder = "Assets/Resources";
        private const string EnemiesFolder = "Assets/Resources/Enemies";
        private const string MaterialsFolder = "Assets/Resources/Enemies/Materials";

        private struct EnemyPrefabDefinition
        {
            public string Name;
            public Vector3 Scale;
            public Color Color;
        }

        private static readonly EnemyPrefabDefinition[] EnemyPrefabs =
        {
            new EnemyPrefabDefinition
            {
                Name = "MeleeEnemy",
                Scale = new Vector3(0.7f, 1.4f, 0.7f),
                Color = new Color(0.85f, 0.2f, 0.2f, 1f)
            },
            new EnemyPrefabDefinition
            {
                Name = "ShortRangeEnemy",
                Scale = new Vector3(0.9f, 1.05f, 0.9f),
                Color = new Color(0.95f, 0.55f, 0.2f, 1f)
            },
            new EnemyPrefabDefinition
            {
                Name = "SniperEnemy",
                Scale = new Vector3(0.55f, 1.25f, 0.55f),
                Color = new Color(0.95f, 0.85f, 0.25f, 1f)
            },
            new EnemyPrefabDefinition
            {
                Name = "DroneOperatorEnemy",
                Scale = new Vector3(0.7f, 1.1f, 0.7f),
                Color = new Color(0.25f, 0.55f, 0.95f, 1f)
            },
            new EnemyPrefabDefinition
            {
                Name = "DroneEnemy",
                Scale = new Vector3(0.55f, 0.55f, 0.55f),
                Color = new Color(0.2f, 0.9f, 0.9f, 1f)
            },
            new EnemyPrefabDefinition
            {
                Name = "TurretEnemy",
                Scale = new Vector3(0.9f, 0.7f, 0.9f),
                Color = new Color(0.6f, 0.6f, 0.6f, 1f)
            },
            new EnemyPrefabDefinition
            {
                Name = "LandMine",
                Scale = new Vector3(0.8f, 0.2f, 0.8f),
                Color = new Color(0.2f, 0.45f, 0.25f, 1f)
            },
            new EnemyPrefabDefinition
            {
                Name = "MiniBossEnemy",
                Scale = new Vector3(1.3f, 1.8f, 1.3f),
                Color = new Color(0.65f, 0.15f, 0.75f, 1f)
            }
        };

        [InitializeOnLoadMethod]
        private static void AutoGenerateOnLoad()
        {
            if (Application.isPlaying)
            {
                return;
            }

            if (!AnyPrefabsNeedEnsure())
            {
                return;
            }

            Generate();
        }

        [MenuItem("Tools/TimeShooter/Generate Enemy Prefabs")]
        public static void Generate()
        {
            EnsureFolder(ResourcesFolder);
            EnsureFolder(EnemiesFolder);
            EnsureFolder(MaterialsFolder);

            foreach (var definition in EnemyPrefabs)
            {
                EnsurePrefab(definition);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Enemy prefabs generated under " + EnemiesFolder);
        }

        private static bool AnyPrefabsNeedEnsure()
        {
            for (int i = 0; i < EnemyPrefabs.Length; i++)
            {
                string path = Path.Combine(EnemiesFolder, EnemyPrefabs[i].Name + ".prefab").Replace("\\", "/");
                if (!File.Exists(path))
                {
                    return true;
                }

                var root = PrefabUtility.LoadPrefabContents(path);
                bool needs = root.GetComponent<EnemyPlacement>() == null;
                if (!needs)
                {
                    EnemyPlacement placement = root.GetComponent<EnemyPlacement>();
                    if (placement != null && placement.Type != GetEnemyTypeForName(EnemyPrefabs[i].Name))
                    {
                        needs = true;
                    }
                }
                PrefabUtility.UnloadPrefabContents(root);
                if (needs)
                {
                    return true;
                }
            }

            return false;
        }

        private static void EnsurePrefab(EnemyPrefabDefinition definition)
        {
            string path = Path.Combine(EnemiesFolder, definition.Name + ".prefab").Replace("\\", "/");
            if (File.Exists(path))
            {
                var prefabRoot = PrefabUtility.LoadPrefabContents(path);
                bool changed = false;
                var placement = prefabRoot.GetComponent<EnemyPlacement>();
                if (placement == null)
                {
                    placement = prefabRoot.AddComponent<EnemyPlacement>();
                    changed = true;
                }

                EnemyType type = GetEnemyTypeForName(definition.Name);
                if (placement.Type != type)
                {
                    placement.Type = type;
                    changed = true;
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(prefabRoot, path);
                }

                PrefabUtility.UnloadPrefabContents(prefabRoot);
                return;
            }

            var root = GameObject.CreatePrimitive(PrimitiveType.Cube);
            root.name = definition.Name;
            root.transform.localScale = definition.Scale;
            var renderer = root.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = GetOrCreateMaterial(definition.Name + "Mat", definition.Color);
            }
            var placementNew = root.AddComponent<EnemyPlacement>();
            placementNew.Type = GetEnemyTypeForName(definition.Name);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static EnemyType GetEnemyTypeForName(string name)
        {
            switch (name)
            {
                case "MeleeEnemy":
                    return EnemyType.Melee;
                case "ShortRangeEnemy":
                    return EnemyType.ShortRange;
                case "SniperEnemy":
                    return EnemyType.Sniper;
                case "DroneOperatorEnemy":
                    return EnemyType.DroneOperator;
                case "DroneEnemy":
                    return EnemyType.Drone;
                case "TurretEnemy":
                    return EnemyType.Turret;
                case "LandMine":
                    return EnemyType.LandMine;
                case "MiniBossEnemy":
                    return EnemyType.MiniBoss;
                default:
                    return EnemyType.Melee;
            }
        }

        private static void EnsureFolder(string folderPath)
        {
            if (AssetDatabase.IsValidFolder(folderPath))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folderPath);
            string name = Path.GetFileName(folderPath);
            if (!string.IsNullOrEmpty(parent) && !string.IsNullOrEmpty(name))
            {
                EnsureFolder(parent.Replace("\\", "/"));
                AssetDatabase.CreateFolder(parent.Replace("\\", "/"), name);
            }
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            string path = Path.Combine(MaterialsFolder, name + ".mat").Replace("\\", "/");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                EnsureMaterialShader(material);
                return material;
            }

            var shader = GetPreferredShader();
            material = new Material(shader != null ? shader : Shader.Find("Standard"));
            material.color = color;
            material.name = name;
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Shader GetPreferredShader()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }
            if (shader == null)
            {
                shader = Shader.Find("Sprites/Default");
            }
            return shader;
        }

        private static void EnsureMaterialShader(Material material)
        {
            if (material == null)
            {
                return;
            }

            var shader = GetPreferredShader();
            if (shader == null || material.shader == shader)
            {
                return;
            }

            material.shader = shader;
        }
    }
}
#endif

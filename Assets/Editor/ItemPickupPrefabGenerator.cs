#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace TimeShooter
{
    public static class ItemPickupPrefabGenerator
    {
        private const string ResourcesFolder = "Assets/Resources";
        private const string PickupsFolder = "Assets/Resources/Pickups";
        private const string MaterialsFolder = "Assets/Resources/Pickups/Materials";
        private const string ModelsFolder = "Assets/Resources/Models";

        private struct ItemPickupDefinition
        {
            public string Name;
            public ItemId ItemId;
            public string ModelName;
            public Color FallbackColor;
            public PrimitiveType FallbackPrimitive;
        }

        private struct WeaponPickupDefinition
        {
            public string Name;
            public WeaponId WeaponId;
            public string ModelName;
            public Color FallbackColor;
        }

        private static readonly ItemPickupDefinition[] ItemPickups =
        {
            new ItemPickupDefinition
            {
                Name = "Bandage",
                ItemId = ItemId.Bandage,
                ModelName = "BandageModel",
                FallbackColor = new Color(0.95f, 0.95f, 0.95f),
                FallbackPrimitive = PrimitiveType.Cube
            },
            new ItemPickupDefinition
            {
                Name = "SmallMedkit",
                ItemId = ItemId.SmallMedkit,
                ModelName = "SmallMedkitModel",
                FallbackColor = new Color(0.2f, 0.8f, 0.4f),
                FallbackPrimitive = PrimitiveType.Cube
            },
            new ItemPickupDefinition
            {
                Name = "LargeMedkit",
                ItemId = ItemId.LargeMedkit,
                ModelName = "LargeMedkitModel",
                FallbackColor = new Color(0.85f, 0.2f, 0.2f),
                FallbackPrimitive = PrimitiveType.Cube
            },
            new ItemPickupDefinition
            {
                Name = "Adrenaline",
                ItemId = ItemId.AdrenalineShot,
                ModelName = "AdrenalineModel",
                FallbackColor = new Color(0.95f, 0.6f, 0.1f),
                FallbackPrimitive = PrimitiveType.Cube
            },
            new ItemPickupDefinition
            {
                Name = "NanoInjector",
                ItemId = ItemId.NanoInjector,
                ModelName = "NanoInjectorModel",
                FallbackColor = new Color(0.5f, 0.9f, 1f),
                FallbackPrimitive = PrimitiveType.Cube
            },
            new ItemPickupDefinition
            {
                Name = "LightArmor",
                ItemId = ItemId.LightArmor,
                ModelName = "LightArmorModel",
                FallbackColor = new Color(0.35f, 0.55f, 0.7f),
                FallbackPrimitive = PrimitiveType.Cube
            },
            new ItemPickupDefinition
            {
                Name = "MediumArmor",
                ItemId = ItemId.MediumArmor,
                ModelName = "MediumArmorModel",
                FallbackColor = new Color(0.3f, 0.4f, 0.6f),
                FallbackPrimitive = PrimitiveType.Cube
            },
            new ItemPickupDefinition
            {
                Name = "HeavyArmor",
                ItemId = ItemId.HeavyArmor,
                ModelName = "HeavyArmorModel",
                FallbackColor = new Color(0.2f, 0.28f, 0.45f),
                FallbackPrimitive = PrimitiveType.Cube
            },
            new ItemPickupDefinition
            {
                Name = "Grenade",
                ItemId = ItemId.Grenade,
                ModelName = "GrenadeModel",
                FallbackColor = new Color(0.3f, 0.35f, 0.35f),
                FallbackPrimitive = PrimitiveType.Sphere
            },
            new ItemPickupDefinition
            {
                Name = "OverrideModule",
                ItemId = ItemId.OverrideModule,
                ModelName = null,
                FallbackColor = new Color(0.65f, 0.65f, 0.9f),
                FallbackPrimitive = PrimitiveType.Cube
            }
        };

        private static readonly WeaponPickupDefinition[] WeaponPickups =
        {
            new WeaponPickupDefinition
            {
                Name = "BaseRifle",
                WeaponId = WeaponId.BaseRifle,
                ModelName = "RifleModel",
                FallbackColor = new Color(0.7f, 0.7f, 0.7f)
            },
            new WeaponPickupDefinition
            {
                Name = "Smg",
                WeaponId = WeaponId.Smg,
                ModelName = "SmgModel",
                FallbackColor = new Color(0.6f, 0.6f, 0.6f)
            },
            new WeaponPickupDefinition
            {
                Name = "Shotgun",
                WeaponId = WeaponId.Shotgun,
                ModelName = "ShotgunModel",
                FallbackColor = new Color(0.6f, 0.5f, 0.45f)
            },
            new WeaponPickupDefinition
            {
                Name = "PrecisionPistol",
                WeaponId = WeaponId.PrecisionPistol,
                ModelName = "GPistolModel",
                FallbackColor = new Color(0.55f, 0.55f, 0.55f)
            },
            new WeaponPickupDefinition
            {
                Name = "MarksmanRifle",
                WeaponId = WeaponId.MarksmanRifle,
                ModelName = "MarksmanModel",
                FallbackColor = new Color(0.65f, 0.65f, 0.65f)
            },
            new WeaponPickupDefinition
            {
                Name = "EmpLauncher",
                WeaponId = WeaponId.EmpLauncher,
                ModelName = "EmpLauncherModel",
                FallbackColor = new Color(0.5f, 0.65f, 0.7f)
            },
            new WeaponPickupDefinition
            {
                Name = "Knife",
                WeaponId = WeaponId.Knife,
                ModelName = "KnifeModel",
                FallbackColor = new Color(0.55f, 0.55f, 0.6f)
            }
        };

        [InitializeOnLoadMethod]
        private static void AutoGenerateOnLoad()
        {
            if (Application.isPlaying)
            {
                return;
            }

            if (!AnyPrefabsMissing())
            {
                return;
            }

            Generate();
        }

        [MenuItem("Tools/TimeShooter/Generate Pickup Prefabs")]
        public static void Generate()
        {
            EnsureFolder(ResourcesFolder);
            EnsureFolder(PickupsFolder);
            EnsureFolder(MaterialsFolder);

            for (int i = 0; i < ItemPickups.Length; i++)
            {
                EnsureItemPrefab(ItemPickups[i]);
            }

            for (int i = 0; i < WeaponPickups.Length; i++)
            {
                EnsureWeaponPrefab(WeaponPickups[i]);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Pickup prefabs generated under " + PickupsFolder);
        }

        [MenuItem("Tools/TimeShooter/Convert Selected Models To Pickups")]
        public static void ConvertSelectedModelsToPickups()
        {
            var selection = Selection.gameObjects;
            if (selection == null || selection.Length == 0)
            {
                Debug.LogWarning("Select one or more model GameObjects in the scene to convert.");
                return;
            }

            int converted = 0;
            int skipped = 0;
            for (int i = 0; i < selection.Length; i++)
            {
                var root = selection[i];
                if (root == null)
                {
                    skipped++;
                    continue;
                }

                if (TryConfigurePickupFromSelection(root, out string reason))
                {
                    converted++;
                    EditorUtility.SetDirty(root);
                    EditorSceneManager.MarkSceneDirty(root.scene);
                }
                else
                {
                    skipped++;
                    if (!string.IsNullOrEmpty(reason))
                    {
                        Debug.LogWarning(reason, root);
                    }
                }
            }

            Debug.Log($"Converted {converted} object(s) to pickups, skipped {skipped}.");
        }

        private static bool AnyPrefabsMissing()
        {
            for (int i = 0; i < ItemPickups.Length; i++)
            {
                if (!File.Exists(GetPrefabPath(ItemPickups[i].Name)))
                {
                    return true;
                }
            }

            for (int i = 0; i < WeaponPickups.Length; i++)
            {
                if (!File.Exists(GetPrefabPath(WeaponPickups[i].Name)))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryConfigurePickupFromSelection(GameObject root, out string reason)
        {
            reason = null;
            string prefabName = GetPrefabOrObjectName(root);
            string cleanName = CleanName(root.name);

            if (TryGetWeaponDefinition(prefabName, cleanName, out WeaponPickupDefinition weaponDefinition))
            {
                EnsurePickupRoot(root, true, ItemId.Bandage, weaponDefinition.FallbackColor, PrimitiveType.Cube);
                var pickup = root.GetComponent<ItemPickup>();
                if (pickup != null)
                {
                    pickup.isWeapon = true;
                    pickup.weaponId = weaponDefinition.WeaponId;
                }
                return true;
            }

            if (TryGetItemDefinition(prefabName, cleanName, out ItemPickupDefinition itemDefinition))
            {
                EnsurePickupRoot(root, false, itemDefinition.ItemId, itemDefinition.FallbackColor, itemDefinition.FallbackPrimitive);
                return true;
            }

            reason = $"No pickup mapping found for '{root.name}'.";
            return false;
        }

        private static string GetPrefabOrObjectName(GameObject root)
        {
            var source = PrefabUtility.GetCorrespondingObjectFromSource(root);
            return source != null ? source.name : root.name;
        }

        private static string CleanName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return string.Empty;
            }

            const string cloneSuffix = "(Clone)";
            if (name.EndsWith(cloneSuffix, StringComparison.Ordinal))
            {
                name = name.Substring(0, name.Length - cloneSuffix.Length).TrimEnd();
            }

            const string pickupPrefix = "Pickup_";
            if (name.StartsWith(pickupPrefix, StringComparison.Ordinal))
            {
                name = name.Substring(pickupPrefix.Length);
            }

            return name;
        }

        private static bool TryGetWeaponDefinition(string prefabName, string cleanName, out WeaponPickupDefinition definition)
        {
            for (int i = 0; i < WeaponPickups.Length; i++)
            {
                var candidate = WeaponPickups[i];
                if (NameMatches(candidate.ModelName, prefabName, cleanName) ||
                    NameMatches(candidate.Name, prefabName, cleanName) ||
                    NameMatches(candidate.WeaponId.ToString(), prefabName, cleanName))
                {
                    definition = candidate;
                    return true;
                }
            }

            definition = default;
            return false;
        }

        private static bool TryGetItemDefinition(string prefabName, string cleanName, out ItemPickupDefinition definition)
        {
            for (int i = 0; i < ItemPickups.Length; i++)
            {
                var candidate = ItemPickups[i];
                if (NameMatches(candidate.ModelName, prefabName, cleanName) ||
                    NameMatches(candidate.Name, prefabName, cleanName) ||
                    NameMatches(candidate.ItemId.ToString(), prefabName, cleanName))
                {
                    definition = candidate;
                    return true;
                }
            }

            definition = default;
            return false;
        }

        private static bool NameMatches(string candidate, string nameA, string nameB)
        {
            if (string.IsNullOrEmpty(candidate))
            {
                return false;
            }

            return string.Equals(candidate, nameA, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(candidate, nameB, StringComparison.OrdinalIgnoreCase);
        }

        private static void EnsureItemPrefab(ItemPickupDefinition definition)
        {
            string path = GetPrefabPath(definition.Name);
            if (File.Exists(path))
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                bool changed = EnsurePickupRoot(root, false, definition.ItemId, definition.FallbackColor, definition.FallbackPrimitive);
                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                PrefabUtility.UnloadPrefabContents(root);
                return;
            }

            var rootNew = CreatePickupRoot(definition.Name, false, definition.ModelName, definition.FallbackColor,
                definition.FallbackPrimitive);
            var pickup = rootNew.AddComponent<ItemPickup>();
            pickup.isWeapon = false;
            pickup.itemId = definition.ItemId;
            pickup.itemCount = 1;

            PrefabUtility.SaveAsPrefabAsset(rootNew, path);
            UnityEngine.Object.DestroyImmediate(rootNew);
        }

        private static void EnsureWeaponPrefab(WeaponPickupDefinition definition)
        {
            string path = GetPrefabPath(definition.Name);
            if (File.Exists(path))
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                bool changed = EnsurePickupRoot(root, true, ItemId.Bandage, definition.FallbackColor, PrimitiveType.Cube);
                var existingPickup = root.GetComponent<ItemPickup>();
                if (existingPickup != null)
                {
                    if (!existingPickup.isWeapon || existingPickup.weaponId != definition.WeaponId)
                    {
                        existingPickup.isWeapon = true;
                        existingPickup.weaponId = definition.WeaponId;
                        changed = true;
                    }
                }
                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                PrefabUtility.UnloadPrefabContents(root);
                return;
            }

            var rootNew = CreatePickupRoot(definition.Name, true, definition.ModelName, definition.FallbackColor,
                PrimitiveType.Cube);
            var pickup = rootNew.AddComponent<ItemPickup>();
            pickup.isWeapon = true;
            pickup.weaponId = definition.WeaponId;

            PrefabUtility.SaveAsPrefabAsset(rootNew, path);
            UnityEngine.Object.DestroyImmediate(rootNew);
        }

        private static bool EnsurePickupRoot(GameObject root, bool isWeapon, ItemId itemId, Color fallbackColor,
            PrimitiveType fallbackPrimitive)
        {
            bool changed = false;
            var pickup = root.GetComponent<ItemPickup>();
            if (pickup == null)
            {
                pickup = root.AddComponent<ItemPickup>();
                changed = true;
            }

            if (pickup.isWeapon != isWeapon)
            {
                pickup.isWeapon = isWeapon;
                changed = true;
            }

            if (!isWeapon && pickup.itemId != itemId)
            {
                pickup.itemId = itemId;
                changed = true;
            }

            if (!isWeapon)
            {
                if (pickup.itemCount != 1)
                {
                    pickup.itemCount = 1;
                    changed = true;
                }
            }

            var collider = root.GetComponent<BoxCollider>();
            if (collider == null)
            {
                collider = root.AddComponent<BoxCollider>();
                changed = true;
            }

            if (!collider.isTrigger)
            {
                collider.isTrigger = true;
                changed = true;
            }

            Vector3 desiredSize = isWeapon ? new Vector3(0.9f, 0.35f, 0.35f) : new Vector3(0.45f, 0.45f, 0.45f);
            if (collider.size != desiredSize)
            {
                collider.size = desiredSize;
                changed = true;
            }

            if (!HasAnyRenderer(root))
            {
                CreateFallbackVisual(root.transform, fallbackColor, fallbackPrimitive);
                changed = true;
            }

            return changed;
        }

        private static GameObject CreatePickupRoot(string name, bool isWeapon, string modelName, Color fallbackColor,
            PrimitiveType fallbackPrimitive)
        {
            var root = new GameObject("Pickup_" + name);
            var collider = root.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = isWeapon ? new Vector3(0.9f, 0.35f, 0.35f) : new Vector3(0.45f, 0.45f, 0.45f);

            if (!string.IsNullOrEmpty(modelName))
            {
                var model = LoadModelPrefab(modelName);
                if (model != null)
                {
                    var instance = PrefabUtility.InstantiatePrefab(model) as GameObject;
                    if (instance != null)
                    {
                        instance.transform.SetParent(root.transform, false);
                        instance.transform.localPosition = Vector3.zero;
                        instance.transform.localRotation = Quaternion.identity;
                        instance.transform.localScale = Vector3.one;
                        DisableChildColliders(instance);
                        return root;
                    }
                }
            }

            CreateFallbackVisual(root.transform, fallbackColor, fallbackPrimitive);
            return root;
        }

        private static GameObject LoadModelPrefab(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            string path = Path.Combine(ModelsFolder, name + ".prefab").Replace("\\", "/");
            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static bool HasAnyRenderer(GameObject root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            return renderers != null && renderers.Length > 0;
        }

        private static void CreateFallbackVisual(Transform parent, Color color, PrimitiveType primitiveType)
        {
            var visual = GameObject.CreatePrimitive(primitiveType);
            visual.name = "Visual";
            visual.transform.SetParent(parent, false);
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one * 0.35f;

            var renderer = visual.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = GetOrCreateMaterial(parent.name + "Mat", color);
            }

            var collider = visual.GetComponent<Collider>();
            if (collider != null)
            {
                UnityEngine.Object.DestroyImmediate(collider);
            }
        }

        private static Material GetOrCreateMaterial(string name, Color color)
        {
            EnsureFolder(MaterialsFolder);
            string path = Path.Combine(MaterialsFolder, name + ".mat").Replace("\\", "/");
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit");
                if (shader == null)
                {
                    shader = Shader.Find("Standard");
                }

                material = new Material(shader);
                material.color = color;
                AssetDatabase.CreateAsset(material, path);
                return material;
            }

            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void DisableChildColliders(GameObject root)
        {
            var colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                colliders[i].enabled = false;
            }
        }

        private static string GetPrefabPath(string name)
        {
            return Path.Combine(PickupsFolder, "Pickup_" + name + ".prefab").Replace("\\", "/");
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
    }
}
#endif

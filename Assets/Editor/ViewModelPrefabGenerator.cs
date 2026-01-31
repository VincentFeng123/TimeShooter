#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TimeShooter
{
    public static class ViewModelPrefabGenerator
    {
        private const string ResourcesFolder = "Assets/Resources";
        private const string ModelsFolder = "Assets/Resources/Models";
        private const string MaterialsFolder = "Assets/Resources/Models/Materials";
        private const float HandCenterZ = 0.18f;
        private const float HandDepth = 0.12f;
        private const float HandTipZ = HandCenterZ + HandDepth * 0.5f;
        private const float GrenadeRadius = 0.09f;
        private const float BandageHalfZ = 0.06f;
        private const float KnifeHandleHalfZ = 0.09f;
        private const float KnifeBladeOffsetFromHandle = 0.17f;
        private static readonly string[] PrefabNames =
        {
            "HandModel",
            "RifleModel",
            "SmgModel",
            "ShotgunModel",
            "GPistolModel",
            "MarksmanModel",
            "EmpLauncherModel",
            "GrenadeModel",
            "KnifeModel",
            "BandageModel",
            "SmallMedkitModel",
            "LargeMedkitModel",
            "AdrenalineModel",
            "NanoInjectorModel",
            "LightArmorModel",
            "MediumArmorModel",
            "HeavyArmorModel"
        };

        [InitializeOnLoadMethod]
        private static void AutoGenerateMissing()
        {
            if (Application.isPlaying)
            {
                return;
            }

            if (!AnyPrefabsMissing())
            {
                return;
            }

            GenerateMissing();
        }

        [MenuItem("Tools/TimeShooter/Generate Missing ViewModel Prefabs")]
        public static void GenerateMissing()
        {
            EnsureFolder(ResourcesFolder);
            EnsureFolder(ModelsFolder);
            EnsureFolder(MaterialsFolder);

            CreatePrefabIfMissing("HandModel", BuildHandModel);
            CreatePrefabIfMissing("RifleModel", BuildRifleModel);
            CreatePrefabIfMissing("SmgModel", BuildSmgModel);
            CreatePrefabIfMissing("ShotgunModel", BuildShotgunModel);
            CreatePrefabIfMissing("GPistolModel", BuildPistolModel);
            CreatePrefabIfMissing("MarksmanModel", BuildMarksmanModel);
            CreatePrefabIfMissing("EmpLauncherModel", BuildEmpLauncherModel);
            CreatePrefabIfMissing("GrenadeModel", BuildGrenadeModel);
            CreatePrefabIfMissing("KnifeModel", BuildKnifeModel);
            CreatePrefabIfMissing("BandageModel", BuildBandageModel);
            CreatePrefabIfMissing("SmallMedkitModel", BuildSmallMedkitModel);
            CreatePrefabIfMissing("LargeMedkitModel", BuildLargeMedkitModel);
            CreatePrefabIfMissing("AdrenalineModel", BuildAdrenalineModel);
            CreatePrefabIfMissing("NanoInjectorModel", BuildNanoInjectorModel);
            CreatePrefabIfMissing("LightArmorModel", BuildLightArmorModel);
            CreatePrefabIfMissing("MediumArmorModel", BuildMediumArmorModel);
            CreatePrefabIfMissing("HeavyArmorModel", BuildHeavyArmorModel);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        [MenuItem("Tools/TimeShooter/Generate ViewModel Prefabs")]
        public static void Generate()
        {
            EnsureFolder(ResourcesFolder);
            EnsureFolder(ModelsFolder);
            EnsureFolder(MaterialsFolder);

            CreatePrefab("HandModel", BuildHandModel);
            CreatePrefab("RifleModel", BuildRifleModel);
            CreatePrefab("SmgModel", BuildSmgModel);
            CreatePrefab("ShotgunModel", BuildShotgunModel);
            CreatePrefab("GPistolModel", BuildPistolModel);
            CreatePrefab("MarksmanModel", BuildMarksmanModel);
            CreatePrefab("EmpLauncherModel", BuildEmpLauncherModel);
            CreatePrefab("GrenadeModel", BuildGrenadeModel);
            CreatePrefab("KnifeModel", BuildKnifeModel);
            CreatePrefab("BandageModel", BuildBandageModel);
            CreatePrefab("SmallMedkitModel", BuildSmallMedkitModel);
            CreatePrefab("LargeMedkitModel", BuildLargeMedkitModel);
            CreatePrefab("AdrenalineModel", BuildAdrenalineModel);
            CreatePrefab("NanoInjectorModel", BuildNanoInjectorModel);
            CreatePrefab("LightArmorModel", BuildLightArmorModel);
            CreatePrefab("MediumArmorModel", BuildMediumArmorModel);
            CreatePrefab("HeavyArmorModel", BuildHeavyArmorModel);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("View model prefabs generated under " + ModelsFolder);
        }

        [MenuItem("Tools/TimeShooter/Repair ViewModel Prefabs")]
        public static void Repair()
        {
            EnsureFolder(ResourcesFolder);
            EnsureFolder(ModelsFolder);
            EnsureFolder(MaterialsFolder);

            bool anyChanged = false;
            var materialSet = new System.Collections.Generic.HashSet<Material>();
            for (int i = 0; i < PrefabNames.Length; i++)
            {
                string name = PrefabNames[i];
                string path = Path.Combine(ModelsFolder, name + ".prefab").Replace("\\", "/");
                if (!File.Exists(path))
                {
                    continue;
                }

                var root = PrefabUtility.LoadPrefabContents(path);
                bool changed = false;

                var renderers = root.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in renderers)
                {
                    if (renderer == null)
                    {
                        continue;
                    }

                    if (renderer.sharedMaterial == null)
                    {
                        if (TryGetMaterialForObjectName(renderer.gameObject.name, out Material mat))
                        {
                            renderer.sharedMaterial = mat;
                            changed = true;
                        }
                        continue;
                    }

                    if (materialSet.Add(renderer.sharedMaterial))
                    {
                        if (EnsureMaterialShader(renderer.sharedMaterial))
                        {
                            changed = true;
                        }
                    }
                }

                if (name == "HandModel")
                {
                    changed |= FixHandPosition(root);
                }
                else
                {
                    changed |= FixItemPositions(root);
                }

                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    anyChanged = true;
                }

                PrefabUtility.UnloadPrefabContents(root);
            }

            if (anyChanged)
            {
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }

            Debug.Log("View model prefabs repaired under " + ModelsFolder);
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

        private static void CreatePrefab(string name, System.Action<GameObject> build)
        {
            var root = new GameObject(name);
            build?.Invoke(root);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            string path = Path.Combine(ModelsFolder, name + ".prefab").Replace("\\", "/");
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static void CreatePrefabIfMissing(string name, System.Action<GameObject> build)
        {
            string path = Path.Combine(ModelsFolder, name + ".prefab").Replace("\\", "/");
            if (File.Exists(path))
            {
                return;
            }

            var root = new GameObject(name);
            build?.Invoke(root);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static bool AnyPrefabsMissing()
        {
            for (int i = 0; i < PrefabNames.Length; i++)
            {
                string path = Path.Combine(ModelsFolder, PrefabNames[i] + ".prefab").Replace("\\", "/");
                if (!File.Exists(path))
                {
                    return true;
                }
            }

            return false;
        }

        private static GameObject CreatePrimitive(PrimitiveType type, string name, Transform parent, Vector3 position,
            Vector3 scale, Quaternion rotation, string materialName, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localRotation = rotation;

            var renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = GetOrCreateMaterial(materialName, color);
            }

            var collider = go.GetComponent<Collider>();
            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            return go;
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

        private static bool EnsureMaterialShader(Material material)
        {
            if (material == null)
            {
                return false;
            }

            var shader = GetPreferredShader();
            if (shader == null || material.shader == shader)
            {
                return false;
            }

            material.shader = shader;
            return true;
        }

        private static bool TryGetMaterialForObjectName(string objectName, out Material material)
        {
            switch (objectName)
            {
                case "GunBody":
                    material = GetOrCreateMaterial("RifleBodyMat", new Color(0.1f, 0.1f, 0.12f, 1f));
                    return true;
                case "GunBarrel":
                    material = GetOrCreateMaterial("RifleBarrelMat", new Color(0.2f, 0.22f, 0.26f, 1f));
                    return true;
                case "PistolBody":
                    material = GetOrCreateMaterial("PistolBodyMat", new Color(0.12f, 0.12f, 0.14f, 1f));
                    return true;
                case "PistolBarrel":
                    material = GetOrCreateMaterial("PistolBarrelMat", new Color(0.22f, 0.24f, 0.28f, 1f));
                    return true;
                case "SmgBody":
                    material = GetOrCreateMaterial("SmgBodyMat", new Color(0.12f, 0.12f, 0.16f, 1f));
                    return true;
                case "SmgBarrel":
                    material = GetOrCreateMaterial("SmgBarrelMat", new Color(0.2f, 0.22f, 0.25f, 1f));
                    return true;
                case "SmgMag":
                    material = GetOrCreateMaterial("SmgMagMat", new Color(0.15f, 0.15f, 0.18f, 1f));
                    return true;
                case "ShotgunBody":
                    material = GetOrCreateMaterial("ShotgunBodyMat", new Color(0.16f, 0.14f, 0.12f, 1f));
                    return true;
                case "ShotgunBarrel":
                    material = GetOrCreateMaterial("ShotgunBarrelMat", new Color(0.2f, 0.22f, 0.26f, 1f));
                    return true;
                case "ShotgunPump":
                    material = GetOrCreateMaterial("ShotgunPumpMat", new Color(0.25f, 0.2f, 0.16f, 1f));
                    return true;
                case "MarksmanBody":
                    material = GetOrCreateMaterial("MarksmanBodyMat", new Color(0.1f, 0.1f, 0.12f, 1f));
                    return true;
                case "MarksmanBarrel":
                    material = GetOrCreateMaterial("MarksmanBarrelMat", new Color(0.2f, 0.22f, 0.26f, 1f));
                    return true;
                case "MarksmanScope":
                    material = GetOrCreateMaterial("MarksmanScopeMat", new Color(0.2f, 0.35f, 0.45f, 1f));
                    return true;
                case "EmpBody":
                    material = GetOrCreateMaterial("EmpBodyMat", new Color(0.14f, 0.16f, 0.18f, 1f));
                    return true;
                case "EmpBarrel":
                    material = GetOrCreateMaterial("EmpBarrelMat", new Color(0.2f, 0.22f, 0.26f, 1f));
                    return true;
                case "EmpCore":
                    material = GetOrCreateMaterial("EmpCoreMat", new Color(0.2f, 0.9f, 0.9f, 1f));
                    return true;
                case "Grenade":
                    material = GetOrCreateMaterial("GrenadeMat", new Color(0.18f, 0.35f, 0.2f, 1f));
                    return true;
                case "Handle":
                    material = GetOrCreateMaterial("KnifeHandleMat", new Color(0.1f, 0.1f, 0.12f, 1f));
                    return true;
                case "Blade":
                    material = GetOrCreateMaterial("KnifeBladeMat", new Color(0.7f, 0.72f, 0.75f, 1f));
                    return true;
                case "BandageWrap":
                    material = GetOrCreateMaterial("BandageWrapMat", new Color(0.95f, 0.95f, 0.95f, 1f));
                    return true;
                case "BandageStrip":
                    material = GetOrCreateMaterial("BandageStripMat", new Color(0.85f, 0.1f, 0.1f, 1f));
                    return true;
                case "SmallMedkitBody":
                    material = GetOrCreateMaterial("SmallMedkitBodyMat", new Color(0.2f, 0.55f, 0.3f, 1f));
                    return true;
                case "SmallMedkitCrossA":
                case "SmallMedkitCrossB":
                    material = GetOrCreateMaterial("SmallMedkitCrossMat", new Color(0.95f, 0.95f, 0.95f, 1f));
                    return true;
                case "LargeMedkitBody":
                    material = GetOrCreateMaterial("LargeMedkitBodyMat", new Color(0.9f, 0.9f, 0.9f, 1f));
                    return true;
                case "LargeMedkitCrossA":
                case "LargeMedkitCrossB":
                    material = GetOrCreateMaterial("LargeMedkitCrossMat", new Color(0.85f, 0.1f, 0.1f, 1f));
                    return true;
                case "AdrenalineBody":
                    material = GetOrCreateMaterial("AdrenalineBodyMat", new Color(0.15f, 0.15f, 0.18f, 1f));
                    return true;
                case "AdrenalineCap":
                    material = GetOrCreateMaterial("AdrenalineCapMat", new Color(0.1f, 0.1f, 0.12f, 1f));
                    return true;
                case "AdrenalineFluid":
                    material = GetOrCreateMaterial("AdrenalineFluidMat", new Color(0.95f, 0.55f, 0.1f, 1f));
                    return true;
                case "NanoBody":
                    material = GetOrCreateMaterial("NanoBodyMat", new Color(0.7f, 0.85f, 0.95f, 1f));
                    return true;
                case "NanoTip":
                    material = GetOrCreateMaterial("NanoTipMat", new Color(0.12f, 0.12f, 0.14f, 1f));
                    return true;
                case "NanoCore":
                    material = GetOrCreateMaterial("NanoCoreMat", new Color(0.2f, 0.9f, 1f, 1f));
                    return true;
                case "LightArmorPlate":
                    material = GetOrCreateMaterial("LightArmorPlateMat", new Color(0.35f, 0.55f, 0.7f, 1f));
                    return true;
                case "LightArmorStrap":
                    material = GetOrCreateMaterial("LightArmorStrapMat", new Color(0.15f, 0.18f, 0.22f, 1f));
                    return true;
                case "MediumArmorPlate":
                    material = GetOrCreateMaterial("MediumArmorPlateMat", new Color(0.3f, 0.4f, 0.6f, 1f));
                    return true;
                case "MediumArmorStrap":
                    material = GetOrCreateMaterial("MediumArmorStrapMat", new Color(0.14f, 0.16f, 0.2f, 1f));
                    return true;
                case "HeavyArmorPlate":
                    material = GetOrCreateMaterial("HeavyArmorPlateMat", new Color(0.2f, 0.28f, 0.45f, 1f));
                    return true;
                case "HeavyArmorCore":
                    material = GetOrCreateMaterial("HeavyArmorCoreMat", new Color(0.12f, 0.14f, 0.18f, 1f));
                    return true;
                case "Hand":
                    material = GetOrCreateMaterial("HandMat", new Color(0.23f, 0.19f, 0.16f, 1f));
                    return true;
                default:
                    material = null;
                    return false;
            }
        }

        private static bool FixHandPosition(GameObject root)
        {
            const float epsilon = 0.0001f;
            Vector3 oldPos = new Vector3(-0.03f, -0.1f, 0.12f);
            Vector3 newPos = new Vector3(-0.03f, -0.06f, 0.18f);
            bool changed = false;

            var transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (var transform in transforms)
            {
                if (transform == null || !IsHandName(transform.name))
                {
                    continue;
                }

                if (Approximately(transform.localPosition, oldPos, epsilon))
                {
                    transform.localPosition = newPos;
                    changed = true;
                }
            }

            return changed;
        }

        private static bool FixItemPositions(GameObject root)
        {
            const float epsilon = 0.0001f;
            bool changed = false;

            Vector3 oldGrenadePos = new Vector3(0.02f, -0.05f, 0.18f);
            Vector3 newGrenadePos = new Vector3(0.02f, -0.05f, HandTipZ + GrenadeRadius);

            Vector3 oldBandagePos = new Vector3(0.02f, -0.06f, 0.16f);
            Vector3 newBandagePos = new Vector3(0.02f, -0.06f, HandTipZ + BandageHalfZ);

            Vector3 oldHandlePos = new Vector3(0f, -0.02f, 0.05f);
            Vector3 newHandlePos = new Vector3(0f, -0.02f, HandTipZ + KnifeHandleHalfZ);

            Vector3 oldBladePos = new Vector3(0f, 0.02f, 0.22f);
            Vector3 newBladePos = new Vector3(0f, 0.02f, (HandTipZ + KnifeHandleHalfZ) + KnifeBladeOffsetFromHandle);

            var transforms = root.GetComponentsInChildren<Transform>(true);
            foreach (var transform in transforms)
            {
                if (transform == null)
                {
                    continue;
                }

                string name = transform.name;
                if (string.IsNullOrWhiteSpace(name))
                {
                    continue;
                }

                switch (name.Trim().ToLowerInvariant())
                {
                    case "grenade":
                        if (Approximately(transform.localPosition, oldGrenadePos, epsilon))
                        {
                            transform.localPosition = newGrenadePos;
                            changed = true;
                        }
                        break;
                    case "bandagewrap":
                        if (Approximately(transform.localPosition, oldBandagePos, epsilon))
                        {
                            transform.localPosition = newBandagePos;
                            changed = true;
                        }
                        break;
                    case "handle":
                        if (Approximately(transform.localPosition, oldHandlePos, epsilon))
                        {
                            transform.localPosition = newHandlePos;
                            changed = true;
                        }
                        break;
                    case "blade":
                        if (Approximately(transform.localPosition, oldBladePos, epsilon))
                        {
                            transform.localPosition = newBladePos;
                            changed = true;
                        }
                        break;
                }
            }

            return changed;
        }

        private static bool IsHandName(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            string value = name.Trim().ToLowerInvariant();
            switch (value)
            {
                case "hand":
                case "lefthand":
                case "righthand":
                case "hand_l":
                case "hand_r":
                case "l_hand":
                case "r_hand":
                case "handmesh":
                case "handmesh_l":
                case "handmesh_r":
                    return true;
            }

            if (value.StartsWith("hand_") || value.StartsWith("hand-") || value.StartsWith("hand."))
            {
                return true;
            }

            if (value.EndsWith("_hand") || value.EndsWith("-hand") || value.EndsWith(".hand"))
            {
                return true;
            }

            return false;
        }

        private static bool Approximately(Vector3 a, Vector3 b, float epsilon)
        {
            return Mathf.Abs(a.x - b.x) <= epsilon &&
                Mathf.Abs(a.y - b.y) <= epsilon &&
                Mathf.Abs(a.z - b.z) <= epsilon;
        }

        private static void BuildRifleModel(GameObject root)
        {
            CreatePrimitive(PrimitiveType.Cube, "GunBody", root.transform, Vector3.zero,
                new Vector3(0.2f, 0.12f, 0.45f), Quaternion.identity, "RifleBodyMat", new Color(0.1f, 0.1f, 0.12f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "GunBarrel", root.transform, new Vector3(0f, 0.04f, 0.35f),
                new Vector3(0.08f, 0.08f, 0.35f), Quaternion.identity, "RifleBarrelMat", new Color(0.2f, 0.22f, 0.26f, 1f));
        }

        private static void BuildPistolModel(GameObject root)
        {
            CreatePrimitive(PrimitiveType.Cube, "PistolBody", root.transform, new Vector3(0f, 0f, 0.05f),
                new Vector3(0.16f, 0.1f, 0.28f), Quaternion.identity, "PistolBodyMat", new Color(0.12f, 0.12f, 0.14f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "PistolBarrel", root.transform, new Vector3(0f, 0.04f, 0.22f),
                new Vector3(0.06f, 0.06f, 0.2f), Quaternion.identity, "PistolBarrelMat", new Color(0.22f, 0.24f, 0.28f, 1f));
        }

        private static void BuildSmgModel(GameObject root)
        {
            CreatePrimitive(PrimitiveType.Cube, "SmgBody", root.transform, new Vector3(0f, 0f, 0.02f),
                new Vector3(0.18f, 0.11f, 0.32f), Quaternion.identity, "SmgBodyMat", new Color(0.12f, 0.12f, 0.16f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "SmgBarrel", root.transform, new Vector3(0f, 0.03f, 0.2f),
                new Vector3(0.05f, 0.05f, 0.16f), Quaternion.identity, "SmgBarrelMat", new Color(0.2f, 0.22f, 0.25f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "SmgMag", root.transform, new Vector3(0f, -0.08f, 0.02f),
                new Vector3(0.06f, 0.1f, 0.08f), Quaternion.identity, "SmgMagMat", new Color(0.15f, 0.15f, 0.18f, 1f));
        }

        private static void BuildShotgunModel(GameObject root)
        {
            CreatePrimitive(PrimitiveType.Cube, "ShotgunBody", root.transform, new Vector3(0f, 0f, 0.04f),
                new Vector3(0.22f, 0.12f, 0.42f), Quaternion.identity, "ShotgunBodyMat", new Color(0.16f, 0.14f, 0.12f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "ShotgunBarrel", root.transform, new Vector3(0f, 0.04f, 0.34f),
                new Vector3(0.09f, 0.09f, 0.45f), Quaternion.identity, "ShotgunBarrelMat", new Color(0.2f, 0.22f, 0.26f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "ShotgunPump", root.transform, new Vector3(0f, -0.02f, 0.18f),
                new Vector3(0.12f, 0.08f, 0.12f), Quaternion.identity, "ShotgunPumpMat", new Color(0.25f, 0.2f, 0.16f, 1f));
        }

        private static void BuildMarksmanModel(GameObject root)
        {
            CreatePrimitive(PrimitiveType.Cube, "MarksmanBody", root.transform, new Vector3(0f, 0f, 0.08f),
                new Vector3(0.2f, 0.12f, 0.5f), Quaternion.identity, "MarksmanBodyMat", new Color(0.1f, 0.1f, 0.12f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "MarksmanBarrel", root.transform, new Vector3(0f, 0.04f, 0.48f),
                new Vector3(0.07f, 0.07f, 0.6f), Quaternion.identity, "MarksmanBarrelMat", new Color(0.2f, 0.22f, 0.26f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "MarksmanScope", root.transform, new Vector3(0f, 0.1f, 0.14f),
                new Vector3(0.08f, 0.06f, 0.18f), Quaternion.identity, "MarksmanScopeMat", new Color(0.2f, 0.35f, 0.45f, 1f));
        }

        private static void BuildEmpLauncherModel(GameObject root)
        {
            CreatePrimitive(PrimitiveType.Cube, "EmpBody", root.transform, new Vector3(0f, 0f, 0.04f),
                new Vector3(0.2f, 0.14f, 0.4f), Quaternion.identity, "EmpBodyMat", new Color(0.14f, 0.16f, 0.18f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "EmpBarrel", root.transform, new Vector3(0f, 0.03f, 0.28f),
                new Vector3(0.1f, 0.1f, 0.25f), Quaternion.identity, "EmpBarrelMat", new Color(0.2f, 0.22f, 0.26f, 1f));

            CreatePrimitive(PrimitiveType.Sphere, "EmpCore", root.transform, new Vector3(0f, 0.02f, 0.36f),
                Vector3.one * 0.12f, Quaternion.identity, "EmpCoreMat", new Color(0.2f, 0.9f, 0.9f, 1f));
        }

        private static void BuildGrenadeModel(GameObject root)
        {
            CreatePrimitive(PrimitiveType.Sphere, "Grenade", root.transform, new Vector3(0.02f, -0.05f, HandTipZ + GrenadeRadius),
                Vector3.one * 0.18f, Quaternion.identity, "GrenadeMat", new Color(0.18f, 0.35f, 0.2f, 1f));
        }

        private static void BuildKnifeModel(GameObject root)
        {
            float handleZ = HandTipZ + KnifeHandleHalfZ;
            CreatePrimitive(PrimitiveType.Cube, "Handle", root.transform, new Vector3(0f, -0.02f, handleZ),
                new Vector3(0.05f, 0.05f, 0.18f), Quaternion.Euler(0f, 0f, -10f), "KnifeHandleMat",
                new Color(0.1f, 0.1f, 0.12f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "Blade", root.transform, new Vector3(0f, 0.02f, handleZ + KnifeBladeOffsetFromHandle),
                new Vector3(0.03f, 0.02f, 0.22f), Quaternion.Euler(0f, 0f, -10f), "KnifeBladeMat",
                new Color(0.7f, 0.72f, 0.75f, 1f));
        }

        private static void BuildBandageModel(GameObject root)
        {
            var wrap = CreatePrimitive(PrimitiveType.Cube, "BandageWrap", root.transform, new Vector3(0.02f, -0.06f, HandTipZ + BandageHalfZ),
                new Vector3(0.18f, 0.05f, 0.12f), Quaternion.identity, "BandageWrapMat",
                new Color(0.95f, 0.95f, 0.95f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "BandageStrip", wrap.transform, Vector3.zero,
                new Vector3(0.5f, 1.05f, 0.2f), Quaternion.identity, "BandageStripMat",
                new Color(0.85f, 0.1f, 0.1f, 1f));
        }

        private static void BuildSmallMedkitModel(GameObject root)
        {
            float itemZ = HandTipZ + 0.08f;
            var body = CreatePrimitive(PrimitiveType.Cube, "SmallMedkitBody", root.transform, new Vector3(0.02f, -0.04f, itemZ),
                new Vector3(0.22f, 0.12f, 0.16f), Quaternion.identity, "SmallMedkitBodyMat",
                new Color(0.2f, 0.55f, 0.3f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "SmallMedkitCrossA", body.transform, new Vector3(0f, 0.075f, 0f),
                new Vector3(0.16f, 0.03f, 0.04f), Quaternion.identity, "SmallMedkitCrossMat",
                new Color(0.95f, 0.95f, 0.95f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "SmallMedkitCrossB", body.transform, new Vector3(0f, 0.075f, 0f),
                new Vector3(0.04f, 0.03f, 0.12f), Quaternion.identity, "SmallMedkitCrossMat",
                new Color(0.95f, 0.95f, 0.95f, 1f));
        }

        private static void BuildLargeMedkitModel(GameObject root)
        {
            float itemZ = HandTipZ + 0.09f;
            var body = CreatePrimitive(PrimitiveType.Cube, "LargeMedkitBody", root.transform, new Vector3(0.02f, -0.04f, itemZ),
                new Vector3(0.26f, 0.14f, 0.2f), Quaternion.identity, "LargeMedkitBodyMat",
                new Color(0.9f, 0.9f, 0.9f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "LargeMedkitCrossA", body.transform, new Vector3(0f, 0.085f, 0f),
                new Vector3(0.18f, 0.035f, 0.05f), Quaternion.identity, "LargeMedkitCrossMat",
                new Color(0.85f, 0.1f, 0.1f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "LargeMedkitCrossB", body.transform, new Vector3(0f, 0.085f, 0f),
                new Vector3(0.05f, 0.035f, 0.14f), Quaternion.identity, "LargeMedkitCrossMat",
                new Color(0.85f, 0.1f, 0.1f, 1f));
        }

        private static void BuildAdrenalineModel(GameObject root)
        {
            float itemZ = HandTipZ + 0.06f;
            CreatePrimitive(PrimitiveType.Capsule, "AdrenalineBody", root.transform, new Vector3(0.02f, -0.04f, itemZ),
                new Vector3(0.08f, 0.18f, 0.08f), Quaternion.identity, "AdrenalineBodyMat",
                new Color(0.15f, 0.15f, 0.18f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "AdrenalineCap", root.transform, new Vector3(0.02f, 0.08f, itemZ),
                new Vector3(0.06f, 0.04f, 0.06f), Quaternion.identity, "AdrenalineCapMat",
                new Color(0.1f, 0.1f, 0.12f, 1f));

            CreatePrimitive(PrimitiveType.Cylinder, "AdrenalineFluid", root.transform, new Vector3(0.02f, -0.06f, itemZ),
                new Vector3(0.05f, 0.11f, 0.05f), Quaternion.identity, "AdrenalineFluidMat",
                new Color(0.95f, 0.55f, 0.1f, 1f));
        }

        private static void BuildNanoInjectorModel(GameObject root)
        {
            float itemZ = HandTipZ + 0.06f;
            CreatePrimitive(PrimitiveType.Cylinder, "NanoBody", root.transform, new Vector3(0.02f, -0.04f, itemZ),
                new Vector3(0.09f, 0.16f, 0.09f), Quaternion.identity, "NanoBodyMat",
                new Color(0.7f, 0.85f, 0.95f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "NanoTip", root.transform, new Vector3(0.02f, 0.08f, itemZ),
                new Vector3(0.04f, 0.05f, 0.04f), Quaternion.identity, "NanoTipMat",
                new Color(0.12f, 0.12f, 0.14f, 1f));

            CreatePrimitive(PrimitiveType.Sphere, "NanoCore", root.transform, new Vector3(0.02f, -0.06f, itemZ),
                Vector3.one * 0.08f, Quaternion.identity, "NanoCoreMat",
                new Color(0.2f, 0.9f, 1f, 1f));
        }

        private static void BuildLightArmorModel(GameObject root)
        {
            float itemZ = HandTipZ + 0.08f;
            CreatePrimitive(PrimitiveType.Cube, "LightArmorPlate", root.transform, new Vector3(0.02f, -0.03f, itemZ),
                new Vector3(0.24f, 0.14f, 0.06f), Quaternion.identity, "LightArmorPlateMat",
                new Color(0.35f, 0.55f, 0.7f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "LightArmorStrap", root.transform, new Vector3(0.02f, -0.1f, itemZ - 0.02f),
                new Vector3(0.26f, 0.03f, 0.08f), Quaternion.identity, "LightArmorStrapMat",
                new Color(0.15f, 0.18f, 0.22f, 1f));
        }

        private static void BuildMediumArmorModel(GameObject root)
        {
            float itemZ = HandTipZ + 0.085f;
            CreatePrimitive(PrimitiveType.Cube, "MediumArmorPlate", root.transform, new Vector3(0.02f, -0.03f, itemZ),
                new Vector3(0.26f, 0.16f, 0.08f), Quaternion.identity, "MediumArmorPlateMat",
                new Color(0.3f, 0.4f, 0.6f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "MediumArmorStrap", root.transform, new Vector3(0.02f, -0.11f, itemZ - 0.02f),
                new Vector3(0.28f, 0.035f, 0.1f), Quaternion.identity, "MediumArmorStrapMat",
                new Color(0.14f, 0.16f, 0.2f, 1f));
        }

        private static void BuildHeavyArmorModel(GameObject root)
        {
            float itemZ = HandTipZ + 0.09f;
            CreatePrimitive(PrimitiveType.Cube, "HeavyArmorPlate", root.transform, new Vector3(0.02f, -0.02f, itemZ),
                new Vector3(0.28f, 0.18f, 0.1f), Quaternion.identity, "HeavyArmorPlateMat",
                new Color(0.2f, 0.28f, 0.45f, 1f));

            CreatePrimitive(PrimitiveType.Cube, "HeavyArmorCore", root.transform, new Vector3(0.02f, -0.02f, itemZ + 0.04f),
                new Vector3(0.18f, 0.12f, 0.05f), Quaternion.identity, "HeavyArmorCoreMat",
                new Color(0.12f, 0.14f, 0.18f, 1f));
        }

        private static void BuildHandModel(GameObject root)
        {
            CreatePrimitive(PrimitiveType.Cube, "Hand", root.transform, new Vector3(-0.03f, -0.06f, 0.18f),
                new Vector3(0.11f, 0.08f, 0.12f), Quaternion.identity, "HandMat", new Color(0.23f, 0.19f, 0.16f, 1f));
        }
    }
}
#endif

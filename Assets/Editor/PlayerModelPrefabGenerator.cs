#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TimeShooter
{
    public static class PlayerModelPrefabGenerator
    {
        private const string ResourcesFolder = "Assets/Resources";
        private const string ModelsFolder = "Assets/Resources/Models";
        private const string MaterialsFolder = "Assets/Resources/Models/Materials";
        private const string PrefabName = "PlayerModel";

        [InitializeOnLoadMethod]
        private static void AutoGenerate()
        {
            if (Application.isPlaying)
            {
                return;
            }

            string path = Path.Combine(ModelsFolder, PrefabName + ".prefab").Replace("\\", "/");
            if (File.Exists(path))
            {
                return;
            }

            Generate();
        }

        [MenuItem("Tools/TimeShooter/Generate Player Model Prefab")]
        public static void Generate()
        {
            EnsureFolder(ResourcesFolder);
            EnsureFolder(ModelsFolder);
            EnsureFolder(MaterialsFolder);

            var root = new GameObject(PrefabName);
            BuildPlayerModel(root);
            root.transform.localPosition = Vector3.zero;
            root.transform.localRotation = Quaternion.identity;
            root.transform.localScale = Vector3.one;

            string path = Path.Combine(ModelsFolder, PrefabName + ".prefab").Replace("\\", "/");
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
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

        private static void BuildPlayerModel(GameObject root)
        {
            var torso = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            torso.name = "Torso";
            torso.transform.SetParent(root.transform, false);
            torso.transform.localScale = new Vector3(0.5f, 0.35f, 0.35f);
            torso.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            Object.DestroyImmediate(torso.GetComponent<Collider>());
            SetMaterialColor(torso, "PlayerTorsoMat", new Color(0.18f, 0.2f, 0.24f, 1f));

            var legs = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            legs.name = "Legs";
            legs.transform.SetParent(root.transform, false);
            legs.transform.localScale = new Vector3(0.45f, 0.5f, 0.45f);
            legs.transform.localPosition = new Vector3(0f, -0.65f, 0f);
            Object.DestroyImmediate(legs.GetComponent<Collider>());
            SetMaterialColor(legs, "PlayerLegsMat", new Color(0.12f, 0.12f, 0.14f, 1f));
        }

        private static void SetMaterialColor(GameObject target, string materialName, Color color)
        {
            var renderer = target.GetComponent<Renderer>();
            if (renderer == null)
            {
                return;
            }

            renderer.sharedMaterial = GetOrCreateMaterial(materialName, color);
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
    }
}
#endif

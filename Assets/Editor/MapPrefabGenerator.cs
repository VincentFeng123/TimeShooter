#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace TimeShooter
{
    public static class MapPrefabGenerator
    {
        private const string ResourcesFolder = "Assets/Resources";
        private const string MapsFolder = "Assets/Resources/Maps";
        private const string MapPrefabName = "DefaultMap";
        private static readonly Vector3 DefaultRoomSize = new Vector3(24f, 6f, 24f);

        [InitializeOnLoadMethod]
        private static void AutoGenerateOnLoad()
        {
            if (Application.isPlaying)
            {
                return;
            }

            if (File.Exists(Path.Combine(MapsFolder, MapPrefabName + ".prefab")))
            {
                return;
            }

            Generate();
        }

        [MenuItem("Tools/TimeShooter/Generate Map Prefab")]
        public static void Generate()
        {
            EnsureFolder(ResourcesFolder);
            EnsureFolder(MapsFolder);

            string path = Path.Combine(MapsFolder, MapPrefabName + ".prefab").Replace("\\", "/");
            if (File.Exists(path))
            {
                Debug.Log("Map prefab already exists at " + path);
                return;
            }

            var root = new GameObject(MapPrefabName);
            BuildRoom(root.transform, DefaultRoomSize);
            BuildExitZone(root.transform, DefaultRoomSize);
            BuildPlayerSpawn(root.transform, DefaultRoomSize);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Map prefab generated at " + path);
        }

        private static void BuildRoom(Transform parent, Vector3 size)
        {
            var floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "Floor";
            floor.transform.SetParent(parent, false);
            floor.transform.localScale = new Vector3(size.x, 0.2f, size.z);
            floor.transform.localPosition = Vector3.zero;

            CreateWall(parent, new Vector3(0f, size.y * 0.5f, size.z * 0.5f), new Vector3(size.x, size.y, 0.3f));
            CreateWall(parent, new Vector3(0f, size.y * 0.5f, -size.z * 0.5f), new Vector3(size.x, size.y, 0.3f));
            CreateWall(parent, new Vector3(size.x * 0.5f, size.y * 0.5f, 0f), new Vector3(0.3f, size.y, size.z));
            CreateWall(parent, new Vector3(-size.x * 0.5f, size.y * 0.5f, 0f), new Vector3(0.3f, size.y, size.z));
        }

        private static void CreateWall(Transform parent, Vector3 position, Vector3 scale)
        {
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Wall";
            wall.transform.SetParent(parent, false);
            wall.transform.localScale = scale;
            wall.transform.localPosition = position;
        }

        private static void BuildExitZone(Transform parent, Vector3 size)
        {
            var exitZone = new GameObject("ExitZone");
            exitZone.transform.SetParent(parent, false);
            exitZone.transform.localPosition = new Vector3(size.x * 0.4f, 1f, 0f);
            var exitCollider = exitZone.AddComponent<BoxCollider>();
            exitCollider.isTrigger = true;
            exitCollider.size = new Vector3(2f, 2f, 2f);
            exitZone.AddComponent<ExitZone>();
        }

        private static void BuildPlayerSpawn(Transform parent, Vector3 size)
        {
            var spawn = new GameObject("PlayerSpawn");
            spawn.transform.SetParent(parent, false);
            spawn.transform.localPosition = new Vector3(-size.x * 0.4f, 1f, 0f);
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

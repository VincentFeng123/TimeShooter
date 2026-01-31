using UnityEngine;
using UnityEditor;

namespace TimeShooter
{
    public class HUD3DPrefabGenerator : EditorWindow
    {
        [MenuItem("Tools/Time Shooter/Generate 3D HUD Prefab")]
        public static void GeneratePrefab()
        {
            // Create root
            var root = new GameObject("HUD3D");

            // Create left panel pivot (empty for rotation)
            var leftPivot = new GameObject("LeftPanelPivot");
            leftPivot.transform.SetParent(root.transform, false);
            leftPivot.transform.localPosition = new Vector3(-0.35f, -0.15f, 0.6f);
            leftPivot.transform.localRotation = Quaternion.Euler(0f, -20f, 5f);

            // Create left panel quad
            var leftPanel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            leftPanel.name = "LeftPanel";
            Object.DestroyImmediate(leftPanel.GetComponent<Collider>());
            leftPanel.transform.SetParent(leftPivot.transform, false);
            leftPanel.transform.localPosition = Vector3.zero;
            leftPanel.transform.localScale = new Vector3(0.4f, 0.25f, 1f);
            var leftRenderer = leftPanel.GetComponent<MeshRenderer>();
            leftRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            leftRenderer.receiveShadows = false;

            // Create right panel pivot
            var rightPivot = new GameObject("RightPanelPivot");
            rightPivot.transform.SetParent(root.transform, false);
            rightPivot.transform.localPosition = new Vector3(0.35f, -0.15f, 0.6f);
            rightPivot.transform.localRotation = Quaternion.Euler(0f, 20f, -5f);

            // Create right panel quad
            var rightPanel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            rightPanel.name = "RightPanel";
            Object.DestroyImmediate(rightPanel.GetComponent<Collider>());
            rightPanel.transform.SetParent(rightPivot.transform, false);
            rightPanel.transform.localPosition = Vector3.zero;
            rightPanel.transform.localScale = new Vector3(0.35f, 0.2f, 1f);
            var rightRenderer = rightPanel.GetComponent<MeshRenderer>();
            rightRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            rightRenderer.receiveShadows = false;

            // Create top panel pivot
            var topPivot = new GameObject("TopPanelPivot");
            topPivot.transform.SetParent(root.transform, false);
            topPivot.transform.localPosition = new Vector3(0f, 0.22f, 0.6f);
            topPivot.transform.localRotation = Quaternion.Euler(10f, 0f, 0f);

            // Create top panel quad
            var topPanel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            topPanel.name = "TopPanel";
            Object.DestroyImmediate(topPanel.GetComponent<Collider>());
            topPanel.transform.SetParent(topPivot.transform, false);
            topPanel.transform.localPosition = Vector3.zero;
            topPanel.transform.localScale = new Vector3(0.5f, 0.1f, 1f);
            var topRenderer = topPanel.GetComponent<MeshRenderer>();
            topRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            topRenderer.receiveShadows = false;

            // Save as prefab
            string path = "Assets/Prefabs/HUD3D.prefab";

            // Ensure directory exists
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets", "Prefabs");
            }

            // Save prefab
            PrefabUtility.SaveAsPrefabAsset(root, path);

            // Select it in project
            Selection.activeObject = AssetDatabase.LoadAssetAtPath<GameObject>(path);

            // Destroy the scene instance
            Object.DestroyImmediate(root);

            Debug.Log("3D HUD Prefab created at: " + path);
            EditorUtility.DisplayDialog("Success", "3D HUD Prefab created!\n\nLocation: " + path + "\n\nDrag it into your scene and parent to CameraPivot.\nRotate the Pivot objects freely.", "OK");
        }
    }
}

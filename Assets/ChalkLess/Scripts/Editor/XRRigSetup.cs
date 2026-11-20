using System.Linq;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ChalkLess.EditorTools
{
    /// <summary>
    /// Imports the XR Interaction Toolkit "Starter Assets" sample (if needed) and drops its
    /// XR Origin (XR Rig) prefab into the open scene, giving the headset ray/poke interactors
    /// for the world-space workspace panels.
    /// </summary>
    public static class XRRigSetup
    {
        private const string PackageName = "com.unity.xr.interaction.toolkit";
        private const string SampleName = "Starter Assets";
        private const string PrefabName = "XR Origin (XR Rig)";

        [MenuItem("ChalkLess/Add XR Rig To Scene")]
        public static void AddRig()
        {
            if (Object.FindAnyObjectByType<XROrigin>() != null)
            {
                EditorUtility.DisplayDialog("ChalkLess", "The scene already has an XR Origin.", "OK");
                return;
            }

            var prefab = FindPrefab();
            if (prefab == null)
            {
                var sample = Sample.FindByPackage(PackageName, null).FirstOrDefault(candidate => candidate.displayName == SampleName);
                if (string.IsNullOrEmpty(sample.displayName))
                {
                    EditorUtility.DisplayDialog("ChalkLess", $"Could not find the {SampleName} sample in {PackageName}.", "OK");
                    return;
                }
                if (!sample.isImported) sample.Import(Sample.ImportOptions.HideImportWindow);
                AssetDatabase.Refresh();
                prefab = FindPrefab();
            }
            if (prefab == null)
            {
                EditorUtility.DisplayDialog("ChalkLess",
                    $"{SampleName} was imported, but no '{PrefabName}' prefab was found. Run this menu again after the import finishes.", "OK");
                return;
            }

            var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            rig.transform.SetPositionAndRotation(new Vector3(0, 0, -0.6f), Quaternion.identity);
            Undo.RegisterCreatedObjectUndo(rig, "Add XR Rig");

            // The rig camera becomes MainCamera; the existing desktop camera keeps working in Play mode
            // without a headset because ChalkLessWorkspace switches between them.
            var desktop = GameObject.Find("Workspace Camera");
            if (desktop != null && desktop.CompareTag("MainCamera"))
            {
                Undo.RecordObject(desktop, "Untag desktop camera");
                desktop.tag = "Untagged";
            }

            EditorSceneManager.MarkSceneDirty(rig.scene);
            Selection.activeGameObject = rig;
            Debug.Log("ChalkLess: added XR Origin. Move it so you stand at the near edge of the worktable, then save the scene.", rig);
        }

        private static GameObject FindPrefab() => AssetDatabase.FindAssets(PrefabName + " t:Prefab", new[] { "Assets/Samples" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => System.IO.Path.GetFileNameWithoutExtension(path) == PrefabName)
            .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
            .FirstOrDefault();
    }
}

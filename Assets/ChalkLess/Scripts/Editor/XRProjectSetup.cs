using System.Linq;
using UnityEditor;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

namespace ChalkLess.EditorTools
{
    /// <summary>
    /// Configures XR Plug-in Management + OpenXR for Quest 3:
    ///  - Windows (Standalone): Play mode over Quest Link / Air Link.
    ///  - Android: on-device Quest builds.
    /// Safe to run repeatedly.
    /// </summary>
    public static class XRProjectSetup
    {
        private const string OpenXRLoader = "UnityEngine.XR.OpenXR.OpenXRLoader";
        private const string SettingsAssetPath = "Assets/XR/XRGeneralSettingsPerBuildTarget.asset";

        // Matched by class name so this compiles regardless of which feature namespaces move between versions.
        private static readonly string[] SharedFeatures =
        {
            "OculusTouchControllerProfile",
            "MetaQuestTouchPlusControllerProfile",
            "HandInteractionProfile",
            "HandTracking",
        };
        private static readonly string[] AndroidOnlyFeatures = { "MetaQuestFeature", "ARSessionFeature", "ARCameraFeature" };

        [MenuItem("ChalkLess/Configure XR For Quest (Link + Android)")]
        public static void ConfigureMenu() => Configure(true);

        public static void Configure(bool showDialog)
        {
            var perTarget = GetOrCreatePerTargetSettings();
            var report = new System.Text.StringBuilder();
            foreach (var group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                if (!perTarget.HasSettingsForBuildTarget(group)) perTarget.CreateDefaultSettingsForBuildTarget(group);
                if (!perTarget.HasManagerSettingsForBuildTarget(group)) perTarget.CreateDefaultManagerSettingsForBuildTarget(group);
                var general = perTarget.SettingsForBuildTarget(group);
                general.InitManagerOnStart = true;
                EditorUtility.SetDirty(general);
                bool assigned = XRPackageMetadataStore.AssignLoader(general.AssignedSettings, OpenXRLoader, group);
                report.AppendLine($"{group}: OpenXR loader {(assigned || IsAssigned(general) ? "on" : "FAILED")}");

                var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(group);
                if (openXR == null)
                {
                    report.AppendLine($"  {group}: OpenXR settings not found yet - run this menu again.");
                    continue;
                }
                var wanted = group == BuildTargetGroup.Android ? SharedFeatures.Concat(AndroidOnlyFeatures) : SharedFeatures;
                foreach (string name in wanted)
                {
                    var feature = openXR.GetFeatures().FirstOrDefault(candidate => candidate.GetType().Name == name);
                    if (feature == null)
                    {
                        report.AppendLine($"  {name}: not available");
                        continue;
                    }
                    feature.enabled = true;
                    EditorUtility.SetDirty(feature);
                    report.AppendLine($"  {name}: on");
                }
                EditorUtility.SetDirty(openXR);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("ChalkLess XR setup\n" + report);
            if (showDialog) EditorUtility.DisplayDialog("ChalkLess XR setup", report +
                "\nCheck Project Settings > XR Plug-in Management > Project Validation for any remaining fixes.", "OK");
        }

        private static bool IsAssigned(XRGeneralSettings general) =>
            general.AssignedSettings != null && general.AssignedSettings.activeLoaders.Any(loader => loader != null && loader.GetType().FullName == OpenXRLoader);

        private static XRGeneralSettingsPerBuildTarget GetOrCreatePerTargetSettings()
        {
            if (EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey, out XRGeneralSettingsPerBuildTarget existing) && existing != null)
                return existing;
            var created = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(SettingsAssetPath);
            if (created == null)
            {
                created = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(created, SettingsAssetPath);
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, created, true);
            return created;
        }
    }
}

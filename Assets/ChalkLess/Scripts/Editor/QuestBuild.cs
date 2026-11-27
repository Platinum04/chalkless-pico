using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.OpenXR;

namespace ChalkLess.EditorTools
{
    /// <summary>
    /// One-click Quest 3 setup and APK build. Applies Meta's recommended Android settings (IL2CPP, ARM64, Vulkan,
    /// linear colour, ASTC, single-pass instanced OpenXR, mobile URP tuned for the headset) and builds to Builds/.
    /// Safe to run repeatedly; every change is listed in the Console.
    /// </summary>
    public static class QuestBuild
    {
        public const string ApplicationId = "com.chalkless.app";
        private const string BuildFolder = "Builds";
        private const string SimulationLoader = "UnityEngine.XR.Simulation.SimulationLoader";

        [MenuItem("ChalkLess/Quest Build 1 - Configure Project For Quest 3", priority = -100)]
        public static void ConfigureMenu()
        {
            var report = Configure();
            EditorUtility.DisplayDialog("ChalkLess Quest setup", report +
                "\nIf Unity is still switching to Android, wait for it to finish, then run this again.", "OK");
        }

        [MenuItem("ChalkLess/Quest Build 2 - Build APK", priority = -99)]
        public static void BuildApkMenu() => Build(false);

        [MenuItem("ChalkLess/Quest Build 3 - Build And Run On Headset", priority = -98)]
        public static void BuildAndRunMenu() => Build(true);

        public static string Configure()
        {
            var report = new StringBuilder();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                report.AppendLine("Switching the active platform to Android (this re-imports assets).");
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            }
            var android = NamedBuildTarget.Android;

            // Identity
            PlayerSettings.companyName = "ChalkLess";
            PlayerSettings.productName = "ChalkLess";
            string id = PlayerSettings.GetApplicationIdentifier(android);
            if (string.IsNullOrEmpty(id) || id.StartsWith("com.Unity") || id.StartsWith("com.DefaultCompany"))
                PlayerSettings.SetApplicationIdentifier(android, ApplicationId);
            report.AppendLine($"Package: {PlayerSettings.GetApplicationIdentifier(android)}  v{PlayerSettings.bundleVersion} ({PlayerSettings.Android.bundleVersionCode})");

            // Runtime: 64-bit IL2CPP only (required by the Meta Horizon Store).
            PlayerSettings.SetScriptingBackend(android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.SetManagedStrippingLevel(android, ManagedStrippingLevel.Minimal);
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34; // installed with Unity; 32 triggers a slow SDK download
            PlayerSettings.Android.preferredInstallLocation = AndroidPreferredInstallLocation.Auto;
            PlayerSettings.Android.forceInternetPermission = false;
            PlayerSettings.Android.optimizedFramePacing = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            report.AppendLine("Runtime: IL2CPP, ARM64, API 32 min/target, minimal stripping");

            // Rendering: Vulkan + linear + ASTC, multithreaded.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetMobileMTRendering(android, true);
            PlayerSettings.gpuSkinning = true;
            EditorUserBuildSettings.androidBuildSubtarget = MobileTextureSubtarget.ASTC;
            report.AppendLine("Graphics: Vulkan, linear colour, ASTC, multithreaded rendering");

            ConfigureUrp(report);
            ConfigureXR(report);

            AssetDatabase.SaveAssets();
            Debug.Log("ChalkLess Quest setup\n" + report);
            return report.ToString();
        }

        // Mobile URP asset (used by Android): no HDR, 4x MSAA, native resolution so panel text stays sharp.
        private static void ConfigureUrp(StringBuilder report)
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (asset == null)
            {
                report.AppendLine("URP: Mobile_RPAsset not found - skipped");
                return;
            }
            asset.supportsHDR = false;
            asset.msaaSampleCount = 4;
            asset.renderScale = 1f;
            asset.supportsCameraDepthTexture = false;
            asset.supportsCameraOpaqueTexture = false;
            EditorUtility.SetDirty(asset);
            report.AppendLine("URP (Mobile): HDR off, MSAA 4x, render scale 1.0, depth/opaque textures off");
        }

        private static void ConfigureXR(StringBuilder report)
        {
            XRProjectSetup.Configure(false);
            if (EditorBuildSettings.TryGetConfigObject(UnityEngine.XR.Management.XRGeneralSettings.k_SettingsKey,
                    out XRGeneralSettingsPerBuildTarget perTarget) && perTarget != null)
            {
                var general = perTarget.SettingsForBuildTarget(BuildTargetGroup.Android);
                if (general != null && general.AssignedSettings != null &&
                    general.AssignedSettings.activeLoaders.Any(loader => loader != null && loader.GetType().FullName == SimulationLoader))
                {
                    XRPackageMetadataStore.RemoveLoader(general.AssignedSettings, SimulationLoader, BuildTargetGroup.Android);
                    report.AppendLine("XR: removed the editor-only XR Simulation loader from Android");
                }
            }
            var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            if (openXR != null)
            {
                openXR.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
                EditorUtility.SetDirty(openXR);
                report.AppendLine("XR: OpenXR on Android, Meta Quest + hand tracking features, single-pass instanced");
            }
            else report.AppendLine("XR: OpenXR Android settings not ready yet - run Configure again after the platform switch");
        }

        private static void Build(bool run)
        {
            Configure();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                EditorUtility.DisplayDialog("ChalkLess Quest build",
                    "Unity is switching to Android. Wait for it to finish, then choose Build again.", "OK");
                return;
            }
            var scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
            {
                EditorUtility.DisplayDialog("ChalkLess Quest build", "No scenes are enabled in Build Profiles.", "OK");
                return;
            }
            PlayerSettings.Android.bundleVersionCode++;
            Directory.CreateDirectory(BuildFolder);
            string path = Path.Combine(BuildFolder, $"ChalkLess-{PlayerSettings.bundleVersion}-{PlayerSettings.Android.bundleVersionCode}.apk");
            EditorUserBuildSettings.buildAppBundle = false;
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = path,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = run ? BuildOptions.AutoRunPlayer : BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            var summary = report.summary;
            if (summary.result == BuildResult.Succeeded)
            {
                string message = $"Built {path} ({summary.totalSize / (1024f * 1024f):0.0} MB) in {summary.totalTime:mm\\:ss}.";
                Debug.Log(message);
                if (!run) EditorUtility.RevealInFinder(path);
                EditorUtility.DisplayDialog("ChalkLess Quest build", message + (run ? "\nInstalled and launched on the headset." : ""), "OK");
            }
            else
            {
                PlayerSettings.Android.bundleVersionCode--;
                EditorUtility.DisplayDialog("ChalkLess Quest build",
                    $"Build {summary.result} with {summary.totalErrors} error(s). See the Console for details.", "OK");
            }
        }
    }
}

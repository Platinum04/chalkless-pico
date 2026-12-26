using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ChalkLess.Tests
{
    /// <summary>
    /// Moves the locked pattern in the real scene and checks that the guide warns, stops at the same step, and only
    /// carries on once the pattern is back or the tailor has re-aligned.
    /// </summary>
    public class DriftWarningSceneTests
    {
        private const string Scene = "Assets/ChalkLess/Scenes/ChalkLess.unity";
        private static readonly string[] Keys = { "ChalkLess.Guide.v1", "ChalkLess.FabricWidthCm", "ChalkLess.FabricLengthCm" };

        // The scene component lives in Assembly-CSharp, which a test asmdef cannot reference.
        private static readonly Type Workspace = Type.GetType("ChalkLess.ChalkLessWorkspace, Assembly-CSharp", true);
        private static readonly Type Watch = Type.GetType("ChalkLess.FabricDriftWatch, Assembly-CSharp", true);
        private Component workspace;
        private T Read<T>(string property) => (T)Workspace.GetProperty(property).GetValue(workspace);
        private object Call(string method, params object[] args) =>
            Workspace.InvokeMember(method, BindingFlags.Public | BindingFlags.Instance | BindingFlags.InvokeMethod,
                null, workspace, args);

        [UnityTest]
        public IEnumerator MovedPatternStopsTheGuideUntilReAligned()
        {
            bool hadSave = PlayerPrefs.HasKey(Keys[0]);
            string save = PlayerPrefs.GetString(Keys[0]);
            bool hadWidth = PlayerPrefs.HasKey(Keys[1]), hadLength = PlayerPrefs.HasKey(Keys[2]);
            float width = PlayerPrefs.GetFloat(Keys[1]), length = PlayerPrefs.GetFloat(Keys[2]);
            try
            {
                PlayerPrefs.DeleteKey(Keys[0]);
                PlayerPrefs.SetFloat(Keys[1], 150);
                PlayerPrefs.SetFloat(Keys[2], 90);
                yield return SceneManager.LoadSceneAsync(Scene);
                yield return null;
                workspace = (Component)UnityEngine.Object.FindAnyObjectByType(Workspace);

                Call("OpenCalibration");
                yield return null;
                var table = GameObject.Find("10 cm test square").transform.parent.parent;
                AlignAndLock(table);
                Assert.That(Read<bool>("DriftWarning"), Is.False);
                Assert.That(Read<string>("AlignmentNotice"), Does.Contain("pattern steady"));

                int buba = Enumerable.Range(0, Read<int>("GarmentCount")).Single(i => (string)Call("GarmentLabel", i) == "Buba");
                Call("ChooseGarment", buba);
                Assert.That(Call("PreviewPattern"), Is.True);
                Workspace.GetProperty("FitReviewed").SetValue(workspace, true);
                Call("StartGuide");
                for (int i = 0; i < 2; i++)
                {
                    yield return null;
                    Call("NextGuideStep");
                }
                yield return null;
                Assert.That(Read<string>("GuideStepName"), Is.EqualTo("Neckline"));
                var cut = table.Find("Pattern Guides").GetChild(2).GetComponentsInChildren<LineRenderer>()
                    .First(line => line.name == "Cut");
                var lit = cut.startColor;

                table.position += Vector3.right * 0.004f;
                yield return new WaitForSecondsRealtime(0.8f);
                Assert.That(Read<bool>("DriftWarning"), Is.False, "4 mm is inside the 5 mm limit");

                table.position += Vector3.right * 0.004f;
                yield return new WaitForSecondsRealtime(0.8f);
                Assert.That(Read<bool>("DriftWarning"), Is.True);
                Assert.That(Read<string>("AlignmentNotice"), Does.StartWith("Pattern moved 8 mm"));
                Assert.That(Read<string>("GuideLegend"), Does.StartWith("Stop"));
                Assert.That(cut.startColor, Is.Not.EqualTo(lit), "the cut line dims while the guide is stopped");
                Call("NextGuideStep");
                yield return null;
                Assert.That(Read<string>("GuideStepName"), Is.EqualTo("Neckline"), "Next waits for a re-align");

                Call("OpenCalibration");
                yield return null;
                AlignAndLock(table);
                yield return null;
                yield return null;
                Assert.That(Read<bool>("DriftWarning"), Is.False);
                Assert.That(Read<string>("GuideStepName"), Is.EqualTo("Neckline"), "back at the same step");
                Assert.That(cut.startColor, Is.EqualTo(lit));
                Call("NextGuideStep");
                Assert.That(Read<string>("GuideStepName"), Is.Not.EqualTo("Neckline"));

                // A change of height counts too, and it clears by itself if the pattern comes back.
                table.position += Vector3.up * 0.01f;
                yield return new WaitForSecondsRealtime(0.8f);
                Assert.That(Read<bool>("DriftWarning"), Is.True);
                table.position -= Vector3.up * 0.01f;
                yield return null;
                yield return null;
                Assert.That(Read<bool>("DriftWarning"), Is.False);
            }
            finally
            {
                if (hadSave) PlayerPrefs.SetString(Keys[0], save); else PlayerPrefs.DeleteKey(Keys[0]);
                if (hadWidth) PlayerPrefs.SetFloat(Keys[1], width); else PlayerPrefs.DeleteKey(Keys[1]);
                if (hadLength) PlayerPrefs.SetFloat(Keys[2], length); else PlayerPrefs.DeleteKey(Keys[2]);
                PlayerPrefs.Save();
            }
        }

        // A bump on the controller stick, or A for Next, must not carry the pattern off the fabric.
        [UnityTest]
        public IEnumerator ControllerCannotTurnMoveOrLiftTheRig()
        {
            yield return SceneManager.LoadSceneAsync(Scene);
            yield return null;
            // The rig is parked on desktop, so look for it among the inactive objects too.
            var rig = UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                .Single(item => item.name == "XR Origin (XR Rig)").gameObject;
            var movers = rig.GetComponentsInChildren<Behaviour>(true).Where(item => item.GetType().Name
                is "DynamicMoveProvider" or "ContinuousTurnProvider" or "SnapTurnProvider" or "JumpProvider").ToArray();
            Assert.That(movers.Select(item => item.GetType().Name), Is.EquivalentTo(
                new[] { "DynamicMoveProvider", "ContinuousTurnProvider", "SnapTurnProvider", "JumpProvider" }));

            Workspace.GetMethod("StopControllerMovement").Invoke(null, new object[] { rig });
            Assert.That(movers.Where(item => item.enabled), Is.Empty);
        }

        // With a headset room but no head tracking there is nothing to compare against, so it must never read as steady.
        [Test]
        public void NoHeadTrackingIsUnverified()
        {
            var fabric = new GameObject("fabric").transform;
            var room = new GameObject("room").transform;
            var watch = (IDisposable)Activator.CreateInstance(Watch, fabric, room);
            try
            {
                Watch.GetMethod("Begin").Invoke(watch, null);
                Assert.That(Watch.GetProperty("Status").GetValue(watch).ToString(), Is.EqualTo("Unverified"));
                room.position += Vector3.right * 0.02f;
                Watch.GetMethod("Tick").Invoke(watch, new object[] { 1d });
                Assert.That((double)Watch.GetProperty("MovedMm").GetValue(watch), Is.EqualTo(20).Within(0.01),
                    "movement is measured against the room, not the scene");
            }
            finally
            {
                watch.Dispose();
                UnityEngine.Object.Destroy(fabric.gameObject);
                UnityEngine.Object.Destroy(room.gameObject);
            }
        }

        private void AlignAndLock(Transform table)
        {
            var fabric = table.Find("Fabric");
            var left = fabric.TransformPoint(new Vector3(-0.5f, 0.5f, -0.5f));
            var right = fabric.TransformPoint(new Vector3(0.5f, 0.5f, -0.5f));
            Call("BeginCornerPick");
            Call("MarkFabricCorner", left);
            Call("MarkFabricCorner", right);
            Call("VerifyAlignmentSquare");
            Call("FinishCalibration", true);
        }
    }
}

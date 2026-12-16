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
    public class BubaSessionTests
    {
        private const string Scene = "Assets/ChalkLess/Scenes/ChalkLess.unity";
        private const string Save = "ChalkLess.Guide.v1";
        private const string Width = "ChalkLess.FabricWidthCm";
        private const string Length = "ChalkLess.FabricLengthCm";

        // The scene component lives in Assembly-CSharp, which a test asmdef cannot reference.
        private static readonly Type Workspace = Type.GetType("ChalkLess.ChalkLessWorkspace, Assembly-CSharp", true);
        private Component workspace;
        private T Read<T>(string property) => (T)Workspace.GetProperty(property).GetValue(workspace);
        private object Call(string method, params object[] args) =>
            Workspace.InvokeMember(method, BindingFlags.Public | BindingFlags.Instance | BindingFlags.InvokeMethod,
                null, workspace, args);

        private IEnumerator OpenScene()
        {
            yield return SceneManager.LoadSceneAsync(Scene);
            yield return null;
            workspace = (Component)UnityEngine.Object.FindAnyObjectByType(Workspace);
            Assert.That(workspace, Is.Not.Null);
        }

        private void ConfirmCalibrationIfRequested()
        {
            if (Read<object>("Stage").ToString() != "Calibration") return;
            var fabric = GameObject.Find("10 cm test square").transform.parent.parent.Find("Fabric");
            Call("BeginCornerPick");
            Call("MarkFabricCorner", fabric.TransformPoint(new Vector3(-0.5f, 0.5f, -0.5f)));
            Call("MarkFabricCorner", fabric.TransformPoint(new Vector3(0.5f, 0.5f, -0.5f)));
            Call("VerifyAlignmentSquare");
            Call("FinishCalibration", true);
        }

        // Panel buttons (and arrows/Enter) mark corners with the cursor alone, so no keyboard or controller
        // button is needed. The width check and the square check still guard the lock.
        [UnityTest]
        public IEnumerator CornersCanBeMarkedWithTheCursorAlone()
        {
            bool hadSave = PlayerPrefs.HasKey(Save);
            string originalSave = PlayerPrefs.GetString(Save);
            try
            {
                PlayerPrefs.DeleteKey(Save);
                yield return OpenScene();
                Call("OpenCalibration");
                yield return null;
                Call("BeginCornerPick");
                Call("MarkCursorCorner");
                Assert.That(Read<bool>("PickingCorners"), Is.True);
                Call("MoveCornerCursor", 10d, 0d);
                Call("MarkCursorCorner");
                Assert.That(Read<bool>("PickingCorners"), Is.True, "a near-right 10 mm off must be rejected");
                Assert.That(Read<string>("CornerHint"), Does.StartWith("Measured"));
                Assert.That(Read<bool>("CanLockAlignment"), Is.False);
                Call("MoveCornerCursor", -10d, 0d);
                Call("MarkCursorCorner");
                Assert.That(Read<bool>("PickingCorners"), Is.False);
                Assert.That(Read<bool>("CanCheckSquare"), Is.True);
                Assert.That(Read<bool>("CanLockAlignment"), Is.False, "Lock waits for the square check");
                Call("VerifyAlignmentSquare");
                Call("FinishCalibration", true);
                Assert.That(Read<object>("Stage").ToString(), Is.Not.EqualTo("Calibration"));
            }
            finally
            {
                if (hadSave) PlayerPrefs.SetString(Save, originalSave); else PlayerPrefs.DeleteKey(Save);
                PlayerPrefs.Save();
            }
        }

        // A saved fabric too small for the Agbada must not lock the tailor out: the measurements screen offers
        // the size buttons, says when the layout fits, and Preview then opens.
        [UnityTest]
        public IEnumerator TooSmallFabricCanBeResizedBeforePreview()
        {
            bool hadWidth = PlayerPrefs.HasKey(Width), hadLength = PlayerPrefs.HasKey(Length);
            float originalWidth = PlayerPrefs.GetFloat(Width), originalLength = PlayerPrefs.GetFloat(Length);
            try
            {
                PlayerPrefs.SetFloat(Width, 140);
                PlayerPrefs.SetFloat(Length, 80);
                yield return OpenScene();
                int count = Read<int>("GarmentCount");
                int agbada = Enumerable.Range(0, count).First(i => (string)Call("GarmentLabel", i) == "Agbada");
                Call("ChooseGarment", agbada);
                Assert.That(Read<bool>("FabricTooSmall"), Is.False);
                Assert.That(Call("PreviewPattern"), Is.False);
                Assert.That(Read<bool>("FabricTooSmall"), Is.True);
                Assert.That(Read<string>("MeasurementError"), Does.Contain("exceeds the 140 × 80 cm fabric"));
                Call("AdjustFabric", 5d, 0d);
                Call("AdjustFabric", 0d, 10d);
                Assert.That(Read<string>("FabricLabel"), Is.EqualTo("145 × 90 cm"));
                Assert.That(Read<string>("MeasurementError"), Does.Contain("fits the 145 × 90 cm fabric now"));
                Assert.That(Call("PreviewPattern"), Is.True);
                Assert.That(Read<object>("Stage").ToString(), Is.EqualTo("Review"));
                Assert.That(Read<bool>("FabricTooSmall"), Is.False);
            }
            finally
            {
                if (hadWidth) PlayerPrefs.SetFloat(Width, originalWidth); else PlayerPrefs.DeleteKey(Width);
                if (hadLength) PlayerPrefs.SetFloat(Length, originalLength); else PlayerPrefs.DeleteKey(Length);
                PlayerPrefs.Save();
            }
        }

        [UnityTest]
        public IEnumerator BubaCutResumesWithReviewedLayoutAndMeasurements()
        {
            const string contrastKey = "ChalkLess.FabricContrast";
            bool hadContrast = PlayerPrefs.HasKey(contrastKey);
            int originalContrast = PlayerPrefs.GetInt(contrastKey);
            bool hadSave = PlayerPrefs.HasKey(Save);
            string originalSave = PlayerPrefs.GetString(Save);
            bool hadWidth = PlayerPrefs.HasKey(Width), hadLength = PlayerPrefs.HasKey(Length);
            float originalWidth = PlayerPrefs.GetFloat(Width), originalLength = PlayerPrefs.GetFloat(Length);
            try
            {
                PlayerPrefs.DeleteKey(contrastKey);
                PlayerPrefs.DeleteKey(Save);
                PlayerPrefs.SetFloat(Width, 150);
                PlayerPrefs.SetFloat(Length, 90);
                yield return OpenScene();
                Assert.That(Read<object>("Stage").ToString(), Is.EqualTo("Garments"));
                Call("OpenCalibration");
                yield return null;
                var square = GameObject.Find("10 cm test square").GetComponent<LineRenderer>();
                Assert.That(square.loop, Is.True);
                for (int side = 0; side < 4; side++)
                {
                    Vector3 a = square.transform.TransformPoint(square.GetPosition(side));
                    Vector3 b = square.transform.TransformPoint(square.GetPosition((side + 1) % 4));
                    Assert.That(Vector3.Distance(a, b), Is.EqualTo(0.10f).Within(0.00001f));
                }
                var originalSquare = square.transform.position;
                Call("NudgeAlignment", 1d, 0d, 0d, 0d);
                Assert.That(Vector3.Distance(originalSquare, square.transform.position), Is.EqualTo(0.001f).Within(0.00001f));
                var table = square.transform.parent.parent;
                var fabric = table.Find("Fabric");
                Quaternion initialRotation = table.rotation;
                Vector3 originalScale = fabric.localScale;
                Vector3 left = fabric.TransformPoint(new Vector3(-0.5f, 0.5f, -0.5f)) + Vector3.right * 0.12f;
                Vector3 right = left + Vector3.forward * 1.5f;
                Call("BeginCornerPick");
                Call("MarkFabricCorner", left);
                Call("MarkFabricCorner", left + Vector3.right);
                Assert.That(Read<bool>("PickingCorners"), Is.True);
                Call("FinishCalibration", true);
                Assert.That(Read<object>("Stage").ToString(), Is.EqualTo("Calibration"));
                Call("MarkFabricCorner", right);
                Assert.That(Read<bool>("PickingCorners"), Is.False);
                Assert.That(Vector3.Distance(fabric.TransformPoint(new Vector3(-0.5f, 0.5f, -0.5f)), left), Is.LessThan(0.00001f));
                Assert.That(Vector3.Distance(fabric.TransformPoint(new Vector3(0.5f, 0.5f, -0.5f)), right), Is.LessThan(0.00001f));
                Assert.That(fabric.localScale, Is.EqualTo(originalScale));
                Call("FinishCalibration", false);
                Assert.That(Quaternion.Angle(table.rotation, initialRotation), Is.LessThan(0.001f));
                Assert.That(Vector3.Distance(square.transform.position, originalSquare), Is.LessThan(0.00001f));
                Call("OpenCalibration");
                Call("BeginCornerPick");
                Call("MarkFabricCorner", left);
                Call("MarkFabricCorner", right);
                Call("FinishCalibration", true);
                Assert.That(Read<object>("Stage").ToString(), Is.EqualTo("Calibration"));
                Call("VerifyAlignmentSquare");
                Call("NudgeAlignment", 1d, 0d, 0d, 0d);
                Assert.That(Read<bool>("CanLockAlignment"), Is.False);
                Call("VerifyAlignmentSquare");
                Call("FinishCalibration", true);
                Assert.That(square.gameObject.activeInHierarchy, Is.False);
                Assert.That(Read<string>("AlignmentNotice"), Does.Contain("square checked"),
                    "After Lock the guide says what was checked, not \"unverified\"");
                int buba = Enumerable.Range(0, Read<int>("GarmentCount"))
                    .Single(i => (string)Call("GarmentLabel", i) == "Buba");
                Call("ChooseGarment", buba);
                int chest = Enumerable.Range(0, Read<int>("MeasurementCount"))
                    .Single(i => (string)Call("MeasurementName", i) == "Chest");
                Call("SetMeasurement", chest, "999");
                Assert.That(Call("PreviewPattern"), Is.False);
                Assert.That(Read<int>("InvalidMeasurementIndex"), Is.EqualTo(chest));
                Call("SetMeasurement", chest, "102");
                Assert.That(Call("PreviewPattern"), Is.True);
                yield return null;
                var guide = table.Find("Pattern Guides").GetComponentsInChildren<LineRenderer>()
                    .First(line => line.name == "Cut");
                var pointBefore = guide.GetPosition(0);
                var patterned = guide.startColor;
                Assert.That(Read<string>("FabricContrast"), Is.EqualTo("Patterned"));
                Call("CycleFabricContrast");
                yield return null;
                var light = guide.startColor;
                Assert.That(light, Is.Not.EqualTo(patterned));
                Call("CycleFabricContrast");
                yield return null;
                Assert.That(guide.startColor, Is.Not.EqualTo(light).And.Not.EqualTo(patterned));
                Assert.That(guide.GetPosition(0), Is.EqualTo(pointBefore));
                string initial = Read<string>("LayoutLabel");
                Call("RotateLayout");
                Assert.That(Read<string>("LayoutLabel"), Is.Not.EqualTo(initial));
                Call("MirrorLayout");
                Call("NudgeLayout", 2d, 1d);
                string reviewed = Read<string>("LayoutLabel");
                Assert.That(reviewed, Does.Contain("mirrored").And.Contain("+2 / +1"));
                Workspace.GetProperty("FitReviewed").SetValue(workspace, true);
                Call("StartGuide");
                ConfirmCalibrationIfRequested();
                Assert.That(Read<string>("GuideStepName"), Is.EqualTo("Fold"));
                yield return null;
                Call("NextGuideStep");
                yield return null;
                Call("NextGuideStep");
                Assert.That(Read<string>("GuideStepName"), Is.EqualTo("Neckline"));
                Call("OpenCalibration");
                yield return null;
                Call("NextGuideStep");
                Call("FinishCalibration", false);
                Assert.That(Read<bool>("IsGuideVisible"), Is.False);
                ConfirmCalibrationIfRequested();
                Assert.That(Read<string>("GuideStepName"), Is.EqualTo("Neckline"));
                Call("NudgeLayout", 5d, 0d);
                yield return null;
                Call("PreviousGuideStep");
                Assert.That(Read<string>("GuideStepName"), Is.EqualTo("Measure"));
                yield return null;
                Call("NextGuideStep");
                yield return null;
                yield return OpenScene();
                Assert.That(Read<string>("FabricContrast"), Is.EqualTo("Dark"));
                Assert.That(Read<bool>("HasGuideSave"), Is.True);
                Call("ResumeGuide");
                ConfirmCalibrationIfRequested();
                Assert.That(Read<string>("Garment"), Is.EqualTo("Buba"));
                Assert.That(Call("MeasurementValue", chest), Is.EqualTo("102"));
                Assert.That(Read<string>("GuideStepName"), Is.EqualTo("Neckline"));
                Assert.That(Read<string>("FabricLabel"), Is.EqualTo("150 × 90 cm"));
                for (int i = 0; i < 3; i++)
                {
                    yield return null;
                    Call("PreviousGuideStep");
                }
                Assert.That(Read<string>("LayoutLabel"), Is.EqualTo(reviewed));
            }
            finally
            {
                if (hadContrast) PlayerPrefs.SetInt(contrastKey, originalContrast); else PlayerPrefs.DeleteKey(contrastKey);
                if (hadSave) PlayerPrefs.SetString(Save, originalSave); else PlayerPrefs.DeleteKey(Save);
                if (hadWidth) PlayerPrefs.SetFloat(Width, originalWidth); else PlayerPrefs.DeleteKey(Width);
                if (hadLength) PlayerPrefs.SetFloat(Length, originalLength); else PlayerPrefs.DeleteKey(Length);
                PlayerPrefs.Save();
            }
        }
    }
}

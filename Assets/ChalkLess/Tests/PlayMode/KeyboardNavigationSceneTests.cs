using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ChalkLess.Tests
{
    /// <summary>
    /// Opens the real scene and checks that Tab reaches every visible panel, not only the main one, and that Shift+Tab
    /// walks the same way back.
    /// </summary>
    public class KeyboardNavigationSceneTests
    {
        private const string Scene = "Assets/ChalkLess/Scenes/ChalkLess.unity";
        private const string Save = "ChalkLess.Guide.v1";

        // UnityEngine.UI and Assembly-CSharp cannot be referenced from this test asmdef.
        private static readonly Type Navigation = Type.GetType("ChalkLess.UI.KeyboardNavigation, Assembly-CSharp", true);
        private static readonly Type Workspace = Type.GetType("ChalkLess.ChalkLessWorkspace, Assembly-CSharp", true);
        private static readonly Type Events = Type.GetType("UnityEngine.EventSystems.EventSystem, UnityEngine.UI", true);

        private Component navigation, workspace;

        [UnityTest]
        public IEnumerator TabReachesEveryVisiblePanel()
        {
            // The guide saves itself; put back whatever was saved on this computer.
            bool hadSave = PlayerPrefs.HasKey(Save);
            string originalSave = PlayerPrefs.GetString(Save);
            try
            {
                yield return SceneManager.LoadSceneAsync(Scene);
                yield return Frames();
                navigation = (Component)UnityEngine.Object.FindAnyObjectByType(Navigation);
                workspace = (Component)UnityEngine.Object.FindAnyObjectByType(Workspace);
                CollectionAssert.AreEqual(new[] { "Workspace Setup Panel" }, PanelsVisited(), "garment screen");

                Call("OpenCalibration");
                yield return Frames();
                Call("BeginCornerPick");
                Call("MarkCursorCorner");
                Call("MarkCursorCorner");
                Call("VerifyAlignmentSquare");
                Call("FinishCalibration", true);

                Call("ChooseGarment", 0);
                yield return Frames();
                CollectionAssert.AreEqual(new[] { "Workspace Setup Panel", "Assistant Panel" }, PanelsVisited(), "measurement screen");

                Assert.That(Call("PreviewPattern"), Is.True);
                Workspace.GetProperty("FitReviewed").SetValue(workspace, true);
                Call("StartGuide");
                yield return Frames();
                Assert.That((bool)Workspace.GetProperty("IsGuideVisible").GetValue(workspace), "the guide opened");
                CollectionAssert.AreEqual(new[] { "Cutting Guide Panel", "Assistant Panel" }, PanelsVisited(), "guide");
            }
            finally
            {
                if (hadSave) PlayerPrefs.SetString(Save, originalSave); else PlayerPrefs.DeleteKey(Save);
                PlayerPrefs.Save();
            }
        }

        private object Call(string method, params object[] arguments) =>
            Workspace.GetMethod(method, Array.ConvertAll(arguments, argument => argument.GetType())).Invoke(workspace, arguments);

        /// <summary>Tabs once round every control, checks Shift+Tab reverses it, and returns the panels in order.</summary>
        private List<string> PanelsVisited()
        {
            Select(null);
            var forward = new List<GameObject>();
            for (int press = 0; press < 100; press++)
            {
                Move(false);
                var selected = Selected();
                Assert.That(selected, Is.Not.Null, "Tab focused a control");
                if (forward.Count > 0 && selected == forward[0]) break;
                CollectionAssert.DoesNotContain(forward, selected, "no control is visited twice before the start comes round");
                forward.Add(selected);
            }
            for (int index = forward.Count - 1; index >= 0; index--)
            {
                Move(true);
                Assert.That(Selected(), Is.EqualTo(forward[index]), "Shift+Tab goes back the same way");
            }
            var panels = new List<string>();
            foreach (var control in forward)
            {
                string panel = control.GetComponentInParent<Canvas>().rootCanvas.name;
                if (panels.Count == 0 || panels[panels.Count - 1] != panel) panels.Add(panel);
            }
            return panels;
        }

        private void Move(bool reverse) => Navigation.GetMethod("Move").Invoke(navigation, new object[] { reverse });

        private static object CurrentEvents => Events.GetProperty("current").GetValue(null);

        private static GameObject Selected() => (GameObject)Events.GetProperty("currentSelectedGameObject").GetValue(CurrentEvents);

        private static void Select(GameObject target) =>
            Events.GetMethod("SetSelectedGameObject", new[] { typeof(GameObject) }).Invoke(CurrentEvents, new object[] { target });

        private static IEnumerator Frames()
        {
            for (int frame = 0; frame < 8; frame++) yield return null;
        }
    }
}

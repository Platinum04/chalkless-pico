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
    /// Opens the real scene and checks the keyboard focus ring: it surrounds the selected button on every screen
    /// tried, follows the selection, and goes away once a finger or pointer takes over.
    /// </summary>
    public class FocusRingSceneTests
    {
        private const string Scene = "Assets/ChalkLess/Scenes/ChalkLess.unity";

        // UnityEngine.UI and Assembly-CSharp cannot be referenced from this test asmdef.
        private static readonly Type Ring = Type.GetType("ChalkLess.UI.FocusRing, Assembly-CSharp", true);
        private static readonly Type Button = Type.GetType("UnityEngine.UI.Button, UnityEngine.UI", true);
        private static readonly Type Workspace = Type.GetType("ChalkLess.ChalkLessWorkspace, Assembly-CSharp", true);
        private static readonly PropertyInfo KeyboardActive = Ring.GetProperty("KeyboardActive");

        [TearDown]
        public void ResetFocus() => KeyboardActive.SetValue(null, false);

        [UnityTest]
        public IEnumerator RingFollowsKeyboardFocusAndHidesForPointers()
        {
            yield return SceneManager.LoadSceneAsync(Scene);
            for (int frame = 0; frame < 5; frame++) yield return null;
            yield return CheckScreen("garment screen");
            var workspace = UnityEngine.Object.FindAnyObjectByType(Workspace);
            Workspace.GetMethod("OpenCalibration").Invoke(workspace, null);
            for (int frame = 0; frame < 5; frame++) yield return null;
            yield return CheckScreen("alignment screen");
        }

        private static IEnumerator CheckScreen(string screen)
        {
            var panel = UnityEngine.Object.FindObjectsByType(Ring, FindObjectsInactive.Exclude).Cast<Component>()
                .First(p => Buttons(p).Length > 1);
            foreach (var button in Buttons(panel))
            {
                KeyboardActive.SetValue(null, true);
                Button.GetMethod("Select").Invoke(button, null);
                yield return null;
                yield return null;
                var ring = VisibleRing(panel);
                Assert.That(ring, Is.Not.Null, $"{screen}, {button.name}: a ring is drawn");
                Rect outer = InPanel((RectTransform)ring.transform, panel), inner = InPanel((RectTransform)button.transform, panel);
                Assert.That(outer.xMin < inner.xMin && outer.yMin < inner.yMin && outer.xMax > inner.xMax && outer.yMax > inner.yMax,
                    $"{screen}, {button.name}: ring {outer} surrounds {inner}");
                Assert.That(ring.transform.GetSiblingIndex(), Is.EqualTo(panel.transform.childCount - 1), "drawn on top");
            }
            KeyboardActive.SetValue(null, false);
            yield return null;
            Assert.That(VisibleRing(panel), Is.Null, $"{screen}: no ring after a pinch or click");
        }

        private static Component[] Buttons(Component panel) => panel.GetComponentsInChildren(Button, false)
            .Where(b => (bool)Button.GetMethod("IsInteractable").Invoke(b, null)).ToArray();

        private static Behaviour VisibleRing(Component panel)
        {
            var ring = panel.transform.Find("Focus ring");
            var image = ring != null ? (Behaviour)ring.GetComponent("Image") : null;
            return image != null && image.enabled ? image : null;
        }

        private static Rect InPanel(RectTransform rect, Component panel)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            var min = panel.transform.InverseTransformPoint(corners[0]);
            var max = panel.transform.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }
    }
}

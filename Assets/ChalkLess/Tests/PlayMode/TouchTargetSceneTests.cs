using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ChalkLess.Tests
{
    /// <summary>
    /// Opens the real scene and checks the hit areas the panels end up with: every button's hit area contains what
    /// is drawn, at least one small button grows, and no two hit areas on one panel overlap.
    /// </summary>
    public class TouchTargetSceneTests
    {
        private const string Scene = "Assets/ChalkLess/Scenes/ChalkLess.unity";

        // UnityEngine.UI and Assembly-CSharp cannot be referenced from this test asmdef.
        private static readonly Type Layout = Type.GetType("ChalkLess.UI.TouchTargetLayout, Assembly-CSharp", true);
        private static readonly Type Button = Type.GetType("UnityEngine.UI.Button, UnityEngine.UI", true);

        private static Rect HitRect(Component button, Transform panel, bool padded)
        {
            var graphic = (Component)Button.GetProperty("targetGraphic").GetValue(button);
            var rect = (RectTransform)graphic.transform;
            var padding = padded ? (Vector4)graphic.GetType().GetProperty("raycastPadding").GetValue(graphic) : Vector4.zero;
            var local = rect.rect;
            var min = panel.InverseTransformPoint(rect.TransformPoint(new Vector3(local.xMin + padding.x, local.yMin + padding.y)));
            var max = panel.InverseTransformPoint(rect.TransformPoint(new Vector3(local.xMax - padding.z, local.yMax - padding.w)));
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static readonly Type Workspace = Type.GetType("ChalkLess.ChalkLessWorkspace, Assembly-CSharp", true);

        [UnityTest]
        public IEnumerator PanelHitAreasGrowWithoutOverlapping()
        {
            yield return SceneManager.LoadSceneAsync(Scene);
            for (int frame = 0; frame < 5; frame++) yield return null;
            CheckVisiblePanels("garment screen");
            // The alignment screen has the densest rows: nudge arrows, step sizes, corner and lock buttons.
            var workspace = UnityEngine.Object.FindAnyObjectByType(Workspace);
            Workspace.GetMethod("OpenCalibration").Invoke(workspace, null);
            for (int frame = 0; frame < 5; frame++) yield return null;
            CheckVisiblePanels("alignment screen");
        }

        private static void CheckVisiblePanels(string screen)
        {
            var layouts = UnityEngine.Object.FindObjectsByType(Layout, FindObjectsInactive.Exclude);
            Assert.That(layouts, Is.Not.Empty, "Panels carry a TouchTargetLayout.");
            int checkedButtons = 0, grown = 0;
            foreach (Component layout in layouts)
            {
                var buttons = layout.GetComponentsInChildren(Button, false).ToList();
                var hits = new List<Rect>();
                foreach (var button in buttons)
                {
                    var visible = HitRect(button, layout.transform, false);
                    var hit = HitRect(button, layout.transform, true);
                    Assert.That(hit.xMin <= visible.xMin + 0.01f && hit.yMin <= visible.yMin + 0.01f
                        && hit.xMax >= visible.xMax - 0.01f && hit.yMax >= visible.yMax - 0.01f,
                        $"{screen}, {button.name}: hit {hit} must contain drawn {visible}");
                    if (hit.height > visible.height + 0.5f || hit.width > visible.width + 0.5f) grown++;
                    hits.Add(hit);
                    checkedButtons++;
                }
                for (int a = 0; a < hits.Count; a++)
                for (int b = a + 1; b < hits.Count; b++)
                {
                    var overlap = Rect.MinMaxRect(Mathf.Max(hits[a].xMin, hits[b].xMin), Mathf.Max(hits[a].yMin, hits[b].yMin),
                        Mathf.Min(hits[a].xMax, hits[b].xMax), Mathf.Min(hits[a].yMax, hits[b].yMax));
                    Assert.That(overlap.width <= 0.01f || overlap.height <= 0.01f,
                        $"{screen}: {buttons[a].name} and {buttons[b].name} hit areas overlap by {overlap.width:0.##} x {overlap.height:0.##} mm");
                }
            }
            Assert.That(checkedButtons, Is.GreaterThan(0), screen);
            Assert.That(grown, Is.GreaterThan(0), $"{screen}: at least one small button gains a larger hit area.");
        }
    }
}

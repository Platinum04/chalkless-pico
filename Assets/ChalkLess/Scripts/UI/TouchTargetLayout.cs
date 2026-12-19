using System.Collections.Generic;
using ChalkLess.Core;
using UnityEngine;
using UnityEngine.UI;

namespace ChalkLess.UI
{
    /// <summary>
    /// Keeps every button on a panel easy to hit: whenever the panel's set of buttons changes, each button's
    /// raycast padding is widened toward <see cref="ChalkLessTheme.TouchTarget"/> using <see cref="TouchTargets"/>,
    /// so hit areas grow into free space but never overlap. Only the hit area changes; nothing drawn moves.
    /// </summary>
    public sealed class TouchTargetLayout : MonoBehaviour
    {
        private readonly List<Button> buttons = new List<Button>();
        private readonly List<PanelRect> rects = new List<PanelRect>();
        private readonly Vector3[] corners = new Vector3[4];
        private int signature;

        private void LateUpdate()
        {
            GetComponentsInChildren(false, buttons);
            int next = buttons.Count;
            foreach (var button in buttons) next = next * 31 + button.GetHashCode();
            if (next == signature) return;
            signature = next;
            Apply();
        }

        private void Apply()
        {
            var panel = (RectTransform)transform;
            rects.Clear();
            foreach (var button in buttons)
            {
                var rect = (RectTransform)button.transform;
                rect.GetWorldCorners(corners);
                // Corners: 0 bottom-left, 2 top-right. Panel space has y up; PanelRect has y down.
                var min = panel.InverseTransformPoint(corners[0]);
                var max = panel.InverseTransformPoint(corners[2]);
                rects.Add(new PanelRect(min.x, -max.y, max.x - min.x, max.y - min.y));
            }
            var margins = TouchTargets.Expand(rects, ChalkLessTheme.TouchTarget);
            for (int index = 0; index < buttons.Count; index++)
            {
                if (!(buttons[index].targetGraphic is Graphic graphic)) continue;
                // Raycast padding is in the graphic's own units and shrinks the hit area when positive.
                float scale = Mathf.Max(1e-4f, rects[index].Width > 0
                    ? (float)(rects[index].Width / Mathf.Max(1e-4f, graphic.rectTransform.rect.width)) : 1);
                var margin = margins[index];
                graphic.raycastPadding = -new Vector4((float)margin.Left, (float)margin.Bottom, (float)margin.Right,
                    (float)margin.Top) / scale;
            }
        }
    }
}

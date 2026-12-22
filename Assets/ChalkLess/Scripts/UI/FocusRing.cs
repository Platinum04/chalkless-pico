using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ChalkLess.UI
{
    /// <summary>
    /// Draws one bright ring around the control that has keyboard focus on this panel, so a tailor (or a judge on the
    /// keyboard path) never loses their place. The ring sits just outside the control, on glass, where it reads next
    /// to both the grey and the accent buttons. It hides after a pinch or click: the finger already shows the place.
    /// Text fields always show it, because typing goes there.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the panels have rebuilt and moved focus this frame
    public sealed class FocusRing : MonoBehaviour
    {
        private readonly Vector3[] corners = new Vector3[4];
        private Image ring;

        /// <summary>True from the last Tab press until the next pinch or click on a button.</summary>
        public static bool KeyboardActive { get; set; }

        /// <summary>Whether this control should look focused.</summary>
        public static bool ShowsFor(GameObject control) =>
            EventSystem.current != null && EventSystem.current.currentSelectedGameObject == control &&
            (KeyboardActive || control.TryGetComponent<TMP_InputField>(out _));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetState() => KeyboardActive = false;

        private void LateUpdate()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.tabKey.wasPressedThisFrame) KeyboardActive = true;
            var target = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            bool visible = target != null && target.activeInHierarchy && target.transform.IsChildOf(transform) &&
                ShowsFor(target) && target.TryGetComponent<Selectable>(out var control) && control.IsInteractable();
            if (visible) Place((RectTransform)target.transform);
            else if (ring != null) ring.enabled = false;
        }

        private void Place(RectTransform target)
        {
            var panel = (RectTransform)transform;
            target.GetWorldCorners(corners);
            // Corners: 0 bottom-left, 2 top-right, so the ring follows the control's hover scale too.
            var min = panel.InverseTransformPoint(corners[0]);
            var max = panel.InverseTransformPoint(corners[2]);
            const float outset = ChalkLessTheme.FocusRingGap + ChalkLessTheme.FocusRingWidth;
            float width = max.x - min.x + 2 * outset, height = max.y - min.y + 2 * outset;
            if (ring == null)
            {
                ring = SpatialUI.Box(panel, "Focus ring", 0, 0, width, height, ChalkLessTheme.Focus, 0);
                ring.fillCenter = false;
            }
            float radius = Mathf.Min(SpatialUI.RadiusOf(target) + outset, Mathf.Min(width, height) / 2);
            SpatialUI.ShapeRing(ring, radius, ChalkLessTheme.FocusRingWidth);
            ring.rectTransform.sizeDelta = new Vector2(width, height);
            ring.rectTransform.localPosition = new Vector3((min.x + max.x) / 2, (min.y + max.y) / 2);
            ring.transform.SetAsLastSibling();
            ring.enabled = true;
        }
    }
}

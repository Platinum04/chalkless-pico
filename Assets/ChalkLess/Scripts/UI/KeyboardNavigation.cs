using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ChalkLess.UI
{
    /// <summary>
    /// Tab and Shift+Tab walk through every control that can be used right now, one panel after another, and Enter
    /// presses the focused button. The wrist menu is left out: it only follows a hand, and each of its commands has a key.
    /// </summary>
    [DefaultExecutionOrder(50)] // after the panels have rebuilt this frame, before FocusRing draws
    public sealed class KeyboardNavigation : MonoBehaviour
    {
        private RectTransform[] panels = Array.Empty<RectTransform>();

        /// <param name="panelRoots">Panels made by <see cref="SpatialUI.Panel"/>, in the order Tab visits them.</param>
        public void Bind(params GameObject[] panelRoots) =>
            panels = panelRoots.Select(root => (RectTransform)root.transform.Find("Panel")).ToArray();

        private void LateUpdate()
        {
            var events = EventSystem.current;
            if (events == null) return;
            if (KeyPresses.Down(Key.Tab)) Move(KeyPresses.Shift);

            // XRUIInputModule has no keyboard submit by default when no action is assigned.
            var selected = events.currentSelectedGameObject;
            if (KeyPresses.EnterDown && selected && events.currentInputModule is XRUIInputModule xr &&
                xr.submitAction?.action?.enabled != true && panels.Any(panel => panel && selected.transform.IsChildOf(panel)) &&
                selected.TryGetComponent<Button>(out var button) && button.IsActive() && button.IsInteractable())
                button.onClick.Invoke();
        }

        /// <summary>Focuses the next control, or the previous one, wrapping round at the ends.</summary>
        public void Move(bool reverse)
        {
            var controls = Controls().ToArray();
            if (controls.Length == 0) return;
            int current = Array.FindIndex(controls, item => item.gameObject == EventSystem.current.currentSelectedGameObject);
            int next = current < 0 ? (reverse ? controls.Length - 1 : 0)
                : (current + (reverse ? -1 : 1) + controls.Length) % controls.Length;
            controls[next].Select();
            if (controls[next] is TMP_InputField field) field.ActivateInputField();
        }

        // Reading order on each panel: rows from the top, then left to right. A hidden panel's group is not interactable.
        private IEnumerable<Selectable> Controls() => panels.Where(panel => panel).SelectMany(panel =>
            panel.GetComponentsInChildren<Selectable>()
                .Where(control => control.IsActive() && control.IsInteractable())
                .OrderByDescending(control => Mathf.RoundToInt(panel.InverseTransformPoint(control.transform.position).y))
                .ThenBy(control => panel.InverseTransformPoint(control.transform.position).x));
    }
}

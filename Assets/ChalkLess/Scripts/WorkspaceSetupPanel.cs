using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ChalkLess
{
    /// <summary>
    /// World-space panel for the setup flow (garment choice, measurements, layout review) so the
    /// workspace is usable in a headset. Pointed at with XRI ray interactors via XRUIInputModule.
    /// </summary>
    public sealed class WorkspaceSetupPanel : MonoBehaviour
    {
        private const float Width = 540;
        private const float Height = 480;
        private static readonly Color Background = new Color(0.035f, 0.10f, 0.13f);
        private static readonly Color ButtonColor = new Color(0.12f, 0.36f, 0.37f);
        private static readonly Color AccentColor = new Color(0.18f, 0.55f, 0.40f);
        private static readonly Color WarningColor = new Color(1f, 0.82f, 0.45f);

        [SerializeField] private ChalkLessWorkspace workspace;
        [SerializeField] private CanvasGroup controls;
        [SerializeField] private RectTransform content;

        private string builtKey;
        private readonly List<Action> refreshers = new List<Action>();

        public static GameObject Create(ChalkLessWorkspace workspace, Transform anchor, Camera camera)
        {
            var root = new GameObject("Workspace Setup Panel", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup),
                typeof(TrackedDeviceGraphicRaycaster), typeof(GraphicRaycaster));
            root.SetActive(false);
            var rect = (RectTransform)root.transform;
            rect.SetParent(anchor, false);
            // Stands up at the far edge of the worktable, tilted back slightly towards the user.
            rect.localPosition = new Vector3(0, 0.40f, 0.60f);
            rect.localRotation = Quaternion.Euler(20, 0, 0);
            rect.localScale = Vector3.one * 0.0015f;
            rect.sizeDelta = new Vector2(Width, Height);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            var background = Element<Image>(rect, "Background", 0, 0, Width, Height);
            background.color = Background;
            background.raycastTarget = false;
            var panel = root.AddComponent<WorkspaceSetupPanel>();
            panel.workspace = workspace;
            panel.controls = root.GetComponent<CanvasGroup>();
            panel.content = Element<RectTransform>(rect, "Content", 0, 0, Width, Height);
            root.SetActive(true);
            return root;
        }

        private void OnEnable()
        {
            if (!workspace || !controls || !content)
            {
                Debug.LogError("Workspace setup panel references must be assigned.", this);
                enabled = false;
                return;
            }
            builtKey = null;
        }

        private void LateUpdate()
        {
            var stage = workspace.Stage;
            bool visible = stage != ChalkLessWorkspace.SetupStage.None;
            controls.alpha = visible ? 1 : 0;
            controls.interactable = visible;
            controls.blocksRaycasts = visible;
            if (!visible) return;
            string key = workspace.SetupKey;
            if (key != builtKey)
            {
                builtKey = key;
                Rebuild(stage);
            }
            foreach (var refresh in refreshers) refresh();
        }

        private void Rebuild(ChalkLessWorkspace.SetupStage stage)
        {
            refreshers.Clear();
            for (int index = content.childCount - 1; index >= 0; index--) Destroy(content.GetChild(index).gameObject);
            switch (stage)
            {
                case ChalkLessWorkspace.SetupStage.Garments: BuildGarments(); break;
                case ChalkLessWorkspace.SetupStage.Measurements: BuildMeasurements(); break;
                case ChalkLessWorkspace.SetupStage.Review: BuildReview(); break;
            }
        }

        private void BuildGarments()
        {
            Label("CHALKLESS  /  Choose a garment", 16, 12, Width - 32, 28, 20);
            const int columns = 3;
            const float gap = 8;
            float cellWidth = (Width - 32 - gap * (columns - 1)) / columns;
            int total = workspace.GarmentCount + workspace.ReferenceStyleCount;
            float cellHeight = Mathf.Min(40, (Height - 60 - gap * ((total + columns - 1) / columns)) / ((total + columns - 1) / columns));
            for (int index = 0; index < total; index++)
            {
                int captured = index;
                bool reference = index >= workspace.GarmentCount;
                string caption = reference ? workspace.ReferenceStyleLabel(index - workspace.GarmentCount) + " (sample)"
                    : workspace.GarmentLabel(index);
                float x = 16 + (index % columns) * (cellWidth + gap);
                float y = 50 + (index / columns) * (cellHeight + gap);
                AddButton(caption, x, y, cellWidth, cellHeight, reference ? Background * 2f : ButtonColor, () =>
                {
                    if (captured < workspace.GarmentCount) workspace.ChooseGarment(captured);
                    else workspace.OpenReferenceStyle(captured - workspace.GarmentCount);
                }, 15);
            }
        }

        private void BuildMeasurements()
        {
            Label(workspace.Garment + "  /  Measurements in cm", 16, 10, Width - 32, 26, 19);
            int count = workspace.MeasurementCount;
            float rowHeight = Mathf.Min(34, (Height - 140) / count);
            float buttonHeight = rowHeight - 4;
            for (int index = 0; index < count; index++)
            {
                int captured = index;
                float y = 42 + index * rowHeight;
                Label(workspace.MeasurementName(index), 16, y, 190, buttonHeight, 16, TextAnchor.MiddleLeft);
                float x = 214;
                foreach (int delta in new[] { -5, -1 })
                {
                    int d = delta;
                    AddButton(delta.ToString(), x, y, 44, buttonHeight, ButtonColor, () => workspace.AdjustMeasurement(captured, d), 16);
                    x += 48;
                }
                var value = Label("", x, y, 70, buttonHeight, 18);
                refreshers.Add(() => value.text = workspace.MeasurementValue(captured));
                x += 74;
                foreach (int delta in new[] { 1, 5 })
                {
                    int d = delta;
                    AddButton("+" + delta, x, y, 44, buttonHeight, ButtonColor, () => workspace.AdjustMeasurement(captured, d), 16);
                    x += 48;
                }
            }
            var error = Label("", 16, Height - 92, Width - 32, 36, 15);
            error.color = WarningColor;
            refreshers.Add(() => error.text = workspace.MeasurementError ?? string.Empty);
            float third = (Width - 32 - 16) / 3;
            AddButton("Back to garments", 16, Height - 50, third, 38, ButtonColor, workspace.ShowGarments, 16);
            AddButton("Reset defaults", 16 + third + 8, Height - 50, third, 38, ButtonColor, workspace.ResetMeasurementDefaults, 16);
            AddButton("Preview pattern", 16 + 2 * (third + 8), Height - 50, third, 38, AccentColor, () => workspace.PreviewPattern(), 16);
        }

        private void BuildReview()
        {
            Label("Review " + workspace.Garment + " layout", 16, 12, Width - 32, 28, 20);
            var dimensions = Label("", 16, 48, Width - 32, 30, 17);
            refreshers.Add(() => dimensions.text = workspace.Dimensions ?? string.Empty);
            Label(workspace.LayNote, 16, 84, Width - 32, 56, 16);
            float y = 150;
            if (!string.IsNullOrEmpty(workspace.FitWarning))
            {
                var warning = Label(workspace.FitWarning, 16, y, Width - 32, 110, 16);
                warning.color = WarningColor;
                y += 118;
                var toggle = AddButton("", 16, y, Width - 32, 40, ButtonColor, () => workspace.FitReviewed = !workspace.FitReviewed, 16);
                var caption = toggle.GetComponentInChildren<Text>();
                refreshers.Add(() => caption.text = (workspace.FitReviewed ? "[x]  " : "[  ]  ") + workspace.FitCheckLabel);
            }
            if (workspace.CanAdjustLayout) BuildLayoutControls(Height - 150);
            float half = (Width - 32 - 8) / 2;
            var start = AddButton(workspace.IsReferencePreview ? "Review sample steps" : "Start cutting guide",
                16 + half + 8, Height - 56, half, 42, AccentColor, workspace.StartGuide, 17);
            refreshers.Add(() => start.interactable = workspace.CanStartGuide);
            if (workspace.IsReferencePreview) AddButton("Back to garments", 16, Height - 56, half, 42, ButtonColor, workspace.ShowGarments, 17);
            else AddButton("Edit measurements", 16, Height - 56, half, 42, ButtonColor, workspace.EditMeasurements, 17);
        }

        private void BuildLayoutControls(float y)
        {
            var label = Label("", 16, y, Width - 32, 24, 15);
            refreshers.Add(() => label.text = workspace.LayoutLabel);
            double step = ChalkLessWorkspace.NudgeCm;
            var actions = new (string Caption, Action OnClick)[]
            {
                ("Turn", workspace.RotateLayout), ("Mirror", workspace.MirrorLayout), ("Centre", workspace.CentreLayout),
                ("Left", () => workspace.NudgeLayout(-step, 0)), ("Away", () => workspace.NudgeLayout(0, -step)),
                ("Near", () => workspace.NudgeLayout(0, step)), ("Right", () => workspace.NudgeLayout(step, 0))
            };
            const float gap = 6;
            float cell = (Width - 32 - gap * (actions.Length - 1)) / actions.Length;
            for (int index = 0; index < actions.Length; index++)
                AddButton(actions[index].Caption, 16 + index * (cell + gap), y + 28, cell, 36, ButtonColor, actions[index].OnClick, 15);
        }

        // ---- UI construction (positions are from the panel's top-left, in canvas units) ----

        private static T Element<T>(RectTransform parent, string name, float x, float y, float width, float height) where T : Component
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return typeof(T) == typeof(RectTransform) ? (T)(Component)rect : child.AddComponent<T>();
        }

        private Text Label(string text, float x, float y, float width, float height, int fontSize,
            TextAnchor alignment = TextAnchor.MiddleCenter) => Label(content, text, x, y, width, height, fontSize, alignment);

        private static Text Label(RectTransform parent, string text, float x, float y, float width, float height, int fontSize,
            TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            var label = Element<Text>(parent, "Label", x, y, width, height);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.color = Color.white;
            label.alignment = alignment;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Truncate;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        private Button AddButton(string caption, float x, float y, float width, float height, Color color, Action onClick, int fontSize)
        {
            var image = Element<Image>(content, caption, x, y, width, height);
            image.color = color;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());
            Label((RectTransform)image.transform, caption, 0, 0, width, height, fontSize);
            return button;
        }
    }
}

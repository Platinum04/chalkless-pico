using System;
using System.Collections.Generic;
using ChalkLess.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChalkLess
{
    /// <summary>
    /// World-space panel for the setup flow (garment choice, measurements, layout review), styled with
    /// <see cref="ChalkLessTheme"/>. It stands at the far edge of the worktable, tilted towards the tailor.
    /// </summary>
    public sealed class WorkspaceSetupPanel : MonoBehaviour
    {
        private const float Width = 600;
        private const float Height = 480;
        private const float Pad = ChalkLessTheme.Padding;
        private const float Inner = Width - 2 * Pad;
        private const float FooterY = Height - Pad - ChalkLessTheme.ButtonHeight;

        [SerializeField] private ChalkLessWorkspace workspace;
        [SerializeField] private CanvasGroup controls;
        [SerializeField] private RectTransform content;

        private string builtKey;
        private readonly List<Action> refreshers = new List<Action>();

        public static GameObject Create(ChalkLessWorkspace workspace, Transform anchor, Camera camera)
        {
            var rect = SpatialUI.Panel("Workspace Setup Panel", anchor, camera, new Vector2(Width, Height),
                new Vector3(0, 0.40f, 0.60f), Quaternion.Euler(20, 0, 0), out var group);
            group.alpha = 0;
            var panel = rect.gameObject.AddComponent<WorkspaceSetupPanel>();
            panel.workspace = workspace;
            panel.controls = group;
            panel.content = SpatialUI.Node(rect, "Content", 0, 0, Width, Height);
            rect.gameObject.SetActive(true);
            return rect.gameObject;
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
            SpatialUI.Fade(controls, stage != ChalkLessWorkspace.SetupStage.None);
            if (stage == ChalkLessWorkspace.SetupStage.None) return;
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
                case ChalkLessWorkspace.SetupStage.Clients: BuildClients(); break;
            }
        }

        private void Header(string overline, string title)
        {
            SpatialUI.Text(content, overline.ToUpperInvariant(), Pad, Pad, Inner, 16, ChalkLessTheme.Overline,
                ChalkLessTheme.TextSecondary, FontStyles.Bold).characterSpacing = 8;
            SpatialUI.Text(content, title, Pad, Pad + 18, Inner, 36, ChalkLessTheme.Title, ChalkLessTheme.TextPrimary, FontStyles.Bold);
        }

        // ---- Garments ----

        private void BuildGarments()
        {
            Header("ChalkLess", "Choose a garment");
            const int columns = 4;
            const float cardHeight = 48;
            const float step = cardHeight + ChalkLessTheme.Gap;
            float cardWidth = (Inner - ChalkLessTheme.Gap * (columns - 1)) / columns;
            float y = 96;
            for (int index = 0; index < workspace.GarmentCount; index++)
            {
                int captured = index;
                SpatialUI.Button(content, workspace.GarmentLabel(index), Pad + index % columns * (cardWidth + ChalkLessTheme.Gap),
                    y + index / columns * step, cardWidth, cardHeight, ButtonKind.Secondary, () => workspace.ChooseGarment(captured),
                    fontSize: 15);
            }
            if (workspace.ReferenceStyleCount == 0) return;
            y += (workspace.GarmentCount + columns - 1) / columns * step + 4;
            SpatialUI.Text(content, "SAMPLE PREVIEWS", Pad, y, Inner, 16, ChalkLessTheme.Overline,
                ChalkLessTheme.TextSecondary, FontStyles.Bold).characterSpacing = 8;
            y += 24;
            for (int index = 0; index < workspace.ReferenceStyleCount; index++)
            {
                int captured = index;
                float x = Pad + index % columns * (cardWidth + ChalkLessTheme.Gap);
                float cardY = y + index / columns * step;
                SpatialUI.Box(content, "Outline", x, cardY, cardWidth, cardHeight, ChalkLessTheme.SurfaceStroke, cardHeight / 2);
                SpatialUI.Box(content, "Fill", x + 1, cardY + 1, cardWidth - 2, cardHeight - 2, ChalkLessTheme.Surface, cardHeight / 2);
                SpatialUI.Button(content, workspace.ReferenceStyleLabel(index), x, cardY, cardWidth, cardHeight, ButtonKind.Ghost,
                    () => workspace.OpenReferenceStyle(captured), fontSize: 15);
            }
        }

        // ---- Measurements ----

        private void BuildMeasurements()
        {
            Header("Measurements  ·  cm", workspace.Garment);
            SpatialUI.Button(content, "Clients", Width - Pad - 104, Pad + 6, 104, 36, ButtonKind.Ghost, workspace.ShowClients, fontSize: 15);
            SpatialUI.Button(content, "Save client", Width - Pad - 104 - 8 - 124, Pad + 6, 124, 36, ButtonKind.Secondary,
                workspace.SaveClient, fontSize: 15);
            int count = workspace.MeasurementCount;
            int rows = (count + 1) / 2;
            const float rowStep = 52;
            const float control = 44;
            float columnWidth = (Inner - 16) / 2;
            for (int index = 0; index < count; index++)
            {
                int captured = index;
                float x = Pad + index / rows * (columnWidth + 16);
                float y = 96 + index % rows * rowStep;
                SpatialUI.Box(content, "Row", x, y, columnWidth, control, ChalkLessTheme.SurfaceSunken, control / 2);
                SpatialUI.Text(content, workspace.MeasurementName(index), x + 18, y, columnWidth - 170, control,
                    ChalkLessTheme.Body, ChalkLessTheme.TextSecondary);
                float right = x + columnWidth;
                SpatialUI.Button(content, "−", right - 3 * control - 8, y, control, control, ButtonKind.Secondary,
                    () => workspace.AdjustMeasurement(captured, -1), true, 22);
                var value = SpatialUI.Text(content, "", right - 2 * control - 8, y, control + 8, control, 19,
                    ChalkLessTheme.TextPrimary, FontStyles.Bold, TextAlignmentOptions.Center);
                refreshers.Add(() => value.text = workspace.MeasurementValue(captured));
                SpatialUI.Button(content, "+", right - control, y, control, control, ButtonKind.Primary,
                    () => workspace.AdjustMeasurement(captured, 1), true, 22);
            }
            var error = SpatialUI.Text(content, "", Pad, FooterY - 44, Inner, 36, ChalkLessTheme.Caption, ChalkLessTheme.Warning);
            refreshers.Add(() => error.text = workspace.MeasurementError ?? string.Empty);
            SpatialUI.Button(content, "Back", Pad, FooterY, 112, ChalkLessTheme.ButtonHeight, ButtonKind.Ghost, workspace.ShowGarments);
            SpatialUI.Button(content, "Reset", Pad + 120, FooterY, 120, ChalkLessTheme.ButtonHeight, ButtonKind.Secondary,
                workspace.ResetMeasurementDefaults);
            SpatialUI.Button(content, "Preview pattern", Width - Pad - 210, FooterY, 210, ChalkLessTheme.ButtonHeight,
                ButtonKind.Primary, () => workspace.PreviewPattern());
        }

        // ---- Review ----

        private void BuildReview()
        {
            Header(workspace.IsReferencePreview ? "Sample preview" : "Review layout", workspace.Garment);
            SpatialUI.Box(content, "Dimensions", Pad, 96, Inner, 40, ChalkLessTheme.SurfaceSunken, 20);
            var dimensions = SpatialUI.Text(content, "", Pad + 18, 96, Inner - 36, 40, ChalkLessTheme.Body,
                ChalkLessTheme.TextPrimary, FontStyles.Bold);
            refreshers.Add(() => dimensions.text = workspace.Dimensions ?? string.Empty);
            bool fabricControls = !workspace.IsReferencePreview;
            SpatialUI.Text(content, workspace.LayNote, Pad, 144, fabricControls ? Inner - 300 : Inner, 44, ChalkLessTheme.Caption,
                ChalkLessTheme.TextSecondary);
            if (fabricControls) BuildFabricControls(Width - Pad - 288, 144);
            if (workspace.CanAdjustLayout) BuildLayoutControls(196);
            if (!string.IsNullOrEmpty(workspace.FitWarning)) BuildFitWarning(272);
            if (workspace.IsReferencePreview)
                SpatialUI.Button(content, "Back", Pad, FooterY, 112, ChalkLessTheme.ButtonHeight, ButtonKind.Ghost, workspace.ShowGarments);
            else
                SpatialUI.Button(content, "Edit measurements", Pad, FooterY, 210, ChalkLessTheme.ButtonHeight, ButtonKind.Secondary,
                    workspace.EditMeasurements);
            var start = SpatialUI.Button(content, workspace.IsReferencePreview ? "Review steps" : "Start cutting",
                Width - Pad - 210, FooterY, 210, ChalkLessTheme.ButtonHeight, ButtonKind.Primary, workspace.StartGuide);
            refreshers.Add(() => start.interactable = workspace.CanStartGuide);
        }

        private void BuildLayoutControls(float y)
        {
            var label = SpatialUI.Text(content, "", Pad, y, Inner, 20, ChalkLessTheme.Caption, ChalkLessTheme.TextSecondary);
            refreshers.Add(() => label.text = workspace.LayoutLabel);
            y += 26;
            float height = ChalkLessTheme.CompactButtonHeight;
            float x = Pad;
            foreach (var (caption, action) in new (string, Action)[]
                     { ("Turn", workspace.RotateLayout), ("Mirror", workspace.MirrorLayout), ("Centre", workspace.CentreLayout) })
            {
                SpatialUI.Button(content, caption, x, y, 100, height, ButtonKind.Secondary, action, fontSize: 15);
                x += 108;
            }
            double nudge = ChalkLessWorkspace.NudgeCm;
            float arrow = (Width - Pad - x - 3 * 6) / 4;
            foreach (var (caption, dx, dy) in new[] { ("←", -nudge, 0d), ("↑", 0d, -nudge), ("↓", 0d, nudge), ("→", nudge, 0d) })
            {
                double mx = dx, my = dy;
                SpatialUI.Button(content, caption, x, y, arrow, height, ButtonKind.Secondary,
                    () => workspace.NudgeLayout(mx, my), true, 20);
                x += arrow + 6;
            }
        }

        private void BuildFabricControls(float x, float y)
        {
            var label = SpatialUI.Text(content, "", x, y - 4, 288, 16, ChalkLessTheme.Overline, ChalkLessTheme.TextSecondary,
                FontStyles.Bold);
            label.characterSpacing = 8;
            refreshers.Add(() => label.text = "FABRIC  " + workspace.FabricLabel);
            double step = ChalkLessWorkspace.FabricStepCm;
            var actions = new (string Caption, double Width, double Length)[]
                { ("W −", -step, 0), ("W +", step, 0), ("L −", 0, -step), ("L +", 0, step) };
            for (int index = 0; index < actions.Length; index++)
            {
                var (caption, dWidth, dLength) = actions[index];
                SpatialUI.Button(content, caption, x + index * 74, y + 14, 66, 32, ButtonKind.Secondary,
                    () => workspace.AdjustFabric(dWidth, dLength), true, 14);
            }
        }

        // ---- Clients ----

        private void BuildClients()
        {
            Header("Saved clients", workspace.Garment);
            int count = Mathf.Min(workspace.ClientCount, 6);
            if (count == 0)
                SpatialUI.Text(content, "No saved clients yet. Use Save client on the measurements screen.", Pad, 96, Inner, 44,
                    ChalkLessTheme.Body, ChalkLessTheme.TextSecondary);
            for (int index = 0; index < count; index++)
            {
                int captured = index;
                float y = 96 + index * 50;
                SpatialUI.Button(content, string.Empty, Pad, y, Inner - 104, 44, ButtonKind.Secondary, () => workspace.LoadClient(captured));
                SpatialUI.Text(content, workspace.ClientName(index), Pad + 20, y, 220, 44, ChalkLessTheme.Body, ChalkLessTheme.TextPrimary,
                    FontStyles.Bold);
                SpatialUI.Text(content, workspace.ClientDetail(index), Pad + 240, y, Inner - 364, 44, ChalkLessTheme.Caption,
                    ChalkLessTheme.TextSecondary);
                SpatialUI.Button(content, "Delete", Width - Pad - 96, y, 96, 44, ButtonKind.Ghost, () => workspace.DeleteClient(captured),
                    fontSize: 15);
            }
            if (workspace.ClientCount > count)
                SpatialUI.Text(content, $"+{workspace.ClientCount - count} older", Pad, 96 + count * 50, Inner, 24,
                    ChalkLessTheme.Caption, ChalkLessTheme.TextSecondary);
            SpatialUI.Button(content, "Back", Pad, FooterY, 112, ChalkLessTheme.ButtonHeight, ButtonKind.Ghost, workspace.EditMeasurements);
        }

        private void BuildFitWarning(float y)
        {
            SpatialUI.Box(content, "Warning", Pad, y, Inner, 72, ChalkLessTheme.WarningSurface, ChalkLessTheme.CardRadius);
            SpatialUI.Box(content, "Accent", Pad + 10, y + 14, 4, 44, ChalkLessTheme.Warning, 2);
            SpatialUI.Text(content, workspace.FitWarning, Pad + 26, y + 6, Inner - 40, 60, ChalkLessTheme.Caption, ChalkLessTheme.Warning);
            y += 80;
            var row = SpatialUI.Button(content, string.Empty, Pad, y, Inner, 44, ButtonKind.Ghost,
                () => workspace.FitReviewed = !workspace.FitReviewed);
            var rowRect = (RectTransform)row.transform;
            var box = SpatialUI.Box(rowRect, "Check", 14, 10, 24, 24, ChalkLessTheme.SurfaceRaised, 7);
            // A drawn check mark (two rotated strokes), so it never depends on font coverage.
            var tick = SpatialUI.Node(rowRect, "Tick", 14, 10, 24, 24);
            var shortStroke = SpatialUI.Box(tick, "Short", 5, 12, 8, 3, ChalkLessTheme.TextPrimary, 1.5f);
            shortStroke.rectTransform.localRotation = Quaternion.Euler(0, 0, -45);
            var longStroke = SpatialUI.Box(tick, "Long", 8, 10, 14, 3, ChalkLessTheme.TextPrimary, 1.5f);
            longStroke.rectTransform.localRotation = Quaternion.Euler(0, 0, 50);
            SpatialUI.Text(rowRect, workspace.FitCheckLabel, 52, 0, Inner - 64, 44, ChalkLessTheme.Body, ChalkLessTheme.TextPrimary);
            refreshers.Add(() =>
            {
                box.color = workspace.FitReviewed ? ChalkLessTheme.Primary : ChalkLessTheme.SurfaceRaised;
                tick.gameObject.SetActive(workspace.FitReviewed);
            });
        }
    }
}

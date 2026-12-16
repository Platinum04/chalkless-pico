using System;
using System.Collections.Generic;
using System.Linq;
using ChalkLess.Core;
using ChalkLess.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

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
        private const float HeadsetScale = 0.84f;

        [SerializeField] private ChalkLessWorkspace workspace;
        [SerializeField] private CanvasGroup controls;
        [SerializeField] private RectTransform content;

        private int libraryPage, measurementPage;
        private bool desktopInput;
        private string builtKey;
        private bool focusPage;
        private int focusMeasurement = -1;
        private readonly List<Action> refreshers = new List<Action>();

        public static GameObject Create(ChalkLessWorkspace workspace, Transform anchor, Camera camera, bool desktop)
        {
            var rect = SpatialUI.Panel("Workspace Setup Panel", anchor, camera, new Vector2(Width, Height),
                new Vector3(0, 0.40f, 0.60f), Quaternion.Euler(20, 0, 0),
                desktop ? new Vector2(0, 1) : (Vector2?)null, out var group);
            // In the headset, shrink the whole canvas to about 50 × 40 cm so it stays inside the Meta VR Glasses
            // 58° × 54° design area from about 50 cm away. The layout keeps its millimetre units, so nothing reflows.
            if (!desktop) rect.localScale *= HeadsetScale;
            group.alpha = 0;
            var panel = rect.gameObject.AddComponent<WorkspaceSetupPanel>();
            panel.workspace = workspace;
            panel.desktopInput = desktop;
            panel.controls = group;
            panel.content = SpatialUI.Node(rect, "Content", 0, 0, Width, Height);
            panel.enabled = true;
            group.gameObject.SetActive(true);
            return group.gameObject;
        }

        private void OnEnable()
        {
            if (!workspace || !controls || !content)
            {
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
                if (desktopInput && focusPage)
                {
                    var fields = content.GetComponentsInChildren<TMP_InputField>();
                    var field = focusMeasurement >= 0 ? fields.FirstOrDefault(f =>
                        f.name == "Edit " + workspace.MeasurementName(focusMeasurement)) : fields.FirstOrDefault();
                    if (field) { field.Select(); field.ActivateInputField(); }
                    else content.GetComponentsInChildren<Button>().FirstOrDefault(b => b.IsInteractable())?.Select();
                }
                focusPage = false;
                focusMeasurement = -1;
            }
            foreach (var refresh in refreshers) refresh();
            HandleKeyboardNavigation();
        }

        private void HandleKeyboardNavigation()
        {
            var keyboard = Keyboard.current;
            var events = EventSystem.current;
            if (keyboard == null || events == null) return;
            if (keyboard.tabKey.wasPressedThisFrame)
                MoveKeyboardFocus(keyboard.shiftKey.isPressed);

            // XRUIInputModule has no keyboard submit by default when no action is assigned.
            if (events.currentInputModule is UnityEngine.XR.Interaction.Toolkit.UI.XRUIInputModule xr &&
                xr.submitAction?.action?.enabled != true &&
                (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) &&
                events.currentSelectedGameObject &&
                events.currentSelectedGameObject.transform.IsChildOf(content) &&
                events.currentSelectedGameObject.TryGetComponent<Button>(out var button) && button.IsInteractable())
                button.onClick.Invoke();
        }

        private void MoveKeyboardFocus(bool reverse)
        {
            var events = EventSystem.current;
            var controlsInOrder = content.GetComponentsInChildren<Selectable>()
                .Where(control => control.IsActive() && control.IsInteractable())
                .OrderByDescending(control => Mathf.RoundToInt(content.InverseTransformPoint(control.transform.position).y))
                .ThenBy(control => content.InverseTransformPoint(control.transform.position).x)
                .ToArray();
            if (controlsInOrder.Length == 0) return;
            int current = Array.FindIndex(controlsInOrder, item => item.gameObject == events.currentSelectedGameObject);
            int next = current < 0 ? (reverse ? controlsInOrder.Length - 1 : 0)
                : (current + (reverse ? -1 : 1) + controlsInOrder.Length) % controlsInOrder.Length;
            var target = controlsInOrder[next];
            target.Select();
            if (target is TMP_InputField field) field.ActivateInputField();
        }

        private void Rebuild(ChalkLessWorkspace.SetupStage stage)
        {
            refreshers.Clear();
            for (int index = content.childCount - 1; index >= 0; index--)
            {
                var old = content.GetChild(index).gameObject;
                old.SetActive(false);
                Destroy(old);
            }
            switch (stage)
            {
                case ChalkLessWorkspace.SetupStage.Garments: BuildGarments(); break;
                case ChalkLessWorkspace.SetupStage.Measurements: BuildMeasurements(); break;
                case ChalkLessWorkspace.SetupStage.Review: BuildReview(); break;
                case ChalkLessWorkspace.SetupStage.Clients: BuildClients(); break;
                case ChalkLessWorkspace.SetupStage.Summary: BuildSummary(); break;
                case ChalkLessWorkspace.SetupStage.Calibration: BuildCalibration(); break;
                case ChalkLessWorkspace.SetupStage.GuideMenu: BuildGuideMenu(); break;
            }
        }

        private void Header(string overline, string title)
        {
            SpatialUI.Text(content, overline, Pad, Pad - 2, Inner, 18, ChalkLessTheme.Caption,
                ChalkLessTheme.TextSecondary);
            SpatialUI.Text(content, title, Pad, Pad + 18, Inner, 36, ChalkLessTheme.Title, ChalkLessTheme.TextPrimary, FontStyles.Bold);
        }

        // ---- Garments ----

        private void BuildGarments()
        {
            Header("ChalkLess", "Choose a garment");
            SpatialUI.Button(content, "Align table", Pad, FooterY, 170, 44, ButtonKind.Secondary, workspace.OpenCalibration);
            if (workspace.HasGuideSave)
                SpatialUI.Button(content, "Resume guide", Width - Pad - 180, FooterY, 180, 44, ButtonKind.Primary, workspace.ResumeGuide);
            const int perPage = 8;
            int count = workspace.GarmentCount + workspace.ReferenceStyleCount;
            int start = libraryPage * perPage;
            PageSwitch(libraryPage, count, perPage, 356, page => libraryPage = page);
            const float gap = 8;
            float width = (Inner - 3 * gap) / 4;
            for (int i = start; i < Mathf.Min(start + perPage, count); i++)
            {
                int index = i;
                bool measured = index < workspace.GarmentCount;
                string name = measured ? workspace.GarmentLabel(index) : workspace.ReferenceStyleLabel(index - workspace.GarmentCount);
                int slot = i - start;
                var card = SpatialUI.Button(content, name, Pad + slot % 4 * (width + gap),
                    86 + slot / 4 * 130, width, 122, ButtonKind.Secondary, () =>
                    {
                        measurementPage = 0;
                        if (measured) workspace.ChooseGarment(index);
                        else workspace.OpenReferenceStyle(index - workspace.GarmentCount);
                    }, fontSize: 15, cornerRadius: ChalkLessTheme.CardRadius);
                var face = (RectTransform)card.transform;
                SpatialUI.Box(face, "Drawing surface", 4, 4, width - 8, 72,
                    ChalkLessTheme.SurfaceSunken, ChalkLessTheme.CardRadius - 3);
                var caption = card.GetComponentInChildren<TextMeshProUGUI>();
                caption.rectTransform.sizeDelta = new Vector2(width - 10, 40);
                caption.rectTransform.anchoredPosition = new Vector2(width / 2, -98);
                caption.textWrappingMode = TextWrappingModes.Normal;
                SpatialUI.Node(face, name + " flat", 8, 6, width - 16, 68).gameObject.AddComponent<GarmentFlat>().Show(name);
            }
        }

        private void PageSwitch(int page, int count, int perPage, float y, Action<int> select)
        {
            int pages = (count + perPage - 1) / perPage;
            if (pages < 2) return;
            void Change(int next)
            {
                select(next);
                focusPage = true;
                builtKey = null;
            }
            SpatialUI.Button(content, "Previous", Pad, y, 108, 40, ButtonKind.Secondary,
                () => Change(page - 1)).interactable = page > 0;
            SpatialUI.Text(content, $"{page + 1} / {pages}", Pad + 116, y, Inner - 232, 40, 16,
                ChalkLessTheme.TextSecondary, align: TextAlignmentOptions.Center);
            SpatialUI.Button(content, "Next", Width - Pad - 108, y, 108, 40, ButtonKind.Secondary,
                () => Change(page + 1)).interactable = page + 1 < pages;
        }
        // ---- Measurements ----

        private void BuildGuideMenu()
        {
            Header("Cutting guide", "Paused");
            SpatialUI.Text(content, "Space / Right: next   •   Backspace / Left: back\nP: repeat   •   T: stitch lines   •   L: labels\nR: re-align   •   H: hide or show guides   •   M: menu",
                Pad, 94, Inner, 155, 20, ChalkLessTheme.TextPrimary);
            SpatialUI.Button(content, "Resume (M)", Pad, FooterY, 180, 44, ButtonKind.Primary,
                () => workspace.DispatchGuideCommand(ChalkLessWorkspace.GuideCommand.Menu));
        }

        private void BuildCalibration()
        {
            Header("Workspace", "Align the fabric");
            SpatialUI.Text(content, "Mark the two corners nearest you, check the 10 cm square with your tape, then Lock.",
                Pad, 90, Inner, 62, 18, ChalkLessTheme.TextPrimary);
            var size = NudgeStep.Fine;
            double Move() => FabricAlignment.TranslateStepMm(size);
            double Turn() => FabricAlignment.RotateStepDeg(size);
            // While corners are being marked, Left/Right/Closer/Further move the corner cursor instead of the table,
            // so corners can be marked from the panel alone (no keyboard or controller button needed).
            Action Shift(double dxMm, double heightMm, double dyMm, double yawDeg, bool movesCursor) => () =>
            {
                if (movesCursor && workspace.PickingCorners) workspace.MoveCornerCursor(dxMm * Move(), dyMm * Move());
                else workspace.NudgeAlignment(dxMm * Move(), heightMm * Move(), dyMm * Move(), yawDeg * Turn());
            };
            string[] captions = { "Left", "Right", "Lower", "Raise", "Closer", "Further", "Turn left", "Turn right" };
            Action[] actions = { Shift(-1, 0, 0, 0, true), Shift(1, 0, 0, 0, true),
                Shift(0, -1, 0, 0, false), Shift(0, 1, 0, 0, false),
                Shift(0, 0, -1, 0, true), Shift(0, 0, 1, 0, true),
                Shift(0, 0, 0, 1, false), Shift(0, 0, 0, -1, false) };
            bool[] movesCursor = { true, true, false, false, true, true, false, false };
            for (int i = 0; i < captions.Length; i++)
            {
                var button = SpatialUI.Button(content, captions[i], Pad + i % 4 * 137, 158 + i / 4 * 54,
                    128, 46, ButtonKind.Secondary, actions[i]);
                bool cursor = movesCursor[i];
                refreshers.Add(() => button.interactable = workspace.CanEditAlignment || cursor && workspace.PickingCorners);
            }

            string SizeLabel() => $"{Move():0} mm / {Turn():0.#}°";
            var moveSize = SpatialUI.Button(content, SizeLabel(), Pad, 272, 150, 44, ButtonKind.Secondary, () =>
            {
                size = size == NudgeStep.Fine ? NudgeStep.Coarse : NudgeStep.Fine;
            });
            var sizeLabel = moveSize.GetComponentInChildren<TextMeshProUGUI>();
            var markButton = SpatialUI.Button(content, "Mark corners (C)", Pad + 160, 272, 185, 44, ButtonKind.Secondary, () =>
            {
                if (workspace.PickingCorners) workspace.MarkCursorCorner();
                else workspace.BeginCornerPick();
            });
            var markLabel = markButton.GetComponentInChildren<TextMeshProUGUI>();
            var hint = SpatialUI.Text(content, workspace.CornerHint, Pad, 326, Inner, 65, 18, ChalkLessTheme.TextPrimary);
            var verify = SpatialUI.Button(content, "Square checked (V)", Pad, FooterY, 210, 44, ButtonKind.Secondary, workspace.VerifyAlignmentSquare);
            var lockButton = SpatialUI.Button(content, "Lock (L)", Pad + 225, FooterY, 145, 44, ButtonKind.Primary, () => workspace.FinishCalibration(true));
            refreshers.Add(() =>
            {
                sizeLabel.text = SizeLabel();
                markLabel.text = workspace.PickingCorners ? "Mark corner (Enter)" : "Mark corners (C)";
                hint.text = workspace.CornerHint;
                verify.interactable = workspace.CanCheckSquare;
                lockButton.interactable = workspace.CanLockAlignment;
            });
            SpatialUI.Button(content, "Cancel", Width - Pad - 100, FooterY, 100, 44, ButtonKind.Ghost, () => workspace.FinishCalibration(false));
        }

        private void BuildMeasurements()
        {
            Header("Measurements  ·  cm", workspace.Garment);
            SpatialUI.Button(content, "Clients", Width - Pad - 104, Pad + 6, 104, 36, ButtonKind.Ghost, workspace.ShowClients, fontSize: 15);
            SpatialUI.Button(content, "Save client", Width - Pad - 104 - 8 - 124, Pad + 6, 124, 36, ButtonKind.Secondary,
                workspace.SaveClient, fontSize: 15);
            int count = workspace.MeasurementCount;
            const int perPage = 5;
            measurementPage = Mathf.Clamp(measurementPage, 0, (count - 1) / perPage);
            int start = measurementPage * perPage;
            PageSwitch(measurementPage, count, perPage, 320, page => measurementPage = page);
            const float control = 44;
            const float columnWidth = Inner;
            for (int index = start; index < Mathf.Min(start + perPage, count); index++)
            {
                int captured = index;
                float x = Pad;
                float y = 80 + (index - start) * 47;
                SpatialUI.Box(content, "Row", x, y, columnWidth, control, ChalkLessTheme.SurfaceSunken, ChalkLessTheme.CardRadius);
                SpatialUI.Text(content, workspace.MeasurementName(index), x + 18, y, columnWidth - 170, control,
                    ChalkLessTheme.Body, ChalkLessTheme.TextSecondary);
                float right = x + columnWidth;
                SpatialUI.Button(content, "−", right - 3 * control - 8, y, control, control, ButtonKind.Secondary,
                    () => workspace.AdjustMeasurement(captured, -1), true, 22);
                var value = SpatialUI.Text(content, "", right - 2 * control - 8, y, control + 8, control, 19,
                    ChalkLessTheme.TextPrimary, FontStyles.Bold, TextAlignmentOptions.Center);
                if (desktopInput)
                {
                    var fieldBox = SpatialUI.Box(content, "Edit " + workspace.MeasurementName(index), right - 2 * control - 8,
                        y, control + 8, control, ChalkLessTheme.SurfaceRaised, 8);
                    fieldBox.raycastTarget = true;
                    fieldBox.gameObject.SetActive(false);
                    var viewport = (RectTransform)fieldBox.transform;
                    value.transform.SetParent(viewport, false);
                    value.rectTransform.anchoredPosition = new Vector2((control + 8) / 2, -control / 2);
                    var field = fieldBox.gameObject.AddComponent<TMP_InputField>();
                    field.textViewport = viewport;
                    field.textComponent = value;
                    field.targetGraphic = fieldBox;
                    field.contentType = TMP_InputField.ContentType.IntegerNumber;
                    field.characterLimit = 4;
                    field.SetTextWithoutNotify(workspace.MeasurementValue(captured));
                    field.onValueChanged.AddListener(text => workspace.SetMeasurement(captured, text));
                    fieldBox.gameObject.SetActive(true);
                    refreshers.Add(() => { if (!field.isFocused) field.SetTextWithoutNotify(workspace.MeasurementValue(captured)); });
                }
                else refreshers.Add(() => value.text = workspace.MeasurementValue(captured));
                SpatialUI.Button(content, "+", right - control, y, control, control, ButtonKind.Secondary,
                    () => workspace.AdjustMeasurement(captured, 1), true, 22);
            }
            // A layout bigger than the fabric: offer the size buttons here, beside the message that names both sizes.
            bool resize = workspace.FabricTooSmall;
            const float sizeButton = 56, sizeGap = 6;
            float buttonsWidth = 4 * sizeButton + 3 * sizeGap;
            var error = SpatialUI.Text(content, "", Pad, FooterY - 46, resize ? Inner - buttonsWidth - 12 : Inner, 40,
                ChalkLessTheme.Caption, ChalkLessTheme.Warning);
            if (resize) FabricButtons(Width - Pad - buttonsWidth, FooterY - 44, sizeButton, 36, sizeGap);
            refreshers.Add(() => error.text = workspace.MeasurementError ?? string.Empty);
            SpatialUI.Button(content, "Back", Pad, FooterY, 112, ChalkLessTheme.ButtonHeight, ButtonKind.Ghost, workspace.ShowGarments);
            SpatialUI.Button(content, "Reset", Pad + 120, FooterY, 120, ChalkLessTheme.ButtonHeight, ButtonKind.Secondary,
                workspace.ResetMeasurementDefaults);
            SpatialUI.Button(content, "Preview pattern", Width - Pad - 210, FooterY, 210, ChalkLessTheme.ButtonHeight,
                ButtonKind.Primary, () =>
                {
                    if (workspace.PreviewPattern() || workspace.InvalidMeasurementIndex < 0) return;
                    measurementPage = workspace.InvalidMeasurementIndex / perPage;
                    focusMeasurement = workspace.InvalidMeasurementIndex;
                    focusPage = true;
                    builtKey = null;
                });
        }

        // ---- Review ----

        private void BuildReview()
        {
            Header(workspace.IsReferencePreview ? "Sample preview" : "Review layout", workspace.Garment);
            if (!workspace.IsReferencePreview)
            {
                string Caption() => "Fabric: " + workspace.FabricContrast;
                var contrast = SpatialUI.Button(content, Caption(), Width - Pad - 160, Pad, 160, 40,
                    ButtonKind.Secondary, workspace.CycleFabricContrast, fontSize: 16);
                var caption = contrast.GetComponentInChildren<TextMeshProUGUI>();
                // Update the caption only on a selection, alongside the guide colours.
                contrast.onClick.AddListener(() => caption.text = Caption());
            }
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
            if (fabricControls)
                SpatialUI.Button(content, "Re-align (R)", Pad + 218, FooterY, 116, 44, ButtonKind.Secondary,
                    workspace.OpenCalibration, fontSize: 16);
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
            FabricButtons(x, y + 14, 66, 32, 8);
        }

        private void FabricButtons(float x, float y, float width, float height, float gap)
        {
            double step = ChalkLessWorkspace.FabricStepCm;
            var actions = new (string Caption, double Width, double Length)[]
                { ("W −", -step, 0), ("W +", step, 0), ("L −", 0, -step), ("L +", 0, step) };
            for (int index = 0; index < actions.Length; index++)
            {
                var (caption, dWidth, dLength) = actions[index];
                SpatialUI.Button(content, caption, x + index * (width + gap), y, width, height, ButtonKind.Secondary,
                    () => workspace.AdjustFabric(dWidth, dLength), true, 14);
            }
        }

        // ---- Summary ----

        private void BuildSummary()
        {
            Header("Cutting complete", workspace.Garment);
            SpatialUI.Box(content, "Pieces", Pad, 96, Inner, 40, ChalkLessTheme.SurfaceSunken, 20);
            SpatialUI.Box(content, "Done", Pad + 12, 108, 16, 16, ChalkLessTheme.Positive, 8);
            SpatialUI.Text(content, workspace.GuidePieces, Pad + 40, 96, Inner - 56, 40, ChalkLessTheme.Caption, ChalkLessTheme.TextPrimary);
            SpatialUI.Text(content, "SEWING ORDER", Pad, 150, Inner, 16, ChalkLessTheme.Overline, ChalkLessTheme.TextSecondary,
                FontStyles.Bold).characterSpacing = 8;
            var order = workspace.GuideSewingOrder;
            float rowHeight = Mathf.Min(40, (FooterY - 180 - 8) / Mathf.Max(1, order.Length));
            for (int index = 0; index < order.Length; index++)
            {
                float y = 176 + index * rowHeight;
                SpatialUI.Box(content, "Number", Pad, y + (rowHeight - 26) / 2, 26, 26, ChalkLessTheme.SurfaceRaised, 13);
                SpatialUI.Text(content, (index + 1).ToString(), Pad, y + (rowHeight - 26) / 2, 26, 26, 13, ChalkLessTheme.TextPrimary,
                    FontStyles.Bold, TextAlignmentOptions.Center);
                SpatialUI.Text(content, order[index], Pad + 40, y, Inner - 40, rowHeight, ChalkLessTheme.Caption, ChalkLessTheme.TextPrimary);
            }
            SpatialUI.Button(content, "Review steps", Pad, FooterY, 160, ChalkLessTheme.ButtonHeight, ButtonKind.Ghost, workspace.RestartGuide);
            SpatialUI.Button(content, "Undo finish", Pad + 166, FooterY, 134, ChalkLessTheme.ButtonHeight,
                ButtonKind.Secondary, workspace.PreviousGuideStep, fontSize: 15);
            SpatialUI.Button(content, "New garment", Width - Pad - 210, FooterY, 210, ChalkLessTheme.ButtonHeight, ButtonKind.Primary,
                workspace.ShowGarments);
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

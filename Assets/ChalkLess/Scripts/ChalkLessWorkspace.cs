using System;
using System.Linq;
using ChalkLess.Core;
using ChalkLess.Core.Assistant;
using ChalkLess.UI;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using TMPro;

namespace ChalkLess
{
    public sealed class ChalkLessWorkspace : MonoBehaviour
    {
        private static readonly string[] HiddenReferenceStyles =
        {
            "Palazzo (ladies)", "Joggers", "A-line dress", "Sheath dress", "Wrap dress",
            "Maxi / ball gown", "Bubu gown", "Kaftan long sleeve", "Kaftan short sleeve"
        };

        [SerializeField] private Transform patternGuides;
        private ReferenceStylePreview[] referenceStyles;
        private ReferenceStylePreview referenceStyle;
        private string[] referenceSteps;
        private GarmentDefinition garment = GarmentCatalog.All[0];
        private int step = SelectGarment;
        private Material lineMaterial;
        private Material markMaterial, labelMaterial;
        private Material activeCutMaterial;
        private Material stitchMaterial;
        private const string ContrastKey = "ChalkLess.FabricContrast";
        private static readonly string[] ContrastLabels = { "Patterned", "Light", "Dark" };
        private int contrast;
        public string FabricContrast => ContrastLabels[contrast];
        private ChalkLessTheme.GuidePalette Palette => ChalkLessTheme.FabricPalettes[contrast];

        public void CycleFabricContrast()
        {
            contrast = (contrast + 1) % ContrastLabels.Length;
            PlayerPrefs.SetInt(ContrastKey, contrast);
            PlayerPrefs.Save();
            visibleStep = int.MinValue;
        }
        private Camera workspaceCamera;
        private RectTransform desktopSidebar;
        private int visibleStep = int.MinValue;
        private const int SelectGarment = -2;
        private const int EnterMeasurements = -1;
        private const int ReviewPattern = -3;
        private const int ChooseClient = -4;
        public const double NudgeCm = 1;
        private string[] measurements;
        private string measurementError;
        private string dimensions;
        private string fitWarning;
        private bool fitReviewed;
        private PatternDraft draft;
        private LayoutPlacement placement;
        // Added to every measured guide path; reference previews always stay centred.
        private double offsetXCm;
        private double offsetYCm;
        private GameObject cuttingPanel;
        private GameObject setupPanel;

        private bool SeparateLays => garment.SeparateLays;
        private string GarmentName => referenceStyle?.name ?? garment.Name;
        private string[] Steps => referenceStyle != null ? referenceSteps : garment.Steps;

        public enum SetupStage { None, Garments, Measurements, Review, Clients, Summary, Calibration, GuideMenu }
        private const int Calibrating = -5;
        private GameObject calibrationRuler;
        private AlignmentSession alignment = new AlignmentSession();
        private Vector3 originalPosition;
        private Quaternion originalRotation;
        private AlignmentSession previousAlignment;
        private Camera alignmentCamera;
        private GameObject cornerCursor;
        private int cornersRemaining;
        private TablePoint leftCorner, keyboardCorner;
        private bool keyboardCursorActive;
        private bool Locked => alignment.State == AlignmentState.Locked;
        public bool PickingCorners => cornersRemaining > 0;
        public bool CanCheckSquare => !PickingCorners && alignment.State == AlignmentState.Preview;
        public bool CanLockAlignment => CanCheckSquare && alignment.ScaleChecked;
        public bool CanEditAlignment => !PickingCorners;
        public string CornerHint { get; private set; }
        private FabricDriftWatch drift;
        /// <summary>The pattern has moved since Lock. The guide stops at this step until the tailor re-aligns.</summary>
        public bool DriftWarning => Locked && step != Calibrating && drift?.Status == DriftStatus.Warning;
        // The watch sees the pattern move in the room, never the cloth itself, so the tailor still re-aligns if that slips.
        public string AlignmentNotice => !Locked ? ""
            : DriftWarning ? $"Pattern moved {drift.MovedMm:0} mm since Lock. Press R to re-align."
            : drift?.Status == DriftStatus.Unverified ? "Position not verified. Check the corners, or press R to re-align."
            : "Locked • square checked, pattern steady. Press R if the fabric itself moves.";

        /// <summary>
        /// The XRI starter rig turns and slides the view with the controller stick and jumps with the A button, which is
        /// also Next in the guide. Either would carry the pattern off the real fabric, and with gravity off a jump never
        /// comes back down. The tailor walks around the table instead.
        /// </summary>
        public static void StopControllerMovement(GameObject rig)
        {
            foreach (var move in rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement.ContinuousMoveProvider>(true))
                move.enabled = false;
            foreach (var turn in rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.ContinuousTurnProvider>(true))
                turn.enabled = false;
            foreach (var turn in rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning.SnapTurnProvider>(true))
                turn.enabled = false;
            foreach (var jump in rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump.JumpProvider>(true))
                jump.enabled = false;
        }

        private void WatchForDrift()
        {
            if (!Locked || step == Calibrating) return;
            bool warned = DriftWarning;
            drift.Tick(Time.unscaledDeltaTime);
            if (warned == DriftWarning) return;
            visibleStep = int.MinValue; // redraw, so the cut line dims or lights up again
            Debug.Log(DriftWarning ? $"ChalkLess: pattern moved {drift.MovedMm:0.0} mm since Lock, guide stopped."
                : "ChalkLess: drift warning cleared.", this);
        }

        public void BeginCornerPick()
        {
            if (step != Calibrating) return;
            alignment.ReAlign();
            cornersRemaining = 2;
            keyboardCorner = ToTablePoint(FabricNearLeft());
            keyboardCursorActive = true;
            CornerHint = "Move the marker to the near-left corner with Left, Right, Closer and Further, then press Mark corner. Keyboard: arrows, Enter.";
            if (!cornerCursor)
            {
                cornerCursor = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                cornerCursor.name = "Fabric corner cursor";
                Destroy(cornerCursor.GetComponent<Collider>());
                cornerCursor.transform.SetParent(calibrationRuler.transform, false);
                cornerCursor.transform.localScale = Vector3.one * 0.012f;
                cornerCursor.GetComponent<Renderer>().sharedMaterial = lineMaterial;
            }
            EventSystem.current?.SetSelectedGameObject(null);
        }

        private Vector3 FabricNearLeft() => fabricObject.TransformPoint(new Vector3(-0.5f, 0.5f, -0.5f));

        private TablePoint ToTablePoint(Vector3 world)
        {
            Vector3 local = Quaternion.Inverse(originalRotation) * (world - originalPosition);
            return new TablePoint(Units.MetresToMm(local.x), Units.MetresToMm(local.z));
        }

        private Vector3 OnTable(TablePoint point)
        {
            Vector3 world = originalPosition + originalRotation * new Vector3(
                (float)Units.MmToMetres(point.XMm), 0, (float)Units.MmToMetres(point.YMm));
            world.y = FabricNearLeft().y;
            return world;
        }

        private void ApplyAlignmentPose()
        {
            if (alignment.Pose is not FabricPose pose) return;
            var table = patternGuides.parent;
            Vector3 target = OnTable(pose.NearLeft);
            table.rotation = originalRotation * Quaternion.Euler(0, -(float)pose.YawDeg, 0);
            table.position += target - FabricNearLeft();
        }


        private bool TryAimCorner(out Vector3 point)
        {
            point = default;
            if (!alignmentCamera) return false;
            Ray ray;
            if (onDesktop)
            {
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (mouse == null) return false;
                Vector2 pixel = mouse.position.ReadValue();
                if (!alignmentCamera.pixelRect.Contains(pixel)) return false;
                ray = alignmentCamera.ScreenPointToRay(pixel);
            }
            else ray = new Ray(alignmentCamera.transform.position, alignmentCamera.transform.forward);
            var plane = new Plane(Vector3.up, patternGuides.position);
            if (!plane.Raycast(ray, out float distance) || distance > 5f) return false;
            point = ray.GetPoint(distance);
            return true;
        }

        /// <summary>Moves the corner cursor on the table (Further = away from the tailor). Arrow keys and panel buttons.</summary>
        public void MoveCornerCursor(double dxMm, double dyMm)
        {
            if (!PickingCorners || step != Calibrating) return;
            keyboardCursorActive = true;
            keyboardCorner += new TablePoint(dxMm, dyMm);
        }

        /// <summary>Marks the corner under the cursor. Enter key and the panel's Mark corner button.</summary>
        public void MarkCursorCorner()
        {
            if (!PickingCorners || step != Calibrating) return;
            MarkFabricCorner(OnTable(keyboardCorner));
        }

        public void ConfirmAimedCorner()
        {
            if (PickingCorners && TryAimCorner(out var point)) MarkFabricCorner(point);
        }

        public void MarkFabricCorner(Vector3 point)
        {
            if (!PickingCorners || step != Calibrating) return;
            var picked = ToTablePoint(point);
            double widthMm = Units.CmToMm(fabric.WidthCm);
            if (cornersRemaining == 2)
            {
                leftCorner = picked;
                keyboardCorner = ToTablePoint(FabricNearLeft() + patternGuides.parent.right *
                    (float)Units.MmToMetres(widthMm));
                cornersRemaining = 1;
                CornerHint = "Near-left marked. Now move the marker to the near-right corner and press Mark corner.";
                return;
            }

            var result = alignment.SetCorners(leftCorner, picked, widthMm, Units.CmToMm(fabric.LengthCm), out double measuredMm);
            if (result != CornerResult.Accepted)
            {
                CornerHint = result == CornerResult.CoincidentPoints
                    ? "Both picks are at the same corner. Mark the near-right corner."
                    : $"Measured {measuredMm:0.#} mm, expected {widthMm:0.#} mm. Retry near-right.";
                return;
            }

            ApplyAlignmentPose();
            StopCornerPick();
            CornerHint = "Check the far edge, then verify the 10 cm square and Lock.";
        }

        private void StopCornerPick()
        {
            cornersRemaining = 0;
            if (cornerCursor) cornerCursor.SetActive(false);
        }
        private int afterCalibration;
        private int cancelCalibration;
        public void OpenCalibration()
        {
            if (step == Calibrating) return;
            BeginCalibration(step, step);
        }

        private void BeginCalibration(int next, int cancel)
        {
            afterCalibration = next;
            cancelCalibration = cancel;
            originalPosition = patternGuides.parent.position;
            originalRotation = patternGuides.parent.rotation;
            previousAlignment = alignment;
            alignment = new AlignmentSession();
            StopCornerPick();
            CornerHint = "Set table height, then Mark corners (C). Verify the 10 cm square before locking.";
            step = Calibrating;
            if (!calibrationRuler)
            {
                calibrationRuler = new GameObject("20 cm scale check");
                calibrationRuler.transform.SetParent(patternGuides.parent, false);
                calibrationRuler.transform.localPosition = patternGuides.localPosition + Vector3.up * 0.006f;
                var ruler = calibrationRuler.AddComponent<LineRenderer>();
                ruler.useWorldSpace = false;
                ruler.sharedMaterial = lineMaterial;
                ruler.widthMultiplier = 0.002f;
                ruler.positionCount = 4;
                ruler.SetPositions(new[] { new Vector3(-0.1f,0,0.02f), new Vector3(-0.1f,0,0),
                    new Vector3(0.1f,0,0), new Vector3(0.1f,0,0.02f) });
                var square = new GameObject("10 cm test square");
                square.transform.SetParent(calibrationRuler.transform, false);
                square.transform.localPosition = Vector3.forward * 0.09f;
                var outline = square.AddComponent<LineRenderer>();
                outline.useWorldSpace = false;
                outline.sharedMaterial = lineMaterial;
                outline.widthMultiplier = ruler.widthMultiplier;
                outline.loop = true;
                outline.positionCount = 4;
                float halfSide = (float)Units.MmToMetres(50);
                outline.SetPositions(new[] {
                    new Vector3(-halfSide, 0, -halfSide), new Vector3(halfSide, 0, -halfSide),
                    new Vector3(halfSide, 0, halfSide), new Vector3(-halfSide, 0, halfSide)
                });
            }
            calibrationRuler.SetActive(true);
        }
        public void NudgeAlignment(double dxMm, double heightMm, double dyMm, double yawDeg)
        {
            if (step != Calibrating || PickingCorners) return;
            var table = patternGuides.parent;
            table.position += Vector3.up * (float)Units.MmToMetres(heightMm);
            if (alignment.Nudge(dxMm, dyMm, yawDeg))
            {
                ApplyAlignmentPose();
                CornerHint = "Check the 10 cm square again, then Lock.";
            }
            else if (alignment.State == AlignmentState.Editing)
            {
                table.Translate(new Vector3((float)Units.MmToMetres(dxMm), 0, (float)Units.MmToMetres(dyMm)));
                table.Rotate(Vector3.up, -(float)yawDeg);
            }
        }

        public void VerifyAlignmentSquare()
        {
            if (step != Calibrating || !CanCheckSquare) return;
            alignment.ConfirmScaleCheck();
            CornerHint = "Square checked. Lock to use this alignment.";
        }

        public void FinishCalibration(bool verified)
        {
            if (step != Calibrating) return;
            if (verified && (!CanLockAlignment || !alignment.Lock())) return;
            if (!verified)
            {
                patternGuides.parent.SetPositionAndRotation(originalPosition, originalRotation);
                if (cancelCalibration >= 0)
                {
                    StopCornerPick();
                    alignment.ReAlign();
                    CornerHint = "Guidance paused. Mark both corners (C) to continue.";
                    return;
                }
                alignment = previousAlignment;
            }

            previousAlignment = null;
            if (verified) drift.Begin();
            StopCornerPick();
            calibrationRuler.SetActive(false);
            step = verified ? afterCalibration : cancelCalibration;
            if (verified && step >= 0) SaveGuide();
        }

        // ---- Cutting guide ----
        public enum GuideCommand { Next, Back, Repeat, ToggleStitchLines, ToggleLabels, ReAlign, Menu, HideAll }

        private bool showStitches = true, showLabels = true;
        private bool guideMenu, hidden;
        private int lastStepCommandFrame = -1;
        private int lastGestureFrame = -1;
        public bool GuidanceHidden => hidden;
        public bool IsGuideVisible => step >= 0 && !guideMenu && !hidden;
        public bool CanUseGuideGestures => IsGuideVisible && (referenceStyle != null || step < 2 || step >= Steps.Length ||
            draft.CutSteps[step].Length == 0);

        public void DispatchGuideGesture(GuideCommand command)
        {
            if (!CanUseGuideGestures || !Application.isFocused || lastGestureFrame == Time.frameCount) return;
            lastGestureFrame = Time.frameCount;
            DispatchGuideCommand(command);
        }

        public void DispatchGuideCommand(GuideCommand command)
        {
            if (step == Calibrating) return;
            if (command == GuideCommand.HideAll && step >= 0)
            {
                hidden = !hidden;
                visibleStep = int.MinValue;
                if (hidden) EventSystem.current?.SetSelectedGameObject(null);
                return;
            }
            if (hidden) return;
            if (command == GuideCommand.Menu && step >= 0)
            {
                guideMenu = !guideMenu;
                visibleStep = int.MinValue;
                return;
            }
            if (guideMenu) return;
            if (command == GuideCommand.ReAlign)
            {
                OpenCalibration();
                return;
            }
            if (!IsGuideVisible) return;

            switch (command)
            {
                case GuideCommand.Next:
                case GuideCommand.Back:
                    if (lastStepCommandFrame == Time.frameCount) return;
                    if (command == GuideCommand.Next && DriftWarning) return;
                    lastStepCommandFrame = Time.frameCount;
                    if (command == GuideCommand.Next) AdvanceGuide();
                    else GoBackInGuide();
                    break;
                case GuideCommand.Repeat:
                    visibleStep = int.MinValue;
                    break;
                case GuideCommand.ToggleStitchLines:
                    showStitches = !showStitches;
                    visibleStep = int.MinValue;
                    break;
                case GuideCommand.ToggleLabels:
                    showLabels = !showLabels;
                    visibleStep = int.MinValue;
                    break;
            }
        }
        public bool CanAdvance => step >= 0 && step < Steps.Length;
        public string GuideTitle => !IsGuideVisible ? string.Empty :
            CanAdvance ? $"{GarmentName}  /  {step + 1} of {Steps.Length}  /  {Steps[step]}" : $"{GarmentName} guide complete";
        public string GuideInstruction => !IsGuideVisible ? string.Empty : CanAdvance
            ? (referenceStyle != null ? "Draft preview only. " + referenceStyle.steps[step].label : garment.Instructions[step])
            : (referenceStyle == null ? garment.Pieces : $"{Steps.Length} of {Steps.Length} steps reviewed");

        public int GuideStepCount => Steps.Length;
        /// <summary>Next button caption: plain for setup steps, "Cut done" once a cutting step is under way, "Finish" last.</summary>
        public string NextCaption => step >= Steps.Length - 1 ? "Finish"
            : step >= 2 && referenceStyle == null ? (draft.CutSteps[step].Length == 0 ? "Mark done" : "Cut done") : "Next";
        public string GuidePieces => garment.Pieces;
        public string[] GuideSewingOrder => garment.SewingOrder;
        public void RestartGuide() => EnterCuttingStep(0, step);

        private void EnterCuttingStep(int next, int cancel)
        {
            if (!onDesktop && !Locked && referenceStyle == null)
                BeginCalibration(next, cancel);
            else
            {
                step = next;
                SaveGuide();
            }
        }
        public float PinchNextProgress => pinch != null ? pinch.NextProgress : 0;
        public float PinchBackProgress => pinch != null ? pinch.BackProgress : 0;
        public bool HandsTracked => pinch != null && pinch.HandsTracked;
        private HandPinchInput pinch;
        /// <summary>Current step, or the step count once the guide is complete.</summary>
        public int GuideStepIndex => Mathf.Clamp(step, 0, Steps.Length);
        public string GuideOverline => !IsGuideVisible ? string.Empty :
            CanAdvance ? $"{GarmentName}  ·  Step {step + 1} of {Steps.Length}" : GarmentName;
        public string GuideStepName => !IsGuideVisible ? string.Empty : CanAdvance ? Steps[step] : "Guide complete";

        public string GuideLegend => !CanAdvance ? string.Empty
            : DriftWarning ? "Stop · The pattern has moved"
            : referenceStyle != null ? "Sample only · Not a cutting template"
            : step == 0 ? "Fabric setup · Do not cut"
            : step == 1 ? "Measure only · Do not cut"
            : draft.CutSteps[step].Length == 0 ? "Transfer the mark · Do not cut"
            : draft.StitchSteps[step].Length == 0 ? "Solid line = cut"
            : "Solid line = cut   /   Dashed line = stitch";

        public void NextGuideStep() => DispatchGuideCommand(GuideCommand.Next);
        private void AdvanceGuide()
        {
            if (CanAdvance) { step++; SaveGuide(); }
        }

        public void PreviousGuideStep() => DispatchGuideCommand(GuideCommand.Back);
        private void GoBackInGuide()
        {
            if (!IsGuideVisible) return;
            if (step > 0) EnterCuttingStep(step - 1, step);
            else { step = ReviewPattern; SaveGuide(); }
        }

        // ---- Setup (garment choice, measurements, review) ----
        public SetupStage Stage => hidden ? SetupStage.None : guideMenu ? SetupStage.GuideMenu : step == SelectGarment ? SetupStage.Garments : step == EnterMeasurements ? SetupStage.Measurements
            : step == Calibrating ? SetupStage.Calibration : step == ChooseClient ? SetupStage.Clients
            : step == Steps.Length && referenceStyle == null ? SetupStage.Summary
            : step == ReviewPattern ? SetupStage.Review : SetupStage.None;
        /// <summary>Changes whenever the setup panel's layout (not just its values) must be rebuilt.</summary>
        public string SetupKey => $"{Stage}|{GarmentName}|{measurements?.Length}|{fitWarning != null}|{referenceStyle != null}|{clientsVersion}|{FabricTooSmall}";
        public string Garment => GarmentName;
        public int GarmentCount => GarmentCatalog.All.Count;
        public string GarmentLabel(int index) => GarmentCatalog.All[index].Name;
        public int ReferenceStyleCount => referenceStyles?.Length ?? 0;
        public string ReferenceStyleLabel(int index) => referenceStyles[index].name;
        public void ChooseGarment(int index) => ChooseGarment(GarmentCatalog.All[index]);
        public void OpenReferenceStyle(int index) => OpenReferenceStyle(referenceStyles[index]);
        public void ShowGarments() => step = SelectGarment;

        public int MeasurementCount => measurements.Length;
        public string MeasurementName(int index) => garment.Measurements[index];
        public string MeasurementValue(int index) => measurements[index];
        public string MeasurementError => measurementError;
        public int MeasurementMinimum(int index) => garment.Minimums[index];
        public int MeasurementMaximum(int index) => garment.Maximums[index];

        // ---- Assistant (suggests only; the tailor fills, checks and decides) ----
        public bool AssistantMeasuring => Stage == SetupStage.Measurements && referenceStyle == null && garment != null;
        public bool AssistantHelping => IsGuideVisible && CanAdvance && referenceStyle == null && Stage != SetupStage.Summary;
        /// <summary>The current cutting plan as text: the only facts step help may answer from.</summary>
        public string AssistantPlan => !AssistantHelping ? string.Empty : AssistantMessages.PlanText(GarmentName, step + 1,
            Steps.Length, Steps[step], GuideInstruction, GuideLegend, LayNote, garment.Pieces, garment.SewingOrder,
            garment.Measurements, measurements);
        public int InvalidMeasurementIndex { get; private set; } = -1;
        public void SetMeasurement(int index, string value)
        {
            measurements[index] = value;
            measurementError = null;
        }

        public void AdjustMeasurement(int index, int delta)
        {
            int value = int.TryParse(measurements[index], out int parsed) ? parsed + delta : garment.Defaults[index];
            measurements[index] = Mathf.Clamp(value, garment.Minimums[index], garment.Maximums[index]).ToString();
            measurementError = null;
        }

        public void ResetMeasurementDefaults() => ResetMeasurements();

        public bool PreviewPattern()
        {
            if (!BuildMeasuredPattern()) return false;
            step = ReviewPattern;
            return true;
        }

        public bool IsReferencePreview => referenceStyle != null;
        public string Dimensions => dimensions;
        public string LayNote => referenceStyle != null
            ? "Fixed sample measurements. Outlines are scaled for viewing, not cutting; allowances are not shown."
            : SeparateLays ? "Separate lays. Check each piece and its grain before cutting."
            : "Verify the folds, fit and alignment before cutting.";
        public string FitWarning => fitWarning;
        public string FitCheckLabel => garment.FitCheck;
        public bool FitReviewed { get => fitReviewed; set => fitReviewed = value; }
        public bool CanStartGuide => string.IsNullOrEmpty(fitWarning) || fitReviewed;

        public void StartGuide()
        {
            if (Stage != SetupStage.Review || !CanStartGuide) return;
            EnterCuttingStep(0, ReviewPattern);
        }

        [Serializable] private sealed class GuideSave
        {
            public string style;
            public string[] values;
            public int step, turns;
            public bool mirror, reviewed;
            public double x, y, width, length;
        }
        private const string SaveKey = "ChalkLess.Guide.v1";
        public bool HasGuideSave => PlayerPrefs.HasKey(SaveKey);
        private void SaveGuide()
        {
            if (referenceStyle != null || draft == null) return;
            var save = new GuideSave { style = garment.Name, values = measurements, step = step,
                turns = placement.QuarterTurns, mirror = placement.Mirrored, x = placement.OffsetXCm,
                y = placement.OffsetYCm, width = fabric.WidthCm, length = fabric.LengthCm, reviewed = fitReviewed };
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(save));
            PlayerPrefs.Save();
        }
        public void ResumeGuide()
        {
            if (!HasGuideSave) return;
            GuideSave save;
            try { save = JsonUtility.FromJson<GuideSave>(PlayerPrefs.GetString(SaveKey)); }
            catch (ArgumentException) { return; }
            var style = GarmentCatalog.All.FirstOrDefault(item => item.Name == save?.style);
            if (style == null || save.values?.Length != style.Defaults.Length) return;
            ChooseGarment(style);
            measurements = save.values;
            alignment.ReAlign();
            fabric = new FabricSize(save.width, save.length);
            ApplyFabricObject();
            if (!BuildMeasuredPattern()) return;
            var savedPlacement = new LayoutPlacement(save.turns, save.mirror, save.x, save.y);
            if (PatternLayout.Fits(draft, savedPlacement, fabric))
                placement = PatternLayout.Clamp(draft, savedPlacement, fabric);
            BuildLayoutGuides();
            fitReviewed = save.reviewed;
            step = save.step == ReviewPattern || !CanStartGuide ? ReviewPattern : Mathf.Clamp(save.step, 0, Steps.Length);
            if (!onDesktop && !Locked && step >= 0 && step < Steps.Length)
                BeginCalibration(step, SelectGarment);
        }

        public void EditMeasurements()
        {
            if (referenceStyle == null) step = EnterMeasurements;
        }

        private void Start()
        {
            if (patternGuides == null)
            {
                Debug.LogError("Assign the Pattern Guides child on the Worktable.", this);
                enabled = false;
                return;
            }
            // Headset: use the XR rig camera and leave it alone. Desktop: use the orthographic
            // Workspace Camera (resized in LateUpdate) and park the rig so it doesn't render.
            var rig = FindAnyObjectByType<Unity.XR.CoreUtils.XROrigin>();
            var desktopObject = GameObject.Find("Workspace Camera");
            var desktop = desktopObject != null ? desktopObject.GetComponent<Camera>() : null;
            Camera panelCamera;
            // Android players target headsets. The display can report inactive during launch or wake.
            bool headset = Application.platform == RuntimePlatform.Android || UnityEngine.XR.XRSettings.isDeviceActive;
            if (headset)
            {
                if (rig == null || rig.Camera == null)
                {
                    Debug.LogError("ChalkLess startup: the headset scene needs an active XR Origin with a camera.", this);
                    enabled = false;
                    return;
                }
                // This script lives on the Workspace Camera object: switch off only the desktop
                // camera and listener, never the GameObject, or the workspace stops with it.
                if (desktop != null)
                {
                    desktop.enabled = false;
                    var desktopListener = desktop.GetComponent<AudioListener>();
                    if (desktopListener) desktopListener.enabled = false;
                }
                workspaceCamera = null;
                RequestHandTrackingPermission();
                panelCamera = rig.Camera;
                rig.RequestedTrackingOriginMode = Unity.XR.CoreUtils.XROrigin.TrackingOriginMode.Floor;
                // The XRI starter rig applies gravity; with no floor collider it falls forever and
                // the table vanishes overhead (seen in the PICO emulator). The tailor stands still.
                foreach (var gravity in rig.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity.GravityProvider>(true))
                    gravity.useGravity = false;
                StopControllerMovement(rig.gameObject);
                EnablePassthrough(rig.Camera);
                StartCoroutine(PlaceTableInFrontOfUser(rig.Camera.transform));
            }
            else
            {
                if (rig != null) rig.gameObject.SetActive(false);
                workspaceCamera = desktop != null ? desktop : Camera.main;
                if (workspaceCamera && !FindObjectsByType<AudioListener>().Any(listener => listener.enabled))
                {
                    var listener = workspaceCamera.GetComponent<AudioListener>();
                    if (!listener) listener = workspaceCamera.gameObject.AddComponent<AudioListener>();
                    listener.enabled = true;
                }
                panelCamera = workspaceCamera;
            }
            contrast = Mathf.Clamp(PlayerPrefs.GetInt(ContrastKey, 0), 0, ContrastLabels.Length - 1);
            alignmentCamera = panelCamera;
            fabricObject = patternGuides.parent.Find("Fabric");
            fabric = new FabricSize(PlayerPrefs.GetFloat(FabricWidthKey, (float)StandInFabric.WidthCm),
                PlayerPrefs.GetFloat(FabricLengthKey, (float)StandInFabric.LengthCm));
            ApplyFabricObject();
            // Tracked poses are relative to the rig's camera offset, so that is the room frame.
            drift = new FabricDriftWatch(fabricObject, !headset ? null
                : rig.CameraFloorOffsetObject ? rig.CameraFloorOffsetObject.transform : rig.transform);
            clients = ClientProfiles.Load();
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
            var markTexture = new Texture2D(1, 8, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 8; y++) markTexture.SetPixel(0, y, y < 2 || y >= 6 ? new Color(.12f,.12f,.12f) : Color.white);
            markTexture.Apply(false, true);
            markMaterial = new Material(lineMaterial) { mainTexture = markTexture };
            activeCutMaterial = new Material(lineMaterial) { mainTexture = CreateCutGlow() };
            stitchMaterial = new Material(lineMaterial) { mainTexture = CreateDashTexture() };
            ResetMeasurements();
            referenceStyles = ReferenceStylePreview.Load().Where(style => !HiddenReferenceStyles.Contains(style.name)
                && !GarmentCatalog.All.Any(measured => measured.Name == style.name)).ToArray();
            onDesktop = workspaceCamera != null;
            // Panel offsets are measured from the tabletop, not the table's feet on the floor.
            var panelAnchor = new GameObject("Panels").transform;
            panelAnchor.SetParent(patternGuides.parent, false);
            panelAnchor.localPosition = new Vector3(0, patternGuides.localPosition.y, 0);
            if (onDesktop) desktopSidebar = SpatialUI.CreateDesktopSidebar(panelAnchor);
            cuttingPanel = CuttingGuidePanel.Create(this, panelAnchor, panelCamera, onDesktop);
            setupPanel = WorkspaceSetupPanel.Create(this, panelAnchor, panelCamera, onDesktop);
            var assistantPanel = AssistantPanel.Create(this, panelAnchor, panelCamera, onDesktop);
            gameObject.AddComponent<KeyboardNavigation>().Bind(setupPanel, cuttingPanel, assistantPanel);
            gameObject.AddComponent<CuttingGuideControllerInput>().Bind(this);
            pinch = gameObject.AddComponent<HandPinchInput>();
            pinch.Bind(this);
            if (headset)
            {
                var handsFree = cuttingPanel.GetComponent<GuideHandsFree>();
                var trackingSpace = rig.CameraFloorOffsetObject ? rig.CameraFloorOffsetObject.transform : rig.transform;
                pinch.BindControls(handsFree, trackingSpace);
            }
            Debug.Log($"ChalkLess workspace ready ({(headset ? "headset" : "desktop")}).", this);
        }

        // PICO OS: hand tracking needs a runtime grant. Without it the system takes focus and the
        // XR session stops (black view). Same Unity Permission API the PICO SDK uses itself.
        private const string HandTrackingPermission = "com.picovr.permission.HAND_TRACKING";

        private static void RequestHandTrackingPermission()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (UnityEngine.Android.Permission.HasUserAuthorizedPermission(HandTrackingPermission)) return;
            var callbacks = new UnityEngine.Android.PermissionCallbacks();
            callbacks.PermissionDenied += _ =>
                Debug.LogWarning("ChalkLess: hand tracking permission denied; keyboard and controller input still work.");
            UnityEngine.Android.Permission.RequestUserPermission(HandTrackingPermission, callbacks);
#endif
        }

        // Headset: show the real room behind the virtual table through PICO video see-through (VST).
        // The AR Session stays for AR Foundation features such as plane detection.
        private static void EnablePassthrough(Camera camera)
        {
#if ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            ByteDance.PICO.XR.PXR_Manager.EnableVideoSeeThrough = true;
#endif
            if (FindAnyObjectByType<UnityEngine.XR.ARFoundation.ARSession>() == null)
                new GameObject("AR Session", typeof(UnityEngine.XR.ARFoundation.ARSession));
            if (camera.GetComponent<UnityEngine.XR.ARFoundation.ARCameraManager>() == null)
                camera.gameObject.AddComponent<UnityEngine.XR.ARFoundation.ARCameraManager>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0, 0, 0, 0);
        }

        // PICO turns see-through off when the app is paused; restore it on resume (as PXR_Manager does).
        private void OnApplicationPause(bool paused)
        {
#if ENABLE_PICO_XR_SDK && !UNITY_EDITOR
            if (!paused && ByteDance.PICO.XR.PXR_Manager.EnableVideoSeeThrough)
                ByteDance.PICO.XR.PXR_Plugin.Boundary.UPxr_SetSeeThroughBackground(true);
#endif
        }

        // Until the table is anchored to a real one, stand it 70 cm in front of wherever the user is looking.
        private System.Collections.IEnumerator PlaceTableInFrontOfUser(Transform head)
        {
            var table = patternGuides.parent;
            for (int frame = 0; frame < 30 && head.localPosition == Vector3.zero; frame++) yield return null;
            yield return null;
            var forward = Vector3.ProjectOnPlane(head.forward, Vector3.up);
            if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;
            forward.Normalize();
            var floor = head.position;
            floor.y = table.position.y;
            table.SetPositionAndRotation(floor + forward * 0.7f, Quaternion.LookRotation(forward, Vector3.up));
        }

        // Desktop: the panels sit in a left column; the table view fills the rest of the window.
        private bool onDesktop;
        private float PanelWidth => (640 + 2 * SpatialUI.DesktopMargin) * SpatialUI.DesktopScale;

        private void OnDestroy()
        {
            drift?.Dispose();
            if (cuttingPanel != null) Destroy(cuttingPanel);
            if (setupPanel != null) Destroy(setupPanel);
            if (lineMaterial != null) Destroy(lineMaterial);
            if (markMaterial) { Destroy(markMaterial.mainTexture); Destroy(markMaterial); }
            if (labelMaterial) Destroy(labelMaterial);
            if (activeCutMaterial != null)
            {
                Destroy(activeCutMaterial.mainTexture);
                Destroy(activeCutMaterial);
            }
            if (stitchMaterial != null)
            {
                Destroy(stitchMaterial.mainTexture);
                Destroy(stitchMaterial);
            }
        }

        private void LateUpdate()
        {
            if (workspaceCamera != null)
            {
                float split = Mathf.Min(0.6f, PanelWidth / Screen.width);
                if (desktopSidebar != null) desktopSidebar.anchorMax = new Vector2(split, 1);
                workspaceCamera.rect = new Rect(split, 0, 1 - split, 1);
                float aspect = workspaceCamera.pixelWidth / (float)Mathf.Max(1, workspaceCamera.pixelHeight);
                workspaceCamera.orthographicSize = Mathf.Max(0.69f, 1.03f / Mathf.Max(0.01f, aspect));
            }
            WatchForDrift();
            if (visibleStep == step) return;
            visibleStep = step;
            bool measured = referenceStyle == null;
            bool stopped = DriftWarning;
            for (int index = 0; index < patternGuides.childCount; index++)
            {
                var group = patternGuides.GetChild(index);
                group.gameObject.SetActive(!hidden && !guideMenu && (referenceStyle != null || SeparateLays
                    ? index == step || (SeparateLays && measured && step == ReviewPattern && index == 2) || (garment.FoldWithPlacket && measured && index == 0 && step == 3)
                    : index == 1 ? step == 1 : step >= 0 || step == ReviewPattern));
                foreach (Transform path in group)
                {
                    var line = path.GetComponent<LineRenderer>();
                    if (line == null)
                    {
                        if (path.TryGetComponent<TMPro.TextMeshPro>(out var label))
                        {
                            label.enabled = showLabels;
                            label.color = Palette.Mark;
                        }
                        continue;
                    }
                    if (path.name == MarkName)
                    {
                        line.startColor = line.endColor = index > step && step >= 0
                            ? Palette.Mark * new Color(1, 1, 1, 0.6f) : Palette.Mark;
                        continue;
                    }
                    bool stitch = path.name == "Stitch";
                    line.enabled = !stitch || (showStitches && index == step);
                    bool active = index == step && !stopped;
                    line.startColor = line.endColor = active
                        ? (stitch ? Palette.Stitch : index == 1 ? Palette.Measure : Palette.Active)
                        : index < step ? Palette.Done : Palette.Upcoming;
                    if (!stitch)
                    {
                        bool cutting = active && measured && index >= 2;
                        line.sharedMaterial = cutting ? activeCutMaterial : contrast == 0 && measured ? markMaterial : lineMaterial;
                        line.widthMultiplier = cutting ? GlowWidth : active ? ActiveCutWidth : CutWidth;
                    }
                }
            }
        }

        private void ChooseGarment(GarmentDefinition definition)
        {
            referenceStyle = null;
            FabricTooSmall = false;
            if (garment != definition || measurements == null)
            {
                garment = definition;
                ResetMeasurements();
            }
            step = EnterMeasurements;
        }

        private void ResetMeasurements()
        {
            measurements = Array.ConvertAll(garment.Defaults, value => value.ToString());
            measurementError = null;
        }

        private bool TryReadMeasurements(out int[] values)
        {
            InvalidMeasurementIndex = -1;
            values = new int[measurements.Length];
            for (int index = 0; index < values.Length; index++)
            {
                if (int.TryParse(measurements[index], out values[index]) &&
                    values[index] >= garment.Minimums[index] && values[index] <= garment.Maximums[index]) continue;
                InvalidMeasurementIndex = index;
                measurementError = $"{garment.Measurements[index]} must be {garment.Minimums[index]}–{garment.Maximums[index]} cm.";
                return false;
            }
            measurementError = garment.Validate(values);
            return measurementError == null;
        }

        private bool BuildMeasuredPattern()
        {
            if (!TryReadMeasurements(out var values)) return false;
            var cut = garment.Cut(values);
            var fitted = PatternLayout.AutoFit(cut, fabric);
            FabricTooSmall = fitted == null;
            if (fitted == null)
            {
                measurementError = FabricFitMessage(cut, false);
                return false;
            }
            draft = cut;
            placement = fitted.Value;
            fitWarning = cut.FitWarning;
            fitReviewed = false;
            BuildLayoutGuides();
            return true;
        }

        // ---- Fabric size ----
        private const string FabricWidthKey = "ChalkLess.FabricWidthCm";
        private const string FabricLengthKey = "ChalkLess.FabricLengthCm";
        public const double FabricStepCm = 5;
        private FabricSize fabric = FabricSize.StandIn;
        private Transform fabricObject;

        public string FabricLabel => $"{fabric.WidthCm:0} × {fabric.LengthCm:0} cm";

        /// <summary>The last Preview failed because the layout is bigger than the fabric. The measurements
        /// screen then offers the fabric size buttons, so the tailor need not open another style first.</summary>
        public bool FabricTooSmall { get; private set; }

        private string FabricFitMessage(PatternDraft cut, bool fits) => fits
            ? $"Cut layout {cut.WidthCm:0.#} × {cut.LengthCm:0.#} cm fits the {FabricLabel} fabric now. Press Preview pattern."
            : $"Cut layout: {cut.WidthCm:0.#} × {cut.LengthCm:0.#} cm. This exceeds the {FabricLabel} fabric either way round.";

        // After a resize on the measurements screen, say whether the current measurements fit now.
        private void RecheckFabricFit()
        {
            if (!TryReadMeasurements(out var values)) return;
            var cut = garment.Cut(values);
            measurementError = FabricFitMessage(cut, PatternLayout.AutoFit(cut, fabric) != null);
        }

        /// <summary>Resizes the fabric. Refused when the current layout would no longer fit either way round.</summary>
        public void AdjustFabric(double dWidthCm, double dLengthCm)
        {
            var next = new FabricSize(fabric.WidthCm + dWidthCm, fabric.LengthCm + dLengthCm);
            LayoutPlacement? fitted = draft == null ? LayoutPlacement.Identity
                : PatternLayout.Fits(draft, placement, next) ? PatternLayout.Clamp(draft, placement, next) : PatternLayout.AutoFit(draft, next);
            if (fitted == null) return;
            if (!next.WidthCm.Equals(fabric.WidthCm) || !next.LengthCm.Equals(fabric.LengthCm)) alignment.ReAlign();
            fabric = next;
            PlayerPrefs.SetFloat(FabricWidthKey, (float)fabric.WidthCm);
            PlayerPrefs.SetFloat(FabricLengthKey, (float)fabric.LengthCm);
            ApplyFabricObject();
            if (Stage == SetupStage.Measurements && FabricTooSmall) RecheckFabricFit();
            if (draft == null || referenceStyle != null) return;
            placement = PatternLayout.Clamp(draft, fitted.Value, fabric);
            BuildLayoutGuides();
        }

        private void ApplyFabricObject()
        {
            if (fabricObject == null) return;
            var scale = fabricObject.localScale;
            fabricObject.localScale = new Vector3(CmToMetres(fabric.WidthCm), scale.y, CmToMetres(fabric.LengthCm));
        }

        // ---- Client profiles ----
        private ClientProfiles clients;
        private int clientsVersion;
        private TouchScreenKeyboard nameKeyboard;

        public int ClientCount => clients?.Count ?? 0;
        public string ClientName(int index) => clients[index].name;
        public string ClientDetail(int index) =>
            $"{clients[index].garment}  ·  {new DateTime(clients[index].savedTicks, DateTimeKind.Utc).ToLocalTime():d MMM}";
        public void ShowClients() => step = ChooseClient;

        public void LoadClient(int index)
        {
            var profile = clients[index];
            var definition = GarmentCatalog.All.FirstOrDefault(entry => entry.Name == profile.garment);
            if (definition == null || profile.values.Length != definition.Defaults.Length) return;
            referenceStyle = null;
            garment = definition;
            measurements = Array.ConvertAll(profile.values, value => value.ToString());
            measurementError = null;
            step = EnterMeasurements;
        }

        public void DeleteClient(int index)
        {
            clients.Delete(index);
            clientsVersion++;
        }

        /// <summary>Saves the current measurements; on a headset the system keyboard asks for the client's name first.</summary>
        public void SaveClient()
        {
            if (!TryReadMeasurements(out _)) return;
            if (TouchScreenKeyboard.isSupported)
                nameKeyboard = TouchScreenKeyboard.Open(clients.NextDefaultName(), TouchScreenKeyboardType.Default, false, false, false, false, "Client name");
            else StoreClient(clients.NextDefaultName());
        }

        private static float CmToMetres(double cm) => (float)Units.MmToMetres(Units.CmToMm(cm));

        private void HandleAlignmentKeyboard(Keyboard keyboard)
        {
            if (KeyPresses.Down(Key.Escape))
            {
                if (PickingCorners)
                {
                    StopCornerPick();
                    CornerHint = "Corner pick cancelled. Press C to mark both corners.";
                }
                else FinishCalibration(false);
                return;
            }
            if (KeyPresses.Down(Key.C))
            {
                BeginCornerPick();
                return;
            }
            if (!PickingCorners)
            {
                if (KeyPresses.Down(Key.V)) VerifyAlignmentSquare();
                if (KeyPresses.Down(Key.L)) FinishCalibration(true);
                return;
            }
            if (EventSystem.current?.currentSelectedGameObject) return;

            int dx = (KeyPresses.Down(Key.RightArrow) ? 1 : 0) - (KeyPresses.Down(Key.LeftArrow) ? 1 : 0);
            int dy = (KeyPresses.Down(Key.UpArrow) ? 1 : 0) - (KeyPresses.Down(Key.DownArrow) ? 1 : 0);
            if (dx != 0 || dy != 0)
            {
                var size = KeyPresses.Shift ? NudgeStep.Coarse : NudgeStep.Fine;
                double move = FabricAlignment.TranslateStepMm(size);
                MoveCornerCursor(dx * move, dy * move);
            }
            if (KeyPresses.EnterDown)
                MarkCursorCorner();
        }

        /// <summary>True while a text field has focus, so typing never fires guide shortcuts.</summary>
        private static bool TypingInField()
        {
            var selected = EventSystem.current ? EventSystem.current.currentSelectedGameObject : null;
            return selected && selected.TryGetComponent<TMP_InputField>(out var field) && field.isFocused;
        }

        // Guide shortcuts: Right/Space = next, Left/Backspace = back.
        private void HandleKeyboard()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (step == Calibrating)
            {
                HandleAlignmentKeyboard(keyboard);
                return;
            }
            if (TypingInField()) return;
            if (KeyPresses.Down(Key.H)) DispatchGuideCommand(GuideCommand.HideAll);
            else if (KeyPresses.Down(Key.M)) DispatchGuideCommand(GuideCommand.Menu);
            else if (KeyPresses.Down(Key.R) && (IsGuideVisible || step == ReviewPattern || step == SelectGarment))
                DispatchGuideCommand(GuideCommand.ReAlign);
            else if (KeyPresses.Down(Key.RightArrow) || KeyPresses.Down(Key.Space)) NextGuideStep();
            else if (KeyPresses.Down(Key.LeftArrow) || KeyPresses.Down(Key.Backspace)) PreviousGuideStep();
            else if (KeyPresses.Down(Key.T)) DispatchGuideCommand(GuideCommand.ToggleStitchLines);
            else if (KeyPresses.Down(Key.L)) DispatchGuideCommand(GuideCommand.ToggleLabels);
            else if (KeyPresses.Down(Key.P)) DispatchGuideCommand(GuideCommand.Repeat);
        }

        private void StoreClient(string name)
        {
            clients.Save(name, garment.Name, Array.ConvertAll(measurements, int.Parse));
            clientsVersion++;
            measurementError = $"Saved for {(string.IsNullOrWhiteSpace(name) ? "client" : name.Trim())}.";
        }

        private void Update()
        {
            if (PickingCorners)
            {
                var mouse = Mouse.current;
                bool click = onDesktop && mouse != null && mouse.leftButton.wasPressedThisFrame;
                if (onDesktop && mouse != null && (click || mouse.delta.ReadValue().sqrMagnitude > 0))
                    keyboardCursorActive = false;
                bool aimed = TryAimCorner(out var point);
                if (keyboardCursorActive)
                {
                    point = OnTable(keyboardCorner);
                    aimed = true;
                }
                cornerCursor.SetActive(aimed);
                if (aimed)
                {
                    cornerCursor.transform.position = point + Vector3.up * 0.006f;
                    if (click)
                        MarkFabricCorner(point);
                }
            }
            HandleKeyboard();
            if (nameKeyboard == null || nameKeyboard.status == TouchScreenKeyboard.Status.Visible) return;
            if (nameKeyboard.status == TouchScreenKeyboard.Status.Done) StoreClient(nameKeyboard.text);
            nameKeyboard = null;
        }

        // ---- Layout placement (review stage only, so guide steps never move mid-cut) ----
        public bool CanAdjustLayout => Stage == SetupStage.Review && referenceStyle == null && draft != null;
        public string LayoutLabel => !CanAdjustLayout ? string.Empty :
            $"Turned {placement.QuarterTurns * 90}°{(placement.Mirrored ? ", mirrored" : string.Empty)}, " +
            $"offset {placement.OffsetXCm:+0;-0;0} / {placement.OffsetYCm:+0;-0;0} cm";

        public void RotateLayout() => SetPlacement(PatternLayout.Rotate(draft, placement, fabric));
        public void MirrorLayout() => SetPlacement(placement.WithMirror(!placement.Mirrored));
        public void NudgeLayout(double dxCm, double dyCm) => SetPlacement(PatternLayout.Nudge(draft, placement, dxCm, dyCm, fabric));
        public void CentreLayout() => SetPlacement(placement.WithOffset(0, 0));

        private void SetPlacement(LayoutPlacement next)
        {
            if (!CanAdjustLayout || next.Equals(placement)) return;
            placement = next;
            BuildLayoutGuides();
        }

        private void BuildLayoutGuides()
        {
            var (widthCm, lengthCm, cutSteps, stitchSteps, _) = PatternLayout.Apply(draft, placement);
            dimensions = $"Cut layout: {widthCm:0.#} × {lengthCm:0.#} cm";
            offsetXCm = placement.OffsetXCm;
            offsetYCm = placement.OffsetYCm;
            var marks = PatternLayout.Apply(PatternMarks.For(draft), draft, placement);
            ClearGuideObjects();
            for (int index = 0; index < Steps.Length; index++)
            {
                var group = new GameObject(Steps[index]).transform;
                group.SetParent(patternGuides, false);
                foreach (var path in cutSteps[index]) AddPath(group, path, false, widthCm, lengthCm);
                foreach (var path in stitchSteps[index]) AddPath(group, path, true, widthCm, lengthCm);
                if (index == 1) AddLayoutDimensions(group, widthCm, lengthCm);
                foreach (var mark in marks)
                    if (mark.Step == index) AddMark(group, mark, widthCm, lengthCm);
            }
        }

        private const string MarkName = "Mark";
        private const float MarkWidth = 0.004f;
        private const float MarkLabelHeight = 0.12f; // TextMeshPro 3D font size: about 1.2 cm cap height.

        private void AddMark(Transform group, PatternMark mark, double width, double length)
        {
            foreach (var path in mark.Paths)
            {
                AddPath(group, path, false, width, length);
                var line = group.GetChild(group.childCount - 1);
                line.name = MarkName;
                var renderer = line.GetComponent<LineRenderer>();
                renderer.widthMultiplier = MarkWidth;
                renderer.sharedMaterial = markMaterial;
            }
            if (string.IsNullOrEmpty(mark.Label)) return;
            var label = new GameObject(mark.Label, typeof(RectTransform)).AddComponent<TMPro.TextMeshPro>();
            label.transform.SetParent(group, false);
            label.transform.localPosition = TablePoint(mark.LabelAt, 0.004f, width, length);
            // Drafting Y runs down the fabric, i.e. towards the tailor (-Z). Read left to right, or away from the tailor.
            var direction = new Vector2((float)mark.LabelDirection.Item1, -(float)mark.LabelDirection.Item2);
            if (direction.x < -0.01f || (Mathf.Abs(direction.x) <= 0.01f && direction.y < 0)) direction = -direction;
            label.transform.localRotation = Quaternion.Euler(90, -Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, 0);
            label.rectTransform.sizeDelta = new Vector2(0.4f, 0.03f);
            label.font = SpatialUI.Font;
            if (!labelMaterial)
            {
                labelMaterial = new Material(label.fontSharedMaterial);
                labelMaterial.SetColor(TMPro.ShaderUtilities.ID_OutlineColor, new Color32(40, 28, 15, 255));
                labelMaterial.SetFloat(TMPro.ShaderUtilities.ID_OutlineWidth, .24f);
                labelMaterial.EnableKeyword("OUTLINE_ON");
            }
            label.fontSharedMaterial = labelMaterial;
            label.fontSize = MarkLabelHeight;
            label.fontStyle = TMPro.FontStyles.Bold;
            label.characterSpacing = 12;
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            label.color = Palette.Mark;
            label.text = mark.Label;
        }

        private Vector3 TablePoint((double X, double Y) point, float height, double width, double length) =>
            new Vector3(CmToMetres(point.X - width / 2 + offsetXCm), height, CmToMetres(length / 2 - point.Y - offsetYCm));

        private void ClearGuideObjects()
        {
            for (int index = patternGuides.childCount - 1; index >= 0; index--)
            {
                var oldGuide = patternGuides.GetChild(index);
                oldGuide.gameObject.SetActive(false);
                oldGuide.SetParent(null, false);
                Destroy(oldGuide.gameObject);
            }
            visibleStep = int.MinValue;
        }

        private void OpenReferenceStyle(ReferenceStylePreview style)
        {
            ClearGuideObjects();
            draft = null;
            offsetXCm = offsetYCm = 0;
            referenceStyle = style;
            referenceSteps = style.steps.Select(sample => sample.title).ToArray();
            fitWarning = null;
            dimensions = style.measurements;
            for (int index = 0; index < style.steps.Length; index++)
            {
                var sample = style.steps[index];
                var group = new GameObject(sample.title).transform;
                group.SetParent(patternGuides, false);
                var points = sample.lines.SelectMany(line => line.points).ToArray();
                if (points.Length == 0) continue;
                float left = points.Min(point => point.x);
                float top = points.Min(point => point.y);
                float width = points.Max(point => point.x) - left;
                float height = points.Max(point => point.y) - top;
                float scale = Mathf.Min(1, 140 / Mathf.Max(1, width), 72 / Mathf.Max(1, height));
                foreach (var path in sample.lines)
                    AddPath(group, path.points.Select(point => ((double)(point.x - left) * scale,
                        (double)(point.y - top) * scale)).ToArray(), false, width * scale, height * scale);
            }
            step = ReviewPattern;
        }

        private void AddLayoutDimensions(Transform group, double width, double length)
        {
            const double gap = 2;
            const double tick = 0.75;
            double widthGuideY = length + gap;
            double lengthGuideX = -gap;
            AddPath(group, new[] { (0d, widthGuideY), (width, widthGuideY) }, false, width, length);
            AddPath(group, new[] { (lengthGuideX, 0d), (lengthGuideX, length) }, false, width, length);
            foreach (double edge in new[] { 0d, width })
                AddPath(group, new[] { (edge, widthGuideY - tick), (edge, widthGuideY + tick) }, false, width, length);
            foreach (double edge in new[] { 0d, length })
                AddPath(group, new[] { (lengthGuideX - tick, edge), (lengthGuideX + tick, edge) }, false, width, length);
        }

        private void AddPath(Transform parent, (double X, double Y)[] points, bool stitch, double width, double length)
        {
            Vector3 Position((double X, double Y) point) => TablePoint(point, stitch ? 0.005f : 0.004f, width, length);
            var line = CreateLine(parent, stitch);
            line.positionCount = points.Length;
            for (int index = 0; index < points.Length; index++) line.SetPosition(index, Position(points[index]));
        }

        // One dash period (12 mm on, 10 mm off) across DashPixels texels, tiled along the line.
        private const float StitchWidth = 0.003f;
        private const float CutWidth = 0.003f;
        private const float ActiveCutWidth = 0.005f;
        private const float GlowWidth = 0.012f;

        private static Texture2D CreateCutGlow()
        {
            const int samples = 64;
            var texture = new Texture2D(1, samples, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < samples; y++)
            {
                float distance = Mathf.Abs(2f * (y + 0.5f) / samples - 1) * GlowWidth / 2;
                float fade = Mathf.InverseLerp(GlowWidth / 2, ActiveCutWidth / 2, distance);
                // A narrow dark shoulder gives the centre contrast even on blue or light prints.
                float ink = Mathf.SmoothStep(0.14f, 1, Mathf.InverseLerp(0.0032f, 0.0022f, distance));
                texture.SetPixel(0, y, new Color(ink, ink, ink, fade * fade));
            }
            texture.Apply(false, true);
            return texture;
        }
        private const float DashPeriod = 0.022f;
        private const int DashPixels = 22;
        private const int DashOnPixels = 12;

        private static Texture2D CreateDashTexture()
        {
            const int rows = 8;
            var texture = new Texture2D(DashPixels, rows, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point
            };
            for (int y = 0; y < rows; y++)
            {
                var ink = y < 2 || y >= rows - 2 ? Color.gray : Color.white;
                for (int x = 0; x < DashPixels; x++) texture.SetPixel(x, y, x < DashOnPixels ? ink : Color.clear);
            }
            texture.Apply();
            return texture;
        }

        private LineRenderer CreateLine(Transform parent, bool stitch)
        {
            var path = new GameObject(stitch ? "Stitch" : "Cut");
            path.transform.SetParent(parent, false);
            var line = path.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.widthMultiplier = stitch ? StitchWidth : CutWidth;
            line.numCapVertices = line.numCornerVertices = 4;
            line.sharedMaterial = stitch ? stitchMaterial : lineMaterial;
            if (stitch)
            {
                line.textureMode = LineTextureMode.Tile;
                line.textureScale = new Vector2(1 / DashPeriod, 1);
            }
            line.shadowCastingMode = ShadowCastingMode.Off;
            return line;
        }
    }
}

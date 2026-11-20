using System;
using System.Linq;
using ChalkLess.Core;
using UnityEngine;
using UnityEngine.Rendering;
using Draft = System.ValueTuple<double, double, System.ValueTuple<double, double>[][][], System.ValueTuple<double, double>[][][], string>;

namespace ChalkLess
{
    public sealed class ChalkLessWorkspace : MonoBehaviour
    {
        private sealed class GarmentDefinition
        {
            public string Name;
            public string[] Steps;
            public string[] Instructions;
            public string[] Measurements;
            public int[] Defaults;
            public int[] Minimums;
            public int[] Maximums;
            public Func<int[], Draft> Cut;
            public Func<int[], string> Validate = _ => null;
            public bool SeparateLays;
            public bool FoldWithPlacket;
            public string FitCheck = "I have checked the sleeve fit";
            public string Pieces;
        }

        private static readonly string[] KaftanSteps = { "Fold", "Measure", "Neckline", "Front placket", "Shoulder", "Sleeve", "Side seam", "Hem" };
        private static readonly string[] KaftanInstructions = { "Place each body piece on the fold.", "Check the cut footprint and grain.",
            "Cut the neckline.", "Cut the placket on the front only.", "Cut both shoulder edges.",
            "Use a separate lay for two mirrored sleeves.", "Return to the body lay. Leave the specified slit open when sewing.", "Cut the ankle hem." };
        private static readonly string[] KaftanMeasurements = { "Neck", "Shoulder", "Chest", "Hip", "Full length", "Sleeve length", "Round sleeve", "Side slit", "Neck placket", "Wrist" };
        private const string KaftanPieces = "Pieces: front and back on the fold, plus two mirrored sleeves.";
        private const string KaftanFitCheck = "I have reviewed placket, slit and sleeve fit";

        private static readonly GarmentDefinition[] Garments =
        {
            new GarmentDefinition
            {
                Name = "Buba",
                Steps = new[] { "Fold", "Measure", "Neckline", "Shoulder", "Sleeve", "Side seam", "Hem" },
                Instructions = new[]
                {
                    "Fold the front and back separately. Align each fold with its guide.",
                    "Check the two green guides for the overall cut width and length. Do not cut these guides.",
                    "Cut the front and back necklines separately.",
                    "Cut both shoulder seams along the solid guides.",
                    "Cut the sleeve outline; prepare two mirrored sleeves.",
                    "Cut both armholes and side seams.",
                    "Cut both hems along the solid guides."
                },
                Measurements = new[] { "Neck", "Shoulder", "Chest", "Top length", "Sleeve length", "Round sleeve", "Hip" },
                Defaults = new[] { 40, 46, 100, 70, 25, 36, 104 },
                Minimums = new[] { 28, 30, 70, 45, 10, 22, 70 },
                Maximums = new[] { 60, 64, 150, 76, 60, 56, 150 },
                Cut = v => BubaRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6]),
                Pieces = "Pieces: front, back and two mirrored sleeves."
            },
            new GarmentDefinition
            {
                Name = "Wrap skirt",
                Steps = new[] { "Fold", "Measure", "Waistband", "Waist and side edges", "Hem" },
                Instructions = new[]
                {
                    "Align the fabric fold to the guide; the layout may be turned to fit.",
                    "Check the two green dimension guides. Do not cut them.",
                    "Cut the waistband along the solid outline, leaving the fold intact.",
                    "Cut the waist and side edges. Leave the folded edge intact.",
                    "Cut the skirt hem along the solid guide."
                },
                Measurements = new[] { "Waist", "Hip", "Skirt length", "Waistband width" },
                Defaults = new[] { 72, 100, 100, 5 },
                Minimums = new[] { 50, 70, 50, 3 },
                Maximums = new[] { 120, 150, 120, 10 },
                Cut = v => WrapSkirtRecipe.Cut(v[0], v[1], v[2], v[3]),
                Pieces = "Pieces: skirt body and waistband."
            },
            new GarmentDefinition
            {
                Name = "Palazzo trousers",
                Steps = new[] { "Prepare fabric", "Check layout", "Front leg", "Back leg", "Waistband" },
                Instructions = new[]
                {
                    "Prepare separate lays for the front legs, back legs and waistband.",
                    "Check the maximum footprint. Each piece is shown separately.",
                    "Front leg: prepare two mirrored pieces. Keep the grain along the leg.",
                    "Back leg: prepare two mirrored pieces on a separate lay.",
                    "Waistband: cut one piece with the 3 cm closure overlap included in the draft."
                },
                Measurements = new[] { "Waist", "Hip", "Rise", "Outseam", "Hem circumference" },
                Defaults = new[] { 70, 98, 27, 104, 80 },
                Minimums = new[] { 56, 76, 20, 70, 50 },
                Maximums = new[] { 130, 150, 36, 115, 120 },
                Cut = v => PalazzoRecipe.Cut(v[0], v[1], v[2], v[3], v[4]),
                SeparateLays = true,
                Pieces = "Pieces: two fronts, two backs and one waistband."
            },
            new GarmentDefinition
            {
                Name = "Joggers",
                Steps = new[] { "Prepare fabric", "Check layout", "Front leg", "Back leg", "Elastic waistband", "Ankle cuff" },
                Instructions = new[]
                {
                    "Prepare separate lays for legs, waistband and cuffs.",
                    "Check the maximum footprint. Each piece is shown separately.",
                    "Prepare two mirrored front legs.", "Prepare two mirrored back legs.",
                    "Prepare one elastic casing. Check that the opening clears the hips.",
                    "Prepare two cuffs and verify stretch before cutting."
                },
                Measurements = new[] { "Waist", "Hip", "Rise", "Outseam", "Ankle", "Elastic width", "Cuff height" },
                Defaults = new[] { 80, 100, 28, 100, 24, 4, 7 },
                Minimums = new[] { 56, 76, 20, 70, 18, 3, 4 },
                Maximums = new[] { 130, 150, 36, 115, 36, 7, 12 },
                Cut = v => JoggersRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6]),
                SeparateLays = true,
                FitCheck = "I have checked cuff stretch",
                Pieces = "Pieces: two fronts, two backs, waistband and two cuffs."
            },
            new GarmentDefinition
            {
                Name = "A-line dress",
                Steps = new[] { "Fold", "Measure", "Neckline", "Shoulder", "Armhole", "Side seam", "Hem" },
                Instructions = new[]
                {
                    "Align the fold with the guide. Check the grain before placing each piece.",
                    "Check the layout dimensions. Do not cut the measurement guides.",
                    "Follow the neckline curve.", "Follow the shoulder edge.",
                    "Follow the armhole curve.", "Follow the flared side seam.", "Follow the curved hem."
                },
                Measurements = new[] { "Neck", "Shoulder", "Bust", "Hip", "Dress length", "Hem flare per side" },
                Defaults = new[] { 36, 38, 90, 98, 100, 12 },
                Minimums = new[] { 28, 30, 70, 70, 70, 4 },
                Maximums = new[] { 50, 50, 140, 150, 150, 30 },
                Cut = v => ALineDressRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5]),
                Pieces = "Pieces: front and back, each on the fold. Check neckline and fit before cutting real fabric."
            },
            new GarmentDefinition
            {
                Name = "Sheath dress",
                Steps = new[] { "Fold", "Measure", "Neckline", "Shoulder", "Armhole", "Mark waist dart", "Side seam", "Hem" },
                Instructions = new[] { "Align each piece on the fold.", "Check the layout dimensions. Do not cut the guides.",
                    "Follow the neckline curve.", "Follow the shoulder edge.", "Follow the armhole curve.",
                    "Transfer the dashed waist dart to the fabric. Do not cut the dart.", "Follow the shaped side seam.", "Follow the hem guide." },
                Measurements = new[] { "Neck", "Shoulder", "Bust", "Waist", "Hip", "Dress length", "Nape to waist" },
                Defaults = new[] { 36, 38, 90, 72, 98, 95, 40 },
                Minimums = new[] { 28, 30, 70, 50, 70, 70, 32 },
                Maximums = new[] { 50, 50, 140, 120, 150, 150, 50 },
                Cut = v => SheathDressRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6]),
                Pieces = "Pieces: front and back on the fold, with waist darts marked. Check fit and closure on a toile."
            },
            new GarmentDefinition
            {
                Name = "Wrap dress",
                Steps = new[] { "Fold", "Measure", "Back", "Wrap front", "Sleeve", "Tie belt" },
                Instructions = new[] { "Align the back piece on the fold.", "Check the maximum footprint across separate lays.",
                    "Cut one back on the fold.", "Cut two mirrored wrap fronts.", "Cut two mirrored sleeves.", "Cut two tie belts." },
                Measurements = new[] { "Neck", "Shoulder", "Bust", "Waist", "Hip", "Dress length", "Nape to waist", "Sleeve length", "Round sleeve" },
                Defaults = new[] { 36, 38, 90, 72, 98, 105, 40, 25, 30 },
                Minimums = new[] { 28, 30, 70, 50, 70, 70, 32, 10, 22 },
                Maximums = new[] { 50, 50, 140, 120, 150, 150, 50, 60, 46 },
                Cut = v => WrapDressRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8]),
                SeparateLays = true,
                FitCheck = "I have reviewed fit and coverage",
                Pieces = "Pieces: one back, two fronts, two sleeves and two ties."
            },
            new GarmentDefinition
            {
                Name = "Maxi gown",
                Steps = new[] { "Fold", "Measure", "Bodice neckline", "Shoulder", "Armhole", "Bodice side and waist", "Skirt waist", "Skirt side", "Skirt hem" },
                Instructions = new[] { "Align the bodice on the fold.", "Check the maximum footprint across both lays.",
                    "Cut the bodice neckline.", "Cut the shoulder.", "Cut the armhole.", "Cut the bodice side and waist.",
                    "Reposition fresh folded fabric for the skirt and cut the waist curve.", "Cut the skirt side.", "Cut the curved skirt hem." },
                Measurements = new[] { "Neck", "Shoulder", "Bust", "Waist", "Bodice length", "Skirt length", "Hem sweep" },
                Defaults = new[] { 36, 38, 90, 70, 40, 110, 280 },
                Minimums = new[] { 28, 30, 70, 50, 32, 80, 160 },
                Maximums = new[] { 50, 50, 140, 120, 50, 130, 500 },
                Cut = v => MaxiGownRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6]),
                Validate = v => v[4] <= v[2] / 5.0 + 3.5 ? "Bodice length must extend below the armhole. Increase the bodice length." : null,
                SeparateLays = true,
                FitCheck = "I have reviewed bodice fit and closure",
                Pieces = "Pieces: bodice front and back, and skirt front and back."
            },
            new GarmentDefinition
            {
                Name = "Bubu gown",
                Steps = new[] { "Fold", "Measure", "Round neck", "Shoulder and sleeve", "Sleeve opening", "Underarm and side", "Hem" },
                Instructions = new[] { "Align each piece on the fold.", "Check the layout dimensions and grain.",
                    "Cut the round neckline.", "Cut the shoulder and integrated sleeve top.", "Cut the sleeve end; leave it open when sewing.",
                    "Cut the curved underarm and side edge.", "Cut the ankle hem." },
                Measurements = new[] { "Neck", "Shoulder", "Bust", "Hip", "Full length", "Sleeve length", "Sleeve opening" },
                Defaults = new[] { 38, 40, 100, 110, 140, 45, 50 },
                Minimums = new[] { 28, 30, 76, 80, 100, 25, 30 },
                Maximums = new[] { 54, 56, 150, 160, 165, 65, 80 },
                Cut = v => BubuGownRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6]),
                Pieces = "Pieces: front and back on the fold with integrated batwing sleeves."
            },
            new GarmentDefinition
            {
                Name = "Short-sleeve kaftan",
                Steps = KaftanSteps, Instructions = KaftanInstructions,
                Measurements = KaftanMeasurements.Take(9).ToArray(),
                Defaults = new[] { 40, 46, 104, 108, 140, 25, 36, 30, 22 },
                Minimums = new[] { 28, 30, 70, 70, 100, 12, 22, 10, 10 },
                Maximums = new[] { 60, 64, 160, 160, 165, 40, 56, 50, 35 },
                Cut = v => KaftanRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], null),
                SeparateLays = true, FoldWithPlacket = true, FitCheck = KaftanFitCheck, Pieces = KaftanPieces
            },
            new GarmentDefinition
            {
                Name = "Long-sleeve kaftan",
                Steps = KaftanSteps, Instructions = KaftanInstructions,
                Measurements = KaftanMeasurements,
                Defaults = new[] { 40, 46, 104, 108, 140, 58, 36, 30, 22, 28 },
                Minimums = new[] { 28, 30, 70, 70, 100, 40, 22, 10, 10, 16 },
                Maximums = new[] { 60, 64, 160, 160, 165, 75, 56, 50, 35, 40 },
                Cut = v => KaftanRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9]),
                SeparateLays = true, FoldWithPlacket = true, FitCheck = KaftanFitCheck, Pieces = KaftanPieces
            }
        };

        private static readonly string[] HiddenReferenceStyles =
        {
            "Palazzo (ladies)", "Joggers", "A-line dress", "Sheath dress", "Wrap dress",
            "Maxi / ball gown", "Bubu gown", "Kaftan long sleeve", "Kaftan short sleeve"
        };

        [SerializeField] private Transform patternGuides;
        private ReferenceStylePreview[] referenceStyles;
        private ReferenceStylePreview referenceStyle;
        private string[] referenceSteps;
        private GarmentDefinition garment = Garments[0];
        private int step = SelectGarment;
        private Material lineMaterial;
        private Material stitchMaterial;
        private Vector2 scroll;
        private Camera workspaceCamera;
        private int visibleStep = int.MinValue;
        private const int SelectGarment = -2;
        private const int EnterMeasurements = -1;
        private const int ReviewPattern = -3;
        private string[] measurements;
        private string measurementError;
        private string dimensions;
        private string fitWarning;
        private bool fitReviewed;
        private GameObject cuttingPanel;
        private GameObject setupPanel;

        private bool SeparateLays => garment.SeparateLays;
        private string GarmentName => referenceStyle?.name ?? garment.Name;
        private string[] Steps => referenceStyle != null ? referenceSteps : garment.Steps;

        public enum SetupStage { None, Garments, Measurements, Review }

        // ---- Cutting guide ----
        public bool IsGuideVisible => step >= 0;
        public bool CanAdvance => step >= 0 && step < Steps.Length;
        public string GuideTitle => !IsGuideVisible ? string.Empty :
            CanAdvance ? $"{GarmentName}  /  {step + 1} of {Steps.Length}  /  {Steps[step]}" : $"{GarmentName} guide complete";
        public string GuideInstruction => !IsGuideVisible ? string.Empty : CanAdvance
            ? (referenceStyle != null ? "Draft preview only. " + referenceStyle.steps[step].label : garment.Instructions[step])
            : (referenceStyle == null ? garment.Pieces : $"{Steps.Length} of {Steps.Length} steps reviewed");

        public void NextGuideStep()
        {
            if (CanAdvance) step++;
        }

        public void PreviousGuideStep()
        {
            if (IsGuideVisible) step = step == 0 ? ReviewPattern : step - 1;
        }

        // ---- Setup (garment choice, measurements, review) ----
        public SetupStage Stage => step == SelectGarment ? SetupStage.Garments : step == EnterMeasurements ? SetupStage.Measurements
            : step == ReviewPattern ? SetupStage.Review : SetupStage.None;
        /// <summary>Changes whenever the setup panel's layout (not just its values) must be rebuilt.</summary>
        public string SetupKey => $"{Stage}|{GarmentName}|{measurements?.Length}|{fitWarning != null}|{referenceStyle != null}";
        public string Garment => GarmentName;
        public int GarmentCount => Garments.Length;
        public string GarmentLabel(int index) => Garments[index].Name;
        public int ReferenceStyleCount => referenceStyles?.Length ?? 0;
        public string ReferenceStyleLabel(int index) => referenceStyles[index].name;
        public void ChooseGarment(int index) => ChooseGarment(Garments[index]);
        public void OpenReferenceStyle(int index) => OpenReferenceStyle(referenceStyles[index]);
        public void ShowGarments() => step = SelectGarment;

        public int MeasurementCount => measurements.Length;
        public string MeasurementName(int index) => garment.Measurements[index];
        public string MeasurementValue(int index) => measurements[index];
        public string MeasurementError => measurementError;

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
            if (Stage == SetupStage.Review && CanStartGuide) step = 0;
        }

        public void EditMeasurements()
        {
            if (referenceStyle == null) step = EnterMeasurements;
        }

        // Desktop fallback; the headset uses WorkspaceSetupPanel.
        private void OnGUI()
        {
            var panel = new Rect(12, 12, PanelWidth - 24, Mathf.Max(100, Screen.height - 24));
            GUILayout.BeginArea(panel, GUI.skin.box);
            GUILayout.Label("CHALKLESS  /  WORKSPACE");
            switch (Stage)
            {
                case SetupStage.Garments:
                    GUILayout.Label("Choose a Garment");
                    scroll = GUILayout.BeginScrollView(scroll);
                    for (int index = 0; index < GarmentCount; index++)
                        if (GUILayout.Button(GarmentLabel(index) + "  |  Enter measurements", GUILayout.Height(38))) ChooseGarment(index);
                    for (int index = 0; index < ReferenceStyleCount; index++)
                        if (GUILayout.Button(ReferenceStyleLabel(index) + "  |  Sample preview", GUILayout.Height(30))) OpenReferenceStyle(index);
                    GUILayout.EndScrollView();
                    break;
                case SetupStage.Measurements:
                    GUILayout.Label(GarmentName + " / Measurements in cm");
                    scroll = GUILayout.BeginScrollView(scroll);
                    for (int index = 0; index < measurements.Length; index++)
                    {
                        GUILayout.BeginHorizontal();
                        GUILayout.Label(MeasurementName(index));
                        measurements[index] = GUILayout.TextField(measurements[index], 3, GUILayout.Width(48));
                        GUILayout.EndHorizontal();
                    }
                    if (!string.IsNullOrEmpty(measurementError)) GUILayout.Label(measurementError);
                    if (GUILayout.Button("Reset defaults")) ResetMeasurements();
                    if (GUILayout.Button("Preview pattern")) PreviewPattern();
                    if (GUILayout.Button("Back to garments")) ShowGarments();
                    GUILayout.EndScrollView();
                    break;
                case SetupStage.Review:
                    GUILayout.Label("Review " + GarmentName + " layout");
                    GUILayout.Label(dimensions, GUI.skin.box);
                    GUILayout.Label(LayNote, GUI.skin.box);
                    if (!string.IsNullOrEmpty(fitWarning))
                    {
                        GUILayout.Label(fitWarning, GUI.skin.box);
                        fitReviewed = GUILayout.Toggle(fitReviewed, FitCheckLabel);
                    }
                    bool wasEnabled = GUI.enabled;
                    GUI.enabled = wasEnabled && CanStartGuide;
                    if (GUILayout.Button(IsReferencePreview ? "Review sample steps" : "Start cutting guide")) StartGuide();
                    GUI.enabled = wasEnabled;
                    if (!IsReferencePreview && GUILayout.Button("Edit measurements")) EditMeasurements();
                    if (IsReferencePreview && GUILayout.Button("Back to garments")) ShowGarments();
                    break;
                default:
                    GUILayout.Label(GuideTitle);
                    if (CanAdvance) GUILayout.Label(new string('●', step + 1) + new string('○', Steps.Length - step - 1));
                    GUILayout.Label(GuideInstruction, GUI.skin.box);
                    if (step == 1 || !CanAdvance) GUILayout.Label(dimensions);
                    if (GUILayout.Button("Back")) PreviousGuideStep();
                    if (CanAdvance && GUILayout.Button("Next")) NextGuideStep();
                    if (GUILayout.Button("Choose another garment")) ShowGarments();
                    break;
            }
            GUILayout.EndArea();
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
            if (rig != null && UnityEngine.XR.XRSettings.isDeviceActive)
            {
                if (desktop != null) desktop.gameObject.SetActive(false);
                workspaceCamera = null;
                panelCamera = rig.Camera;
            }
            else
            {
                if (rig != null) rig.gameObject.SetActive(false);
                workspaceCamera = desktop != null ? desktop : Camera.main;
                panelCamera = workspaceCamera;
            }
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
            stitchMaterial = new Material(lineMaterial) { mainTexture = CreateDashTexture() };
            ResetMeasurements();
            referenceStyles = ReferenceStylePreview.Load().Where(style => !HiddenReferenceStyles.Contains(style.name)).ToArray();
            cuttingPanel = CuttingGuidePanel.Create(this, patternGuides.parent, panelCamera);
            setupPanel = WorkspaceSetupPanel.Create(this, patternGuides.parent, panelCamera);
            gameObject.AddComponent<CuttingGuideControllerInput>().Bind(this);
        }

        private float PanelWidth => Mathf.Clamp(Screen.width * 0.32f, 160, 340);

        private void OnDestroy()
        {
            if (cuttingPanel != null) Destroy(cuttingPanel);
            if (setupPanel != null) Destroy(setupPanel);
            if (lineMaterial != null) Destroy(lineMaterial);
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
                workspaceCamera.rect = new Rect(split, 0, 1 - split, 1);
                float aspect = workspaceCamera.pixelWidth / (float)Mathf.Max(1, workspaceCamera.pixelHeight);
                workspaceCamera.orthographicSize = Mathf.Max(0.69f, 1.03f / Mathf.Max(0.01f, aspect));
            }
            if (visibleStep == step) return;
            visibleStep = step;
            bool measured = referenceStyle == null;
            for (int index = 0; index < patternGuides.childCount; index++)
            {
                var group = patternGuides.GetChild(index);
                group.gameObject.SetActive(referenceStyle != null || SeparateLays
                    ? index == step || (SeparateLays && measured && step == ReviewPattern && index == 2) || (garment.FoldWithPlacket && measured && index == 0 && step == 3)
                    : index == 1 ? step == 1 : step >= 0 || step == ReviewPattern);
                foreach (Transform path in group)
                {
                    var line = path.GetComponent<LineRenderer>();
                    bool stitch = path.name == "Stitch";
                    line.enabled = !stitch || index == step;
                    line.startColor = line.endColor = index == step ? (stitch ? Color.white : new Color(0.30f, 1f, 0.65f))
                        : index < step ? Color.gray : new Color(0.34f, 0.55f, 0.58f);
                }
            }
        }

        private void ChooseGarment(GarmentDefinition definition)
        {
            referenceStyle = null;
            if (garment != definition || measurements == null)
            {
                garment = definition;
                ResetMeasurements();
            }
            scroll = Vector2.zero;
            step = EnterMeasurements;
        }

        private void ResetMeasurements()
        {
            measurements = Array.ConvertAll(garment.Defaults, value => value.ToString());
            measurementError = null;
        }

        private bool BuildMeasuredPattern()
        {
            var values = new int[measurements.Length];
            for (int index = 0; index < values.Length; index++)
            {
                if (int.TryParse(measurements[index], out values[index]) &&
                    values[index] >= garment.Minimums[index] && values[index] <= garment.Maximums[index]) continue;
                measurementError = $"{garment.Measurements[index]} must be {garment.Minimums[index]}–{garment.Maximums[index]} cm.";
                return false;
            }
            measurementError = garment.Validate(values);
            if (measurementError != null) return false;
            var (widthCm, lengthCm, cutSteps, stitchSteps, warning) = garment.Cut(values);
            dimensions = $"Cut layout: {widthCm:0.#} × {lengthCm:0.#} cm";
            if (widthCm > 150 || lengthCm > 80)
            {
                measurementError = dimensions + ". This exceeds the 150 × 80 cm stand-in fabric.";
                return false;
            }
            fitWarning = warning;
            fitReviewed = false;
            ClearGuideObjects();
            for (int index = 0; index < Steps.Length; index++)
            {
                var group = new GameObject(Steps[index]).transform;
                group.SetParent(patternGuides, false);
                foreach (var path in cutSteps[index]) AddPath(group, path, false, widthCm, lengthCm);
                foreach (var path in stitchSteps[index]) AddPath(group, path, true, widthCm, lengthCm);
                if (index == 1) AddLayoutDimensions(group, widthCm, lengthCm);
            }
            return true;
        }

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
            Vector3 Position((double X, double Y) point) =>
                new Vector3((float)(point.X - width / 2) * 0.01f, stitch ? 0.005f : 0.004f, (float)(length / 2 - point.Y) * 0.01f);
            var line = CreateLine(parent, stitch);
            line.positionCount = points.Length;
            for (int index = 0; index < points.Length; index++) line.SetPosition(index, Position(points[index]));
        }

        // One dash period (12 mm on, 10 mm off) across DashPixels texels, tiled along the line.
        private const float StitchWidth = 0.002f;
        private const float DashPeriod = 0.022f;
        private const int DashPixels = 22;
        private const int DashOnPixels = 12;

        private static Texture2D CreateDashTexture()
        {
            var texture = new Texture2D(DashPixels, 1, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Point
            };
            for (int x = 0; x < DashPixels; x++) texture.SetPixel(x, 0, x < DashOnPixels ? Color.white : Color.clear);
            texture.Apply();
            return texture;
        }

        private LineRenderer CreateLine(Transform parent, bool stitch)
        {
            var path = new GameObject(stitch ? "Stitch" : "Cut");
            path.transform.SetParent(parent, false);
            var line = path.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.widthMultiplier = stitch ? StitchWidth : 0.004f;
            line.sharedMaterial = stitch ? stitchMaterial : lineMaterial;
            if (stitch)
            {
                line.textureMode = LineTextureMode.Tile;
                line.textureScale = new Vector2(StitchWidth / DashPeriod, 1);
            }
            line.shadowCastingMode = ShadowCastingMode.Off;
            return line;
        }
    }
}

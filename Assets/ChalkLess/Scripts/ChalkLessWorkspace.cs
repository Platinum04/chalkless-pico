using System.Linq;
using ChalkLess.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChalkLess
{
    public sealed class ChalkLessWorkspace : MonoBehaviour
    {
        [SerializeField] private Transform patternGuides;
        private ReferenceStylePreview[] referenceStyles;
        private ReferenceStylePreview referenceStyle;
        private string[] referenceSteps;
        private static readonly string[] BubaSteps = { "Fold", "Measure", "Neckline", "Shoulder", "Sleeve", "Side seam", "Hem" };
        private static readonly string[] SkirtSteps = { "Fold", "Measure", "Waistband", "Waist and side edges", "Hem" };
        private static readonly string[] SkirtInstructions =
        {
            "Align the fabric fold to the guide; the layout may be turned to fit.",
            "Check the two green dimension guides. Do not cut them.",
            "Cut the waistband along the solid outline, leaving the fold intact.",
            "Cut the waist and side edges. Leave the folded edge intact.",
            "Cut the skirt hem along the solid guide."
        };
        private bool wrapSkirt;
        private bool palazzo;
        private bool joggers;
        private bool SeparateLays => palazzo || joggers;
        private static readonly string[] JoggerSteps = { "Prepare fabric", "Check layout", "Front leg", "Back leg", "Elastic waistband", "Ankle cuff" };
        private static readonly string[] JoggerInstructions =
        {
            "Prepare separate lays for legs, waistband and cuffs.",
            "Check the maximum footprint. Each piece is shown separately.",
            "Prepare two mirrored front legs.", "Prepare two mirrored back legs.",
            "Prepare one elastic casing. Check that the opening clears the hips.",
            "Prepare two cuffs and verify stretch before cutting."
        };
        private static readonly string[] PalazzoSteps = { "Prepare fabric", "Check layout", "Front leg", "Back leg", "Waistband" };
        private static readonly string[] PalazzoInstructions =
        {
            "Prepare separate lays for the front legs, back legs and waistband.",
            "Check the maximum footprint. Each piece is shown separately.",
            "Front leg: prepare two mirrored pieces. Keep the grain along the leg.",
            "Back leg: prepare two mirrored pieces on a separate lay.",
            "Waistband: cut one piece with the 3 cm closure overlap included in the draft."
        };
        private string Garment => referenceStyle?.name ?? (joggers ? "Joggers" : palazzo ? "Palazzo trousers" : wrapSkirt ? "Wrap skirt" : "Buba");
        private string[] Steps => referenceStyle != null ? referenceSteps : joggers ? JoggerSteps : palazzo ? PalazzoSteps : wrapSkirt ? SkirtSteps : BubaSteps;
        private int step = SelectGarment;
        private Material lineMaterial;
        private Vector2 scroll;
        private Camera workspaceCamera;
        private int visibleStep = int.MinValue;
        private const int SelectGarment = -2;
        private const int EnterMeasurements = -1;
        private const int ReviewPattern = -3;
        private static readonly string[] Instructions =
        {
            "Fold the front and back separately. Align each fold with its guide.",
            "Check the two green guides for the overall cut width and length. Do not cut these guides.",
            "Cut the front and back necklines separately.",
            "Cut both shoulder seams along the solid guides.",
            "Cut the sleeve outline; prepare two mirrored sleeves.",
            "Cut both armholes and side seams.",
            "Cut both hems along the solid guides."
        };
        private static readonly string[] BubaMeasurements = { "Neck", "Shoulder", "Chest", "Top length", "Sleeve length", "Round sleeve", "Hip" };
        private static readonly string[] SkirtMeasurements = { "Waist", "Hip", "Skirt length", "Waistband width" };
        private static readonly int[] BubaDefaults = { 40, 46, 100, 70, 25, 36, 104 };
        private static readonly int[] SkirtDefaults = { 72, 100, 100, 5 };
        private static readonly int[] BubaMinimums = { 28, 30, 70, 45, 10, 22, 70 };
        private static readonly int[] SkirtMinimums = { 50, 70, 50, 3 };
        private static readonly int[] BubaMaximums = { 60, 64, 150, 76, 60, 56, 150 };
        private static readonly int[] SkirtMaximums = { 120, 150, 120, 10 };
        private static readonly string[] PalazzoMeasurements = { "Waist", "Hip", "Rise", "Outseam", "Hem circumference" };
        private static readonly int[] PalazzoDefaults = { 70, 98, 27, 104, 80 };
        private static readonly int[] PalazzoMinimums = { 56, 76, 20, 70, 50 };
        private static readonly int[] PalazzoMaximums = { 130, 150, 36, 115, 120 };
        private static readonly string[] JoggerMeasurements = { "Waist", "Hip", "Rise", "Outseam", "Ankle", "Elastic width", "Cuff height" };
        private static readonly int[] JoggerDefaults = { 80, 100, 28, 100, 24, 4, 7 };
        private static readonly int[] JoggerMinimums = { 56, 76, 20, 70, 18, 3, 4 };
        private static readonly int[] JoggerMaximums = { 130, 150, 36, 115, 36, 7, 12 };
        private string[] MeasurementNames => joggers ? JoggerMeasurements : palazzo ? PalazzoMeasurements : wrapSkirt ? SkirtMeasurements : BubaMeasurements;
        private string[] measurements;
        private string measurementError;
        private string dimensions;
        private string fitWarning;
        private bool fitReviewed;
        private GameObject cuttingPanel;

        public bool IsGuideVisible => step >= 0;
        public bool CanAdvance => step >= 0 && step < Steps.Length;
        public string GuideTitle => !IsGuideVisible ? string.Empty :
            CanAdvance ? $"{Garment}  /  {step + 1} of {Steps.Length}  /  {Steps[step]}" : $"{Garment} guide complete";
        public string GuideInstruction => !CanAdvance ? string.Empty : referenceStyle != null
            ? "Draft preview only. " + referenceStyle.steps[step].label
            : (joggers ? JoggerInstructions : palazzo ? PalazzoInstructions : wrapSkirt ? SkirtInstructions : Instructions)[step];

        public void NextGuideStep()
        {
            if (CanAdvance) step++;
        }

        public void PreviousGuideStep()
        {
            if (IsGuideVisible) step = step == 0 ? ReviewPattern : step - 1;
        }

        private void OnGUI()
        {
            var panel = new Rect(12, 12, PanelWidth - 24, Mathf.Max(100, Screen.height - 24));
            GUILayout.BeginArea(panel, GUI.skin.box);
            GUILayout.Label("CHALKLESS  /  WORKSPACE");
            if (step == SelectGarment)
            {
                GUILayout.Label("Choose a Garment");
                scroll = GUILayout.BeginScrollView(scroll);
                if (GUILayout.Button("Buba  |  Enter measurements", GUILayout.Height(38))) ChooseGarment(false);
                if (GUILayout.Button("Wrap skirt  |  Enter measurements", GUILayout.Height(38))) ChooseGarment(true);
                if (GUILayout.Button("Palazzo trousers  |  Enter measurements", GUILayout.Height(38))) ChooseGarment(false, true);
                if (GUILayout.Button("Joggers  |  Enter measurements", GUILayout.Height(38))) ChooseGarment(false, false, true);
                foreach (var style in referenceStyles)
                    if (GUILayout.Button(style.name + "  |  Sample preview", GUILayout.Height(30))) OpenReferenceStyle(style);
                GUILayout.EndScrollView();
            }
            else if (step == EnterMeasurements)
            {
                GUILayout.Label(Garment + " / Measurements in cm");
                scroll = GUILayout.BeginScrollView(scroll);
                for (int index = 0; index < measurements.Length; index++)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(MeasurementNames[index]);
                    measurements[index] = GUILayout.TextField(measurements[index], 3, GUILayout.Width(48));
                    GUILayout.EndHorizontal();
                }
                if (!string.IsNullOrEmpty(measurementError)) GUILayout.Label(measurementError);
                if (GUILayout.Button("Reset defaults")) ResetMeasurements();
                if (GUILayout.Button("Preview pattern") && BuildMeasuredPattern()) step = ReviewPattern;
                if (GUILayout.Button("Back to garments")) step = SelectGarment;
                GUILayout.EndScrollView();
            }
            else if (step == ReviewPattern)
            {
                GUILayout.Label("Review " + Garment + " layout");
                GUILayout.Label(dimensions, GUI.skin.box);
                GUILayout.Label(referenceStyle != null
                    ? "Fixed sample measurements. Outlines are scaled for viewing, not cutting; allowances are not shown."
                    : SeparateLays ? "Separate lays. Check each piece and its grain before cutting."
                    : "Verify the folds, fit and alignment before cutting.", GUI.skin.box);
                if (!string.IsNullOrEmpty(fitWarning))
                {
                    GUILayout.Label(fitWarning, GUI.skin.box);
                    fitReviewed = GUILayout.Toggle(fitReviewed, joggers ? "I have checked cuff stretch" : "I have checked the sleeve fit");
                }
                bool wasEnabled = GUI.enabled;
                GUI.enabled = wasEnabled && (string.IsNullOrEmpty(fitWarning) || fitReviewed);
                if (GUILayout.Button(referenceStyle != null ? "Review sample steps" : "Start cutting guide")) step = 0;
                GUI.enabled = wasEnabled;
                if (referenceStyle == null && GUILayout.Button("Edit measurements")) step = EnterMeasurements;
                if (referenceStyle != null && GUILayout.Button("Back to garments")) step = SelectGarment;
            }
            else
            {
                GUILayout.Label(GuideTitle);
                if (step < Steps.Length)
                {
                    GUILayout.Label(new string('●', step + 1) + new string('○', Steps.Length - step - 1));
                    GUILayout.Label(GuideInstruction, GUI.skin.box);
                    if (step == 1) GUILayout.Label(dimensions);
                }
                else
                {
                    GUILayout.Label($"{Steps.Length} of {Steps.Length} steps reviewed");
                    if (referenceStyle == null)
                        GUILayout.Label(joggers ? "Pieces: two fronts, two backs, waistband and two cuffs."
                            : palazzo ? "Pieces: two fronts, two backs and one waistband."
                            : wrapSkirt ? "Pieces: skirt body and waistband." : "Pieces: front, back and two mirrored sleeves.", GUI.skin.box);
                    GUILayout.Label(dimensions);
                }
                if (GUILayout.Button("Back")) PreviousGuideStep();
                if (CanAdvance && GUILayout.Button("Next")) NextGuideStep();
                if (GUILayout.Button("Choose another garment")) step = SelectGarment;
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
            workspaceCamera = Camera.main;
            lineMaterial = new Material(Shader.Find("Sprites/Default"));
            ResetMeasurements();
            referenceStyles = ReferenceStylePreview.Load().Where(style => style.name != "Palazzo (ladies)" && style.name != "Joggers").ToArray();
            cuttingPanel = CuttingGuidePanel.Create(this, patternGuides.parent, workspaceCamera);
            gameObject.AddComponent<CuttingGuideControllerInput>().Bind(this);
        }

        private float PanelWidth => Mathf.Clamp(Screen.width * 0.32f, 160, 340);

        private void OnDestroy()
        {
            if (cuttingPanel != null) Destroy(cuttingPanel);
            if (lineMaterial != null) Destroy(lineMaterial);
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
            for (int index = 0; index < patternGuides.childCount; index++)
            {
                var group = patternGuides.GetChild(index);
                group.gameObject.SetActive(referenceStyle != null || SeparateLays ? index == step || (SeparateLays && referenceStyle == null && step == ReviewPattern && index == 2) :
                    index == 1 ? step == 1 : step >= 0 || step == ReviewPattern);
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

        private void ChooseGarment(bool skirt, bool trousers = false, bool jogging = false)
        {
            referenceStyle = null;
            if (wrapSkirt != skirt || palazzo != trousers || joggers != jogging || measurements == null)
            {
                wrapSkirt = skirt;
                palazzo = trousers;
                joggers = jogging;
                ResetMeasurements();
            }
            scroll = Vector2.zero;
            step = EnterMeasurements;
        }

        private void ResetMeasurements()
        {
            measurements = System.Array.ConvertAll(joggers ? JoggerDefaults : palazzo ? PalazzoDefaults : wrapSkirt ? SkirtDefaults : BubaDefaults, value => value.ToString());
            measurementError = null;
        }

        private bool BuildMeasuredPattern()
        {
            var values = new int[measurements.Length];
            var minimums = joggers ? JoggerMinimums : palazzo ? PalazzoMinimums : wrapSkirt ? SkirtMinimums : BubaMinimums;
            var maximums = joggers ? JoggerMaximums : palazzo ? PalazzoMaximums : wrapSkirt ? SkirtMaximums : BubaMaximums;
            for (int index = 0; index < values.Length; index++)
            {
                if (int.TryParse(measurements[index], out values[index]) &&
                    values[index] >= minimums[index] && values[index] <= maximums[index]) continue;
                measurementError = $"{MeasurementNames[index]} must be {minimums[index]}–{maximums[index]} cm.";
                return false;
            }
            var draft = joggers ? JoggersRecipe.Cut(values[0], values[1], values[2], values[3], values[4], values[5], values[6])
                : palazzo ? PalazzoRecipe.Cut(values[0], values[1], values[2], values[3], values[4]) : wrapSkirt
                ? WrapSkirtRecipe.Cut(values[0], values[1], values[2], values[3])
                : BubaRecipe.Cut(values[0], values[1], values[2], values[3], values[4], values[5], values[6]);
            dimensions = $"Cut layout: {draft.WidthCm:0.#} × {draft.LengthCm:0.#} cm";
            if (draft.WidthCm > 150 || draft.LengthCm > 80)
            {
                measurementError = dimensions + ". This exceeds the 150 × 80 cm stand-in fabric.";
                return false;
            }
            measurementError = null;
            fitWarning = draft.FitWarning;
            fitReviewed = false;
            ClearGuideObjects();
            for (int index = 0; index < Steps.Length; index++)
            {
                var group = new GameObject(Steps[index]).transform;
                group.SetParent(patternGuides, false);
                foreach (var path in draft.CutSteps[index]) AddPath(group, path, false, draft.WidthCm, draft.LengthCm);
                foreach (var path in draft.StitchSteps[index]) AddPath(group, path, true, draft.WidthCm, draft.LengthCm);
                if (index == 1) AddLayoutDimensions(group, draft.WidthCm, draft.LengthCm);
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
            if (!stitch)
            {
                var line = CreateLine(parent, false);
                line.positionCount = points.Length;
                for (int index = 0; index < points.Length; index++) line.SetPosition(index, Position(points[index]));
                return;
            }
            for (int index = 1; index < points.Length; index++)
            {
                var start = Position(points[index - 1]);
                var end = Position(points[index]);
                float distance = Vector3.Distance(start, end);
                for (float offset = 0; offset < distance; offset += 0.022f)
                {
                    var line = CreateLine(parent, true);
                    line.positionCount = 2;
                    line.SetPosition(0, Vector3.Lerp(start, end, offset / distance));
                    line.SetPosition(1, Vector3.Lerp(start, end, Mathf.Min(1, (offset + 0.012f) / distance)));
                }
            }
        }

        private LineRenderer CreateLine(Transform parent, bool stitch)
        {
            var path = new GameObject(stitch ? "Stitch" : "Cut");
            path.transform.SetParent(parent, false);
            var line = path.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.widthMultiplier = stitch ? 0.002f : 0.004f;
            line.sharedMaterial = lineMaterial;
            line.shadowCastingMode = ShadowCastingMode.Off;
            return line;
        }
    }
}

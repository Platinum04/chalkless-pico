using System;
using System.Linq;
using ChalkLess.Core;
using ChalkLess.UI;
using UnityEngine;
using UnityEngine.Rendering;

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
        private Material stitchMaterial;
        private Vector2 scroll;
        private Camera workspaceCamera;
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

        public enum SetupStage { None, Garments, Measurements, Review, Clients }

        // ---- Cutting guide ----
        public bool IsGuideVisible => step >= 0;
        public bool CanAdvance => step >= 0 && step < Steps.Length;
        public string GuideTitle => !IsGuideVisible ? string.Empty :
            CanAdvance ? $"{GarmentName}  /  {step + 1} of {Steps.Length}  /  {Steps[step]}" : $"{GarmentName} guide complete";
        public string GuideInstruction => !IsGuideVisible ? string.Empty : CanAdvance
            ? (referenceStyle != null ? "Draft preview only. " + referenceStyle.steps[step].label : garment.Instructions[step])
            : (referenceStyle == null ? garment.Pieces : $"{Steps.Length} of {Steps.Length} steps reviewed");

        public int GuideStepCount => Steps.Length;
        /// <summary>Current step, or the step count once the guide is complete.</summary>
        public int GuideStepIndex => Mathf.Clamp(step, 0, Steps.Length);
        public string GuideOverline => !IsGuideVisible ? string.Empty :
            CanAdvance ? $"{GarmentName}  ·  Step {step + 1} of {Steps.Length}" : GarmentName;
        public string GuideStepName => !IsGuideVisible ? string.Empty : CanAdvance ? Steps[step] : "Guide complete";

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
            : step == ChooseClient ? SetupStage.Clients
            : step == ReviewPattern ? SetupStage.Review : SetupStage.None;
        /// <summary>Changes whenever the setup panel's layout (not just its values) must be rebuilt.</summary>
        public string SetupKey => $"{Stage}|{GarmentName}|{measurements?.Length}|{fitWarning != null}|{referenceStyle != null}|{clientsVersion}";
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
                    if (GUILayout.Button("Save client")) SaveClient();
                    if (GUILayout.Button("Saved clients")) ShowClients();
                    if (GUILayout.Button("Preview pattern")) PreviewPattern();
                    if (GUILayout.Button("Back to garments")) ShowGarments();
                    GUILayout.EndScrollView();
                    break;
                case SetupStage.Clients:
                    GUILayout.Label("Saved clients");
                    scroll = GUILayout.BeginScrollView(scroll);
                    for (int index = 0; index < ClientCount; index++)
                    {
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button(ClientName(index) + "  |  " + ClientDetail(index), GUILayout.Height(30))) LoadClient(index);
                        if (GUILayout.Button("Delete", GUILayout.Width(60), GUILayout.Height(30))) DeleteClient(index);
                        GUILayout.EndHorizontal();
                    }
                    if (ClientCount == 0) GUILayout.Label("No saved clients yet.");
                    GUILayout.EndScrollView();
                    if (GUILayout.Button("Back to measurements")) EditMeasurements();
                    break;
                case SetupStage.Review:
                    GUILayout.Label("Review " + GarmentName + " layout");
                    GUILayout.Label(dimensions, GUI.skin.box);
                    GUILayout.Label(LayNote, GUI.skin.box);
                    if (CanAdjustLayout)
                    {
                        GUILayout.Label(LayoutLabel);
                        GUILayout.BeginHorizontal();
                        GUILayout.Label("Fabric " + FabricLabel);
                        if (GUILayout.Button("W-")) AdjustFabric(-FabricStepCm, 0);
                        if (GUILayout.Button("W+")) AdjustFabric(FabricStepCm, 0);
                        if (GUILayout.Button("L-")) AdjustFabric(0, -FabricStepCm);
                        if (GUILayout.Button("L+")) AdjustFabric(0, FabricStepCm);
                        GUILayout.EndHorizontal();
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button("Turn")) RotateLayout();
                        if (GUILayout.Button("Mirror")) MirrorLayout();
                        if (GUILayout.Button("Centre")) CentreLayout();
                        GUILayout.EndHorizontal();
                        GUILayout.BeginHorizontal();
                        if (GUILayout.Button("Left")) NudgeLayout(-NudgeCm, 0);
                        if (GUILayout.Button("Away")) NudgeLayout(0, -NudgeCm);
                        if (GUILayout.Button("Near")) NudgeLayout(0, NudgeCm);
                        if (GUILayout.Button("Right")) NudgeLayout(NudgeCm, 0);
                        GUILayout.EndHorizontal();
                    }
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
            fabricObject = patternGuides.parent.Find("Fabric");
            fabric = new FabricSize(PlayerPrefs.GetFloat(FabricWidthKey, (float)StandInFabric.WidthCm),
                PlayerPrefs.GetFloat(FabricLengthKey, (float)StandInFabric.LengthCm));
            ApplyFabricObject();
            clients = ClientProfiles.Load();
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
                    if (line == null) continue;
                    if (path.name == MarkName)
                    {
                        line.startColor = line.endColor = index > step && step >= 0
                            ? ChalkLessTheme.GuideMark * new Color(1, 1, 1, 0.6f) : ChalkLessTheme.GuideMark;
                        continue;
                    }
                    bool stitch = path.name == "Stitch";
                    line.enabled = !stitch || index == step;
                    bool active = index == step;
                    line.startColor = line.endColor = active
                        ? (stitch ? ChalkLessTheme.GuideStitch : index == 1 ? ChalkLessTheme.GuideMeasure : ChalkLessTheme.GuideActive)
                        : index < step ? ChalkLessTheme.GuideDone : ChalkLessTheme.GuideUpcoming;
                    if (!stitch) line.widthMultiplier = active ? ActiveCutWidth : CutWidth;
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
            var cut = garment.Cut(values);
            var fitted = PatternLayout.AutoFit(cut, fabric);
            if (fitted == null)
            {
                measurementError = $"Cut layout: {cut.WidthCm:0.#} × {cut.LengthCm:0.#} cm. This exceeds the " +
                    $"{fabric.WidthCm:0} × {fabric.LengthCm:0} cm fabric either way round.";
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

        /// <summary>Resizes the fabric. Refused when the current layout would no longer fit either way round.</summary>
        public void AdjustFabric(double dWidthCm, double dLengthCm)
        {
            var next = new FabricSize(fabric.WidthCm + dWidthCm, fabric.LengthCm + dLengthCm);
            LayoutPlacement? fitted = draft == null ? LayoutPlacement.Identity
                : PatternLayout.Fits(draft, placement, next) ? PatternLayout.Clamp(draft, placement, next) : PatternLayout.AutoFit(draft, next);
            if (fitted == null) return;
            fabric = next;
            PlayerPrefs.SetFloat(FabricWidthKey, (float)fabric.WidthCm);
            PlayerPrefs.SetFloat(FabricLengthKey, (float)fabric.LengthCm);
            ApplyFabricObject();
            if (draft == null || referenceStyle != null) return;
            placement = PatternLayout.Clamp(draft, fitted.Value, fabric);
            BuildLayoutGuides();
        }

        private void ApplyFabricObject()
        {
            if (fabricObject == null) return;
            var scale = fabricObject.localScale;
            fabricObject.localScale = new Vector3((float)fabric.WidthCm * 0.01f, scale.y, (float)fabric.LengthCm * 0.01f);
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
            if (Array.Exists(measurements, value => !int.TryParse(value, out _)))
            {
                measurementError = "Fix the measurements before saving.";
                return;
            }
            if (TouchScreenKeyboard.isSupported)
                nameKeyboard = TouchScreenKeyboard.Open(clients.NextDefaultName(), TouchScreenKeyboardType.Default, false, false, false, false, "Client name");
            else StoreClient(clients.NextDefaultName());
        }

        private void StoreClient(string name)
        {
            clients.Save(name, garment.Name, Array.ConvertAll(measurements, int.Parse));
            clientsVersion++;
            measurementError = $"Saved for {(string.IsNullOrWhiteSpace(name) ? "client" : name.Trim())}.";
        }

        private void Update()
        {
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
        private const float MarkWidth = 0.002f;
        private const float MarkLabelHeight = 0.12f; // TextMeshPro 3D font size: about 1.2 cm cap height.

        private void AddMark(Transform group, PatternMark mark, double width, double length)
        {
            foreach (var path in mark.Paths)
            {
                AddPath(group, path, false, width, length);
                var line = group.GetChild(group.childCount - 1);
                line.name = MarkName;
                line.GetComponent<LineRenderer>().widthMultiplier = MarkWidth;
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
            label.fontSize = MarkLabelHeight;
            label.fontStyle = TMPro.FontStyles.Bold;
            label.characterSpacing = 12;
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.textWrappingMode = TMPro.TextWrappingModes.NoWrap;
            label.color = ChalkLessTheme.GuideMark;
            label.text = mark.Label;
        }

        private Vector3 TablePoint((double X, double Y) point, float height, double width, double length) =>
            new Vector3((float)(point.X - width / 2 + offsetXCm) * 0.01f, height, (float)(length / 2 - point.Y - offsetYCm) * 0.01f);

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
        private const float StitchWidth = 0.002f;
        private const float CutWidth = 0.003f;
        private const float ActiveCutWidth = 0.005f;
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
            line.widthMultiplier = stitch ? StitchWidth : CutWidth;
            line.numCapVertices = line.numCornerVertices = 4;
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

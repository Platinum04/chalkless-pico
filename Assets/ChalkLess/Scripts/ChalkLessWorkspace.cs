using ChalkLess.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChalkLess
{
    public sealed class ChalkLessWorkspace : MonoBehaviour
    {
        [SerializeField] private Transform patternGuides;
        private static readonly string[] Styles =
        {
            "Buba", "Agbada", "Dashiki", "Long-sleeve kaftan", "Short-sleeve kaftan", "Bubu",
            "Suit", "Blazer", "Joggers", "Palazzo trousers", "A-line dress", "Sheath dress",
            "Wrap dress", "Maxi gown", "Corset", "Wrap skirt"
        };
        private static readonly string[] Steps = { "Fold", "Measure", "Neckline", "Shoulder", "Sleeve", "Side seam", "Hem" };
        private int step = -1;
        private Material lineMaterial;
        private Vector2 scroll;
        private Camera workspaceCamera;
        private int visibleStep = int.MinValue;
        private const int SelectGarment = -2;
        private const int EnterMeasurements = -1;
        private static readonly string[] MeasurementNames = { "Neck", "Shoulder", "Chest", "Top length", "Sleeve length", "Round sleeve", "Hip" };
        private static readonly int[] Defaults = { 40, 46, 100, 70, 25, 36, 104 };
        private static readonly int[] Minimums = { 28, 30, 70, 45, 10, 22, 70 };
        private static readonly int[] Maximums = { 60, 64, 150, 76, 60, 56, 150 };
        private readonly string[] measurements = new string[Defaults.Length];
        private string measurementError;
        private string dimensions;

        private void OnGUI()
        {
            var panel = new Rect(12, 12, PanelWidth - 24, Mathf.Max(100, Screen.height - 24));
            GUILayout.BeginArea(panel, GUI.skin.box);
            GUILayout.Label("CHALKLESS  /  WORKSPACE");
            if (step == SelectGarment)
            {
                GUILayout.Label("Choose a Garment");
                scroll = GUILayout.BeginScrollView(scroll);
                if (GUILayout.Button("Buba  |  Enter measurements", GUILayout.Height(38))) step = EnterMeasurements;
                for (int index = 1; index < Styles.Length; index++) GUILayout.Label(Styles[index] + "  ·  Planned");
                GUILayout.EndScrollView();
            }
            else if (step == EnterMeasurements)
            {
                GUILayout.Label("Buba / Measurements in cm");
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
                if (GUILayout.Button("Preview cutting guide") && BuildMeasuredPattern()) step = 0;
                if (GUILayout.Button("Back to garments")) step = SelectGarment;
                GUILayout.EndScrollView();
            }
            else
            {
                GUILayout.Label(step == Steps.Length ? "Buba guide complete" : $"Buba  /  {step + 1} of {Steps.Length}  /  {Steps[step]}");
                if (step == 1) GUILayout.Label(dimensions);
                if (GUILayout.Button("Back")) step--;
                if (step < Steps.Length && GUILayout.Button("Next")) step++;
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
        }

        private float PanelWidth => Mathf.Clamp(Screen.width * 0.32f, 160, 340);

        private void OnDestroy()
        {
            if (lineMaterial != null) Destroy(lineMaterial);
        }

        private void LateUpdate()
        {
            if (workspaceCamera != null)
            {
                float split = Mathf.Min(0.6f, PanelWidth / Screen.width);
                workspaceCamera.rect = new Rect(split, 0, 1 - split, 1);
                float aspect = workspaceCamera.pixelWidth / (float)Mathf.Max(1, workspaceCamera.pixelHeight);
                workspaceCamera.orthographicSize = Mathf.Max(0.55f, 1.03f / Mathf.Max(0.01f, aspect));
            }
            if (visibleStep == step) return;
            visibleStep = step;
            for (int index = 0; index < patternGuides.childCount; index++)
            {
                var group = patternGuides.GetChild(index);
                group.gameObject.SetActive(step >= 0);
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

        private void ResetMeasurements()
        {
            for (int index = 0; index < measurements.Length; index++) measurements[index] = Defaults[index].ToString();
            measurementError = null;
        }

        private bool BuildMeasuredPattern()
        {
            var values = new int[measurements.Length];
            for (int index = 0; index < values.Length; index++)
            {
                if (int.TryParse(measurements[index], out values[index]) &&
                    values[index] >= Minimums[index] && values[index] <= Maximums[index]) continue;
                measurementError = $"{MeasurementNames[index]} must be {Minimums[index]}–{Maximums[index]} cm.";
                return false;
            }
            var draft = BubaRecipe.Cut(values[0], values[1], values[2], values[3], values[4], values[5], values[6]);
            dimensions = $"Cut layout: {draft.WidthCm:0.#} × {draft.LengthCm:0.#} cm";
            if (draft.WidthCm > 150 || draft.LengthCm > 80)
            {
                measurementError = dimensions + ". This exceeds the 150 × 80 cm stand-in fabric.";
                return false;
            }
            measurementError = null;
            for (int index = patternGuides.childCount - 1; index >= 0; index--)
            {
                var oldGuide = patternGuides.GetChild(index);
                oldGuide.gameObject.SetActive(false);
                oldGuide.SetParent(null, false);
                Destroy(oldGuide.gameObject);
            }
            visibleStep = int.MinValue;
            for (int index = 0; index < Steps.Length; index++)
            {
                var group = new GameObject(Steps[index]).transform;
                group.SetParent(patternGuides, false);
                foreach (var path in draft.CutSteps[index]) AddPath(group, path, false, draft.WidthCm, draft.LengthCm);
                foreach (var path in draft.StitchSteps[index]) AddPath(group, path, true, draft.WidthCm, draft.LengthCm);
            }
            return true;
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

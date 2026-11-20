using ChalkLess.Core;
using UnityEditor;
using UnityEngine;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.View.Editor
{
    public sealed class BubaPreviewWindow : EditorWindow
    {
        private static readonly string[] Titles = { "Fold", "Measure", "Neckline", "Shoulder", "Sleeve", "Side seam", "Hem" };
        private (double WidthCm, double LengthCm, Point[][][] CutSteps, Point[][][] StitchSteps, string FitWarning) pattern;
        private int step;

        [MenuItem("ChalkLess/Buba Stand-In")]
        public static void Open() => GetWindow<BubaPreviewWindow>(false, "Buba Stand-In");

        private void OnEnable()
        {
            minSize = new Vector2(380, 290);
            pattern = BubaRecipe.Cut();
        }

        private void OnGUI()
        {
            var input = Event.current;
            if (input.type == EventType.KeyDown && (input.keyCode == KeyCode.LeftArrow || input.keyCode == KeyCode.RightArrow))
            {
                Advance(input.keyCode == KeyCode.RightArrow ? 1 : -1);
                input.Use();
            }

            EditorGUILayout.LabelField(step == Titles.Length ? "Buba preview complete" : $"{step + 1}/{Titles.Length}  {Titles[step]}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Cut layout: {pattern.WidthCm:0.##} × {pattern.LengthCm:0.##} cm");
            if (step == 1) EditorGUILayout.HelpBox("Default measurements in cm: neck 40, shoulder 46, chest 100, length 70, sleeve 25, arm 36, hip 104.", MessageType.Info);
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(step == 0))
                    if (GUILayout.Button("Back")) Advance(-1);
                if (GUILayout.Button(step == Titles.Length ? "Restart" : "Next"))
                {
                    if (step == Titles.Length) step = 0;
                    else Advance(1);
                }
            }

            var canvas = GUILayoutUtility.GetRect(100, 130, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            if (Event.current.type != EventType.Repaint) return;
            float scale = Mathf.Min((canvas.width - 16) / 180, (canvas.height - 16) / 90);
            var center = canvas.center;
            EditorGUI.DrawRect(Centered(center, 180 * scale, 90 * scale), new Color(0.20f, 0.16f, 0.13f));
            EditorGUI.DrawRect(Centered(center, 150 * scale, 80 * scale), new Color(0.12f, 0.25f, 0.28f));
            var origin = center - new Vector2((float)pattern.WidthCm, (float)pattern.LengthCm) * (scale / 2);
            Handles.BeginGUI();
            var previousColor = Handles.color;
            for (int index = 0; index < Titles.Length; index++)
            {
                Handles.color = index == step ? new Color(0.42f, 1f, 0.74f) : index < step ? new Color(0.68f, 0.74f, 0.75f) : new Color(0.49f, 0.69f, 0.72f, 0.40f);
                foreach (var line in pattern.CutSteps[index]) Draw(line, origin, scale, index == step ? 3 : 1.5f, false);
                if (index == step)
                    foreach (var line in pattern.StitchSteps[index]) Draw(line, origin, scale, 1, true);
            }
            Handles.color = previousColor;
            Handles.EndGUI();
        }

        private void Advance(int change) => step = Mathf.Clamp(step + change, 0, Titles.Length);

        private static Rect Centered(Vector2 center, float width, float height) =>
            new Rect(center.x - width / 2, center.y - height / 2, width, height);

        private static void Draw(Point[] points, Vector2 origin, float scale, float width, bool dashed)
        {
            Vector3 Convert(Point point) => origin + new Vector2((float)point.Item1, (float)point.Item2) * scale;
            float distance = 0;
            for (int index = 1; index < points.Length; index++)
            {
                var start = Convert(points[index - 1]);
                var end = Convert(points[index]);
                if (!dashed) { Handles.DrawAAPolyLine(width, start, end); continue; }
                float length = Vector3.Distance(start, end);
                for (float offset = 0; offset < length;)
                {
                    float phase = (distance + offset) % 9;
                    bool ink = phase < 5;
                    float next = Mathf.Min(length, offset + (ink ? 5 - phase : 9 - phase));
                    if (next <= offset) break;
                    if (ink) Handles.DrawAAPolyLine(width, Vector3.Lerp(start, end, offset / length), Vector3.Lerp(start, end, next / length));
                    offset = next;
                }
                distance += length;
            }
        }
    }
}

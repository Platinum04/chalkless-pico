using UnityEditor;
using UnityEngine;
using ChalkLess.View.Editor;

namespace ChalkLess.Tools
{
    public sealed class GarmentSelectionWindow : EditorWindow
    {
        private static readonly string[] Styles =
        {
            "Buba", "Agbada", "Dashiki", "Long-sleeve kaftan",
            "Short-sleeve kaftan", "Bubu", "Suit", "Blazer",
            "Joggers", "Palazzo trousers", "A-line dress", "Sheath dress",
            "Wrap dress", "Maxi gown", "Corset", "Wrap skirt"
        };

        private int selection;
        private Vector2 scroll;

        [MenuItem("ChalkLess/Choose a Garment")]
        private static void Open()
        {
            var window = GetWindow<GarmentSelectionWindow>("Choose a Garment");
            window.minSize = new Vector2(360, 300);
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Choose a Garment", EditorStyles.largeLabel);
            EditorGUILayout.LabelField("16 styles  /  Unity workflow preview");
            EditorGUILayout.Space(8);
            using (var area = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = area.scrollPosition;
                for (int index = 0; index < Styles.Length; index += 2)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        DrawStyle(index);
                        DrawStyle(index + 1);
                    }
                }
            }

            EditorGUILayout.HelpBox(selection == 0
                ? "Buba has a working cutting preview using default measurements."
                : Styles[selection] + " is planned and does not yet generate a pattern.", MessageType.Info);
            using (new EditorGUI.DisabledScope(selection != 0))
                if (GUILayout.Button("Open cutting preview", GUILayout.Height(32)))
                    BubaPreviewWindow.Open();
        }

        private void DrawStyle(int index)
        {
            string label = Styles[index] + (index == 0 ? "  |  Ready" : "  |  Planned");
            if (GUILayout.Toggle(selection == index, label, "Button", GUILayout.Height(30)))
                selection = index;
        }
    }
}

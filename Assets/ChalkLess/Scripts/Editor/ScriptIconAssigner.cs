using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ChalkLess.EditorTools
{
    /// <summary>
    /// Gives every project MonoBehaviour a built-in Unity icon so nothing in the Hierarchy or
    /// Inspector shows the generic C# script icon. Runs after each script reload; only touches
    /// scripts that have no icon yet. The choice is stored in each script's .meta file.
    /// </summary>
    [InitializeOnLoad]
    internal static class ScriptIconAssigner
    {
        // Script name keyword -> candidate built-in icons (first one found wins).
        private static readonly (string Keyword, string[] Icons)[] Rules =
        {
            ("Workspace", new[] { "d_Grid Icon", "Grid Icon" }),
            ("Panel", new[] { "d_Canvas Icon", "Canvas Icon" }),
            ("Input", new[] { "d_EventSystem Icon", "EventSystem Icon" }),
            ("Controller", new[] { "d_EventSystem Icon", "EventSystem Icon" }),
            ("Gaze", new[] { "d_Camera Icon", "Camera Icon" }),
            ("Animator", new[] { "d_Animator Icon", "Animator Icon" }),
            ("Reticle", new[] { "d_Image Icon", "Image Icon" }),
            ("Text", new[] { "d_Text Icon", "Text Icon" }),
            ("Spawner", new[] { "d_Prefab Icon", "Prefab Icon" }),
            ("Teleport", new[] { "d_Transform Icon", "Transform Icon" }),
            ("Color", new[] { "d_Material Icon", "Material Icon" }),
            ("Permission", new[] { "d_Settings", "Settings" }),
        };
        private static readonly string[] Fallback = { "d_GameObject Icon", "GameObject Icon" };

        static ScriptIconAssigner() => EditorApplication.delayCall += AssignMissingIcons;

        [MenuItem("ChalkLess/Reassign Script Icons")]
        private static void ReassignAll() => Assign(force: true);

        private static void AssignMissingIcons() => Assign(force: false);

        private static void Assign(bool force)
        {
            int changed = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets" }))
            {
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                var type = script != null ? script.GetClass() : null;
                if (type == null || !typeof(MonoBehaviour).IsAssignableFrom(type)) continue;
                if (!force && EditorGUIUtility.GetIconForObject(script) != null) continue;
                var icon = Pick(type.Name);
                if (icon == null) continue;
                EditorGUIUtility.SetIconForObject(script, icon);
                changed++;
            }
            if (changed > 0)
            {
                AssetDatabase.SaveAssets();
                EditorApplication.RepaintHierarchyWindow();
            }
        }

        private static Texture2D Pick(string typeName)
        {
            var candidates = Rules.FirstOrDefault(rule => typeName.IndexOf(rule.Keyword, StringComparison.OrdinalIgnoreCase) >= 0).Icons ?? Fallback;
            return candidates.Concat(Fallback).Select(EditorGUIUtility.FindTexture).FirstOrDefault(texture => texture != null);
        }
    }
}

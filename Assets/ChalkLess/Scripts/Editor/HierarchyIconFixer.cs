using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ChalkLess.EditorTools
{
    /// <summary>
    /// The Hierarchy shows an object's main component icon. Objects whose main component is a
    /// package script without an icon (e.g. XRI Turn/Move/Teleportation) show the C# "#" icon.
    /// This gives those GameObjects the normal blue prefab cube (inside prefab instances) or the
    /// plain GameObject cube, saved in the scene. Runs when a scene opens and from the menu.
    /// </summary>
    [InitializeOnLoad]
    internal static class HierarchyIconFixer
    {
        static HierarchyIconFixer()
        {
            EditorSceneManager.sceneOpened += (scene, mode) => Fix(scene, false);
            EditorApplication.delayCall += () => FixOpenScenes(false);
        }

        [MenuItem("ChalkLess/Fix Hierarchy Script Icons")]
        private static void FixFromMenu() => FixOpenScenes(true);

        private static void FixOpenScenes(bool verbose)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            for (int index = 0; index < SceneManager.sceneCount; index++) Fix(SceneManager.GetSceneAt(index), verbose);
        }

        private static void Fix(Scene scene, bool verbose)
        {
            if (!scene.isLoaded) return;
            var prefabIcon = Load("d_Prefab Icon", "Prefab Icon", "d_PrefabModel Icon");
            var objectIcon = Load("d_GameObject Icon", "GameObject Icon");
            if (prefabIcon == null || objectIcon == null)
            {
                Debug.LogWarning($"ChalkLess icons: built-in icons not found (prefab={prefabIcon != null}, gameObject={objectIcon != null}).");
                return;
            }

            int changed = 0, alreadySet = 0;
            var report = new System.Text.StringBuilder();
            foreach (var go in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Select(t => t.gameObject))
            {
                var current = EditorGUIUtility.GetIconForObject(go);
                bool scriptOnly = IsScriptOnly(go, out string components);
                if (verbose && scriptOnly) report.AppendLine($"  {go.name}: [{components}] icon={(current != null ? current.name : "none")}");
                if (!scriptOnly) continue;
                if (current == prefabIcon || current == objectIcon) { alreadySet++; continue; }
                bool inPrefab = PrefabUtility.IsPartOfPrefabInstance(go);
                Undo.RecordObject(go, "Set hierarchy icon");
                EditorGUIUtility.SetIconForObject(go, inPrefab ? prefabIcon : objectIcon);
                if (inPrefab) PrefabUtility.RecordPrefabInstancePropertyModifications(go);
                changed++;
            }
            if (changed > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorApplication.RepaintHierarchyWindow();
            }
            if (changed > 0 || verbose)
                Debug.Log($"ChalkLess icons: {scene.name}: set {changed}, already set {alreadySet}. Save the scene to keep it.\n{report}");
        }

        // True when every component besides Transform is a script (MonoBehaviour). These are the
        // objects the Hierarchy shows with a script icon unless the script itself has one.
        private static bool IsScriptOnly(GameObject go, out string components)
        {
            var list = go.GetComponents<Component>().Where(component => component != null && !(component is Transform)).ToArray();
            components = string.Join(", ", list.Select(component => component.GetType().Name));
            return list.Length > 0 && list.All(component => component is MonoBehaviour);
        }

        private static Texture2D Load(params string[] names)
        {
            foreach (string name in names)
            {
                var texture = EditorGUIUtility.FindTexture(name);
                if (texture == null)
                {
                    var content = EditorGUIUtility.IconContent(name);
                    texture = content != null ? content.image as Texture2D : null;
                }
                if (texture != null) return texture;
            }
            return null;
        }
    }
}

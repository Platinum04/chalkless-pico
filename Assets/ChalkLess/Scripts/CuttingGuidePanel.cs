using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ChalkLess
{
    public sealed class CuttingGuidePanel : MonoBehaviour
    {
        [SerializeField] private ChalkLessWorkspace workspace;
        [SerializeField] private CanvasGroup controls;
        [SerializeField] private Text title;
        [SerializeField] private Text instruction;
        [SerializeField] private Button back;
        [SerializeField] private Button next;

        public static GameObject Create(ChalkLessWorkspace workspace, Transform anchor, Camera camera)
        {
            var root = new GameObject("Cutting Guide Panel", typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup),
                typeof(TrackedDeviceGraphicRaycaster), typeof(GraphicRaycaster));
            root.SetActive(false);
            var rect = (RectTransform)root.transform;
            rect.SetParent(anchor, false);
            rect.localPosition = new Vector3(0, 0.015f, 0.56f);
            rect.localRotation = Quaternion.Euler(90, 0, 0);
            rect.localScale = Vector3.one * 0.0015f;
            rect.sizeDelta = new Vector2(540, 125);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = camera;
            var background = Add<Image>(rect, "Background", Vector2.zero, rect.sizeDelta);
            background.color = new Color(0.035f, 0.10f, 0.13f);
            background.raycastTarget = false;
            var panel = root.AddComponent<CuttingGuidePanel>();
            panel.workspace = workspace;
            panel.controls = root.GetComponent<CanvasGroup>();
            panel.title = AddLabel(rect, "Step", new Vector2(0, 45), new Vector2(510, 25), 20);
            panel.instruction = AddLabel(rect, "Instruction", new Vector2(0, 10), new Vector2(510, 42), 17);
            panel.back = AddButton(rect, "Back", -135);
            panel.next = AddButton(rect, "Next", 135);
            if (!FindAnyObjectByType<EventSystem>())
            {
                var events = new GameObject("Workspace Input", typeof(EventSystem), typeof(XRUIInputModule));
                events.transform.SetParent(anchor, false);
            }
            root.SetActive(true);
            return root;
        }

        private static T Add<T>(RectTransform parent, string name, Vector2 position, Vector2 size) where T : Component
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return child.AddComponent<T>();
        }

        private static Text AddLabel(RectTransform parent, string name, Vector2 position, Vector2 size, int fontSize)
        {
            var label = Add<Text>(parent, name, position, size);
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = fontSize;
            label.color = Color.white;
            label.alignment = TextAnchor.MiddleCenter;
            label.raycastTarget = false;
            return label;
        }

        private static Button AddButton(RectTransform parent, string caption, float offset)
        {
            var image = Add<Image>(parent, caption, new Vector2(offset, -40), new Vector2(220, 34));
            image.color = new Color(0.12f, 0.36f, 0.37f);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            AddLabel((RectTransform)image.transform, "Label", Vector2.zero, new Vector2(220, 34), 19).text = caption;
            return button;
        }

        private void OnEnable()
        {
            if (!workspace || !controls || !title || !instruction || !back || !next)
            {
                Debug.LogError("Cutting guide panel references must be assigned.", this);
                enabled = false;
                return;
            }
            back.onClick.AddListener(workspace.PreviousGuideStep);
            next.onClick.AddListener(workspace.NextGuideStep);
            Refresh();
        }

        private void OnDisable()
        {
            if (!workspace) return;
            if (back) back.onClick.RemoveListener(workspace.PreviousGuideStep);
            if (next) next.onClick.RemoveListener(workspace.NextGuideStep);
        }

        private void LateUpdate() => Refresh();

        private void Refresh()
        {
            bool visible = workspace.IsGuideVisible;
            controls.alpha = visible ? 1 : 0;
            controls.interactable = visible;
            controls.blocksRaycasts = visible;
            if (!visible) return;
            title.text = workspace.GuideTitle;
            instruction.text = workspace.GuideInstruction;
            next.interactable = workspace.CanAdvance;
        }
    }
}

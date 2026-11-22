using ChalkLess.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ChalkLess
{
    /// <summary>
    /// The step guide lying flat on the far edge of the worktable: segmented progress, step title and instruction,
    /// with Back and Next sized for a gloved or chalky fingertip.
    /// </summary>
    public sealed class CuttingGuidePanel : MonoBehaviour
    {
        private const float Width = 640;
        private const float Height = 156;
        private const float Pad = ChalkLessTheme.Padding;

        [SerializeField] private ChalkLessWorkspace workspace;
        [SerializeField] private CanvasGroup controls;
        [SerializeField] private TextMeshProUGUI overline;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI instruction;
        [SerializeField] private Button back;
        [SerializeField] private Button next;
        private RectTransform progressRoot;
        private Image[] progress;
        private int progressCount = -1;

        public static GameObject Create(ChalkLessWorkspace workspace, Transform anchor, Camera camera)
        {
            var rect = SpatialUI.Panel("Cutting Guide Panel", anchor, camera, new Vector2(Width, Height),
                new Vector3(0, 0.015f, 0.56f), Quaternion.Euler(90, 0, 0), out var group);
            group.alpha = 0;
            var panel = rect.gameObject.AddComponent<CuttingGuidePanel>();
            panel.workspace = workspace;
            panel.controls = group;
            float textWidth = Width - 2 * Pad - 260;
            panel.progressRoot = SpatialUI.Node(rect, "Progress", 0, 0, Width, Height);
            panel.overline = SpatialUI.Text(rect, "", Pad, 34, textWidth, 16, ChalkLessTheme.Overline, ChalkLessTheme.TextSecondary,
                FontStyles.Bold);
            panel.overline.characterSpacing = 8;
            panel.title = SpatialUI.Text(rect, "", Pad, 52, textWidth, 32, 24, ChalkLessTheme.TextPrimary, FontStyles.Bold);
            panel.instruction = SpatialUI.Text(rect, "", Pad, 86, textWidth, 52, ChalkLessTheme.Body, ChalkLessTheme.TextSecondary);
            panel.instruction.alignment = TextAlignmentOptions.TopLeft;
            const float buttonHeight = 64;
            float buttonY = 34 + (Height - 34 - Pad - buttonHeight) / 2;
            panel.back = SpatialUI.Button(rect, "Back", Width - Pad - 244, buttonY, 104, buttonHeight, ButtonKind.Secondary,
                workspace.PreviousGuideStep);
            panel.next = SpatialUI.Button(rect, "Next", Width - Pad - 132, buttonY, 132, buttonHeight, ButtonKind.Primary,
                workspace.NextGuideStep);
            rect.gameObject.SetActive(true);
            return rect.gameObject;
        }

        private void OnEnable()
        {
            if (!workspace || !controls || !title || !instruction || !back || !next || !progressRoot)
            {
                Debug.LogError("Cutting guide panel references must be assigned.", this);
                enabled = false;
            }
        }

        private void LateUpdate()
        {
            bool visible = workspace.IsGuideVisible;
            SpatialUI.Fade(controls, visible);
            if (!visible) return;
            int count = workspace.GuideStepCount;
            if (count != progressCount)
            {
                progressCount = count;
                for (int index = progressRoot.childCount - 1; index >= 0; index--) Destroy(progressRoot.GetChild(index).gameObject);
                progress = SpatialUI.Progress(progressRoot, count, Pad, 18, Width - 2 * Pad);
            }
            SpatialUI.SetProgress(progress, workspace.GuideStepIndex);
            overline.text = workspace.GuideOverline.ToUpperInvariant();
            title.text = workspace.GuideStepName;
            instruction.text = workspace.GuideInstruction;
            next.interactable = workspace.CanAdvance;
        }
    }
}

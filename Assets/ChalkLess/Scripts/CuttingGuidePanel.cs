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
        // 480 mm wide keeps the panel inside the Meta VR Glasses 58° design area from about 45 cm away;
        // the buttons sit under the text rather than beside it so the width can stay narrow.
        private const float Width = 480;
        private const float Pad = ChalkLessTheme.Padding;
        private const float ButtonHeight = 64;
        private const float ButtonY = 194;
        private const float AlignmentY = ButtonY + ButtonHeight + 14;
        private const float Height = AlignmentY + 38 + Pad;

        [SerializeField] private ChalkLessWorkspace workspace;
        [SerializeField] private CanvasGroup controls;
        [SerializeField] private TextMeshProUGUI overline;
        [SerializeField] private TextMeshProUGUI title;
        [SerializeField] private TextMeshProUGUI instruction;
        [SerializeField] private Button back;
        [SerializeField] private Button next;
        private RectTransform progressRoot;
        private TextMeshProUGUI nextLabel;
        private TextMeshProUGUI pinchHint;
        private TextMeshProUGUI legend;
        private TextMeshProUGUI alignmentNotice;
        private Button realign;
        private Image backHold, nextHold;
        private bool desktop;
        private Image[] progress;
        private int progressCount = -1;

        public static GameObject Create(ChalkLessWorkspace workspace, Transform anchor, Camera camera, bool desktop)
        {
            var rect = SpatialUI.Panel("Cutting Guide Panel", anchor, camera, new Vector2(Width, Height),
                new Vector3(0, 0.015f, 0.56f), Quaternion.Euler(90, 0, 0),
                desktop ? new Vector2(0, 0) : (Vector2?)null, out var group);
            group.alpha = 0;
            var panel = rect.gameObject.AddComponent<CuttingGuidePanel>();
            panel.workspace = workspace;
            panel.desktop = desktop;
            panel.controls = group;
            float textWidth = Width - 2 * Pad;
            panel.progressRoot = SpatialUI.Node(rect, "Progress", 0, 0, Width, Height);
            panel.overline = SpatialUI.Text(rect, "", Pad, 32, textWidth, 20, ChalkLessTheme.Small, ChalkLessTheme.TextSecondary);
            panel.title = SpatialUI.Text(rect, "", Pad, 54, textWidth, 34, ChalkLessTheme.Headline, ChalkLessTheme.TextPrimary, FontStyles.Bold);
            panel.instruction = SpatialUI.Text(rect, "", Pad, 94, textWidth, 54, ChalkLessTheme.Body, ChalkLessTheme.TextPrimary);
            panel.instruction.alignment = TextAlignmentOptions.TopLeft;
            SpatialUI.Box(rect, "Guide key", Pad, 150, textWidth, 32, ChalkLessTheme.Inset, 10);
            panel.legend = SpatialUI.Text(rect, "", Pad + 12, 150, textWidth - 24, 32, ChalkLessTheme.Small,
                ChalkLessTheme.TextSecondary);
            const float buttonHeight = ButtonHeight;
            const float buttonY = ButtonY;
            panel.back = SpatialUI.Button(rect, "Back", Width - Pad - 244, buttonY, 104, buttonHeight, ButtonKind.Secondary,
                workspace.PreviousGuideStep);
            panel.next = SpatialUI.Button(rect, "Next", Width - Pad - 132, buttonY, 132, buttonHeight, ButtonKind.Primary,
                workspace.NextGuideStep);
            panel.nextLabel = panel.next.GetComponentInChildren<TextMeshProUGUI>();
            // Pinch-and-hold fills: a thin bar under each button that grows while the hand holds the pinch.
            panel.backHold = SpatialUI.Box(rect, "Back hold", Width - Pad - 244 + 12, buttonY + buttonHeight + 5, 80, 3,
                ChalkLessTheme.TextPrimary, 1.5f);
            panel.nextHold = SpatialUI.Box(rect, "Next hold", Width - Pad - 132 + 12, buttonY + buttonHeight + 5, 108, 3,
                ChalkLessTheme.Accent, 1.5f);
            panel.backHold.type = panel.nextHold.type = Image.Type.Filled;
            panel.backHold.fillMethod = panel.nextHold.fillMethod = Image.FillMethod.Horizontal;
            panel.pinchHint = SpatialUI.Text(rect, "Pinch and hold\nRight to advance\nLeft to go back", Pad,
                buttonY, Width - 2 * Pad - 256, buttonHeight, ChalkLessTheme.Small, ChalkLessTheme.TextSecondary, FontStyles.Normal,
                TextAlignmentOptions.MidlineLeft);
            panel.alignmentNotice = SpatialUI.Text(rect, "", Pad, AlignmentY, textWidth - 135, 38,
                ChalkLessTheme.Small, ChalkLessTheme.TextSecondary);
            panel.realign = SpatialUI.Button(rect, "Re-align (R)", Width - Pad - 125, AlignmentY,
                125, 38, ButtonKind.Secondary, workspace.OpenCalibration);
            if (!desktop)
            {
                var handsFree = group.gameObject.AddComponent<GuideHandsFree>();
                handsFree.Configure(workspace, camera, rect, panel.back, panel.next);
            }
            group.gameObject.SetActive(true);
            return group.gameObject;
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
            bool visible = workspace.IsGuideVisible && workspace.Stage != ChalkLessWorkspace.SetupStage.Summary;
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
            overline.text = workspace.GuideOverline;
            title.text = workspace.GuideStepName;
            instruction.text = workspace.GuideInstruction;
            legend.text = workspace.GuideLegend;
            alignmentNotice.text = workspace.AlignmentNotice;
            legend.color = alignmentNotice.color = workspace.DriftWarning ? ChalkLessTheme.Warning : ChalkLessTheme.TextSecondary;
            realign.gameObject.SetActive(!workspace.IsReferencePreview);
            bool allowPanelNavigation = desktop || workspace.CanUseGuideGestures;
            next.interactable = allowPanelNavigation && workspace.CanAdvance && !workspace.DriftWarning;
            back.interactable = allowPanelNavigation;
            nextLabel.text = workspace.NextCaption;
            backHold.fillAmount = workspace.PinchBackProgress;
            nextHold.fillAmount = workspace.PinchNextProgress;
            pinchHint.enabled = !desktop && (!allowPanelNavigation || workspace.HandsTracked);
            pinchHint.text = allowPanelNavigation ? "Pinch and hold\nRight: next\nLeft: back" : "Hands paused while cutting\nSpace, pedal or A: next\nBackspace: back";
        }
    }
}

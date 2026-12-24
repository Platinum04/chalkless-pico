using System;
using System.Collections.Generic;
using System.Text;
using ChalkLess.Core.Assistant;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ChalkLess.UI
{
    /// <summary>
    /// The assistant, beside the setup panel. On the measurement form it turns the tailor's words into suggested
    /// values that fill the form only when the tailor taps Fill form; on a guide step it answers questions from the
    /// current cutting plan. It never saves, drafts or moves a step.
    /// </summary>
    public sealed class AssistantPanel : MonoBehaviour
    {
        private const float Width = 440;
        private const float Height = 460;
        private const float Pad = ChalkLessTheme.Padding;
        private const float Inner = Width - 2 * Pad;
        private const float HeadsetScale = 0.84f;
        private const float InputY = 78;
        private const float InputHeight = 76;
        private const float ResultY = InputY + InputHeight + 56;
        private const float FooterY = Height - Pad - ChalkLessTheme.CompactButtonHeight;

        private enum Mode { Hidden, Measurements, StepHelp }

        private ChalkLessWorkspace workspace;
        private AssistantClient client;
        private CanvasGroup controls;
        private bool desktop;
        private TextMeshProUGUI heading, hint, typed, result, status;
        private TMP_InputField field;
        private Button typeButton, sendButton, fillButton, discardButton;
        private TouchScreenKeyboard keyboard;
        private Mode mode = Mode.Hidden;
        private string text = string.Empty;
        private bool busy;
        private bool returnFocus;
        private SuggestedMeasurement[] suggestions;
        private string suggestionsFor;

        public static GameObject Create(ChalkLessWorkspace workspace, Transform anchor, Camera camera, bool desktop)
        {
            var rect = SpatialUI.Panel("Assistant Panel", anchor, camera, new Vector2(Width, Height),
                new Vector3(0.50f, 0.36f, 0.52f), Quaternion.Euler(20, 38, 0),
                desktop ? new Vector2(1, 1) : (Vector2?)null, out var group);
            if (!desktop) rect.localScale *= HeadsetScale;
            group.alpha = 0;
            var panel = rect.gameObject.AddComponent<AssistantPanel>();
            panel.workspace = workspace;
            panel.desktop = desktop;
            panel.controls = group;
            panel.client = AssistantClient.Load();
            panel.Build(rect);
            group.gameObject.SetActive(true);
            return group.gameObject;
        }

        private void Build(RectTransform rect)
        {
            SpatialUI.Text(rect, "ASSISTANT", Pad, Pad - 4, Inner, 18, ChalkLessTheme.Small, ChalkLessTheme.TextSecondary, FontStyles.Bold);
            heading = SpatialUI.Text(rect, "", Pad, Pad + 14, Inner, 32, ChalkLessTheme.TitleSize, ChalkLessTheme.TextPrimary, FontStyles.Bold);
            var inputBox = SpatialUI.Box(rect, "Input", Pad, InputY, Inner, InputHeight, ChalkLessTheme.Inset, ChalkLessTheme.CardRadius);
            typed = SpatialUI.Text((RectTransform)inputBox.transform, "", 14, 8, Inner - 28, InputHeight - 16, ChalkLessTheme.Body,
                ChalkLessTheme.TextPrimary, FontStyles.Normal, TextAlignmentOptions.TopLeft);
            if (desktop)
            {
                // On desktop the box is a text field; in the headset the Type button opens the system keyboard.
                inputBox.raycastTarget = true;
                inputBox.gameObject.SetActive(false);
                field = inputBox.gameObject.AddComponent<TMP_InputField>();
                field.textViewport = (RectTransform)inputBox.transform;
                field.textComponent = typed;
                field.targetGraphic = inputBox;
                field.lineType = TMP_InputField.LineType.MultiLineSubmit;
                field.characterLimit = AssistantMessages.MaxTextLength;
                field.onValueChanged.AddListener(value => text = value);
                field.onSubmit.AddListener(_ => Send());
                inputBox.gameObject.SetActive(true);
            }
            float buttonY = InputY + InputHeight + 8;
            const float buttonHeight = ChalkLessTheme.CompactButtonHeight;
            if (!desktop)
                typeButton = SpatialUI.Button(rect, "Type", Width - Pad - 96 - 8 - 96, buttonY, 96, buttonHeight, ButtonKind.Secondary,
                    OpenKeyboard);
            sendButton = SpatialUI.Button(rect, "Ask", Width - Pad - 96, buttonY, 96, buttonHeight, ButtonKind.Primary, Send);
            hint = SpatialUI.Text(rect, "", Pad, buttonY, Inner - (desktop ? 104 : 208), buttonHeight, ChalkLessTheme.Small,
                ChalkLessTheme.TextSecondary);
            result = SpatialUI.Text(rect, "", Pad, ResultY, Inner, FooterY - ResultY - 8, ChalkLessTheme.Body, ChalkLessTheme.TextPrimary,
                FontStyles.Normal, TextAlignmentOptions.TopLeft);
            result.richText = true;
            // Garments with many measurements still fit: the text shrinks rather than spilling past the buttons.
            result.enableAutoSizing = true;
            result.fontSizeMax = ChalkLessTheme.Body;
            result.fontSizeMin = ChalkLessTheme.Small;
            status = SpatialUI.Text(rect, "", Pad, FooterY, Inner - 232, buttonHeight, ChalkLessTheme.Small, ChalkLessTheme.TextSecondary);
            discardButton = SpatialUI.Button(rect, "Discard", Width - Pad - 224, FooterY, 104, buttonHeight, ButtonKind.Ghost, Discard);
            fillButton = SpatialUI.Button(rect, "Fill form", Width - Pad - 112, FooterY, 112, buttonHeight, ButtonKind.Primary, FillForm);
        }

        private void LateUpdate()
        {
            var next = workspace.AssistantMeasuring ? Mode.Measurements : workspace.AssistantHelping ? Mode.StepHelp : Mode.Hidden;
            if (next != mode) Switch(next);
            SpatialUI.Fade(controls, mode != Mode.Hidden);
            if (mode == Mode.Hidden) return;

            if (keyboard != null)
            {
                if (keyboard.status == TouchScreenKeyboard.Status.Visible) text = keyboard.text ?? string.Empty;
                else
                {
                    if (keyboard.status == TouchScreenKeyboard.Status.Done) text = keyboard.text ?? string.Empty;
                    keyboard = null;
                }
            }
            if (!desktop) typed.text = text.Length > 0 ? text : Placeholder;
            typed.color = text.Length > 0 ? ChalkLessTheme.TextPrimary : ChalkLessTheme.TextSecondary;
            if (mode == Mode.Measurements && suggestions != null && suggestionsFor != workspace.Garment) Discard();

            bool ready = client != null && !busy;
            sendButton.interactable = ready && text.Trim().Length > 0;
            if (typeButton) typeButton.interactable = client != null && !busy;
            bool showSuggestions = mode == Mode.Measurements && suggestions != null;
            fillButton.gameObject.SetActive(showSuggestions);
            discardButton.gameObject.SetActive(showSuggestions || (mode == Mode.StepHelp && result.text.Length > 0));
            if (client == null) status.text = "Assistant not set up in this build";
            // Messages use the whole row unless Discard or Fill form is there.
            bool rowShared = fillButton.gameObject.activeSelf || discardButton.gameObject.activeSelf;
            status.rectTransform.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, Pad, rowShared ? Inner - 232 : Inner);
            if (returnFocus && !busy) ReturnFocus();
        }

        /// <summary>
        /// Read and Ask are switched off while the assistant answers, which drops the keyboard focus. Once the answer is
        /// here, focus goes to Fill form, or back to the button that was pressed when there is nothing to fill. If the
        /// tailor has moved on, by Tab or by hand, their place is left alone.
        /// </summary>
        private void ReturnFocus()
        {
            returnFocus = false;
            var events = EventSystem.current;
            if (events == null || events.currentSelectedGameObject != null || !FocusRing.KeyboardActive) return;
            bool canFill = fillButton.gameObject.activeSelf && Array.Exists(suggestions, item => item.ValueCm != null);
            (canFill ? fillButton : sendButton).Select();
        }

        private string Placeholder => mode == Mode.Measurements
            ? "e.g. neck 40, shoulder 46, chest 100…"
            : "e.g. which edge do I cut now?";

        private void Switch(Mode next)
        {
            mode = next;
            returnFocus = false;
            keyboard = null;
            text = string.Empty;
            field?.SetTextWithoutNotify(string.Empty);
            suggestions = null;
            result.text = status.text = string.Empty;
            if (next == Mode.Hidden) return;
            heading.text = next == Mode.Measurements ? "Describe measurements" : "Ask about this step";
            hint.text = next == Mode.Measurements ? "You check every value" : "Answers come from this plan";
            if (field) field.placeholder = null;
            if (desktop) typed.text = string.Empty;
            sendButton.GetComponentInChildren<TextMeshProUGUI>().text = next == Mode.Measurements ? "Read" : "Ask";
        }

        private void OpenKeyboard()
        {
            if (!TouchScreenKeyboard.isSupported) return;
            keyboard = TouchScreenKeyboard.Open(text, TouchScreenKeyboardType.Default, false, true, false, false, Placeholder,
                mode == Mode.Measurements ? AssistantMessages.MaxTextLength : AssistantMessages.MaxQuestionLength);
        }

        private void Send()
        {
            if (client == null || busy || text.Trim().Length == 0 || mode == Mode.Hidden) return;
            var events = EventSystem.current;
            returnFocus = events != null && events.currentSelectedGameObject == sendButton.gameObject;
            busy = true;
            suggestions = null;
            result.text = string.Empty;
            status.text = mode == Mode.Measurements ? "Reading…" : "Thinking…";
            var sentFor = mode;
            if (mode == Mode.Measurements)
            {
                var (names, minimums, maximums) = MeasurementFields();
                string garment = workspace.Garment;
                StartCoroutine(client.Post("/measurements",
                    AssistantMessages.MeasurementRequest(garment, names, minimums, maximums, text),
                    (ok, body) => OnMeasurements(sentFor, garment, ok, body, names, minimums, maximums)));
            }
            else
                StartCoroutine(client.Post("/step-help", AssistantMessages.StepHelpRequest(workspace.AssistantPlan, text),
                    (ok, body) => OnStepHelp(sentFor, ok, body)));
        }

        private (string[] names, int[] minimums, int[] maximums) MeasurementFields()
        {
            int count = workspace.MeasurementCount;
            var names = new string[count];
            var minimums = new int[count];
            var maximums = new int[count];
            for (int index = 0; index < count; index++)
            {
                names[index] = workspace.MeasurementName(index);
                minimums[index] = workspace.MeasurementMinimum(index);
                maximums[index] = workspace.MeasurementMaximum(index);
            }
            return (names, minimums, maximums);
        }

        private void OnMeasurements(Mode sentFor, string garment, bool ok, string body, string[] names, int[] minimums, int[] maximums)
        {
            busy = false;
            if (mode != sentFor || garment != workspace.Garment) return;
            if (!ok)
            {
                status.text = body;
                return;
            }
            var parsed = AssistantMessages.ParseMeasurementReply(body, names, minimums, maximums);
            if (parsed == null)
            {
                status.text = "The assistant's reply was not usable. Try again or enter values by hand.";
                return;
            }
            suggestions = parsed;
            suggestionsFor = garment;
            var lines = new StringBuilder();
            int filled = 0;
            foreach (var suggestion in parsed)
            {
                if (suggestion.ValueCm is int value) filled++;
                string valueText = suggestion.ValueCm is int v ? $"<b>{v}</b>" : "<color=#B9C6D5>—</color>";
                string note = suggestion.Note == null ? string.Empty : $"  <color=#F7B928>{suggestion.Note}</color>";
                lines.Append(suggestion.Name).Append("  ").Append(valueText).Append(note).Append('\n');
            }
            result.text = lines.ToString().TrimEnd();
            status.text = filled == 0 ? "Nothing to fill." : $"{filled} value{(filled == 1 ? "" : "s")} to check";
        }

        private void OnStepHelp(Mode sentFor, bool ok, string body)
        {
            busy = false;
            if (mode != sentFor) return;
            if (!ok)
            {
                status.text = body;
                return;
            }
            string answer = AssistantMessages.ParseStepHelpReply(body);
            result.text = answer ?? string.Empty;
            status.text = answer == null ? "No answer. Check your pattern notes." : "From this step's plan";
        }

        /// <summary>Copies the suggested whole-cm values into the form. The tailor still reviews and presses Preview.</summary>
        private void FillForm()
        {
            if (suggestions == null || suggestionsFor != workspace.Garment || mode != Mode.Measurements) return;
            var names = new List<string>();
            for (int index = 0; index < suggestions.Length && index < workspace.MeasurementCount; index++)
            {
                if (suggestions[index].ValueCm is not int value || workspace.MeasurementName(index) != suggestions[index].Name) continue;
                workspace.SetMeasurement(index, value.ToString());
                names.Add(suggestions[index].Name);
            }
            suggestions = null;
            result.text = string.Empty;
            status.text = names.Count == 0 ? "Nothing filled." : "Filled. Check each value, then Preview pattern.";
        }

        private void Discard()
        {
            suggestions = null;
            result.text = string.Empty;
            status.text = string.Empty;
        }
    }
}

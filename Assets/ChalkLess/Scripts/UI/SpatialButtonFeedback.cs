using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ChalkLess.UI
{
    /// <summary>
    /// Hover, press and disabled states for a <see cref="SpatialUI"/> button: eased colour and scale, a short haptic
    /// tick on the hand that pressed, a soft click sound, and optional repeat while held (for +/- steppers).
    /// </summary>
    public sealed class SpatialButtonFeedback : MonoBehaviour,
        IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
    {
        private const float RepeatDelay = 0.45f;
        private const float RepeatInterval = 0.08f;
        private static AudioClip click;

        private Button button;
        private Image image;
        private TextMeshProUGUI label;
        private Color normal, hover, pressed;
        private bool repeat;
        private bool hovered, held;
        private float heldTime, nextRepeat;
        private AudioSource audioSource;

        public void Configure(Button target, Image background, TextMeshProUGUI caption, Color normalColor, Color hoverColor,
            Color pressedColor, bool repeatWhileHeld)
        {
            button = target;
            image = background;
            label = caption;
            normal = normalColor;
            hover = hoverColor;
            pressed = pressedColor;
            repeat = repeatWhileHeld;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            hovered = true;
            if (button.IsInteractable()) Haptic(eventData, 0.08f, 0.01f);
        }

        public void OnPointerExit(PointerEventData eventData) => hovered = held = false;

        public void OnPointerDown(PointerEventData eventData)
        {
            FocusRing.KeyboardActive = false;
            if (!button.IsInteractable()) return;
            held = true;
            heldTime = 0;
            nextRepeat = RepeatDelay;
            Haptic(eventData, 0.3f, 0.025f);
            PlayClick();
        }

        public void OnPointerUp(PointerEventData eventData) => held = false;

        private void Update()
        {
            bool enabled = button.IsInteractable();
            if (!enabled) held = false;
            bool focused = FocusRing.ShowsFor(gameObject);
            // Focus shows as the FocusRing around the button; tinting the fill as well made white labels hard to read.
            // Ghost buttons stay transparent; every other kind turns neutral grey so it cannot look clickable.
            var color = !enabled ? (normal.a < 0.01f ? normal : ChalkLessTheme.ControlDisabled) : held ? pressed
                : hovered || focused ? hover : normal;
            float ease = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 24);
            image.color = Color.Lerp(image.color, color, ease);
            label.color = !enabled ? ChalkLessTheme.TextDisabled
                : normal == ChalkLessTheme.Accent ? ChalkLessTheme.OnAccent : ChalkLessTheme.TextPrimary;
            float scale = held ? 0.98f : hovered && enabled ? ChalkLessTheme.HoverScale : 1;
            transform.localScale = Vector3.Lerp(transform.localScale, Vector3.one * scale, ease);
            if (!repeat || !held) return;
            heldTime += Time.unscaledDeltaTime;
            if (heldTime < nextRepeat) return;
            nextRepeat += RepeatInterval;
            button.onClick.Invoke();
        }

        private static void Haptic(PointerEventData eventData, float amplitude, float duration)
        {
            if (eventData is TrackedDeviceEventData tracked && tracked.interactor is Component interactor)
                interactor.GetComponentInParent<HapticImpulsePlayer>()?.SendHapticImpulse(amplitude, duration);
        }

        private void PlayClick()
        {
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                var canvas = GetComponentInParent<Canvas>();
                bool onScreen = canvas != null && canvas.rootCanvas.renderMode != RenderMode.WorldSpace;
                audioSource.spatialBlend = onScreen ? 0 : 1;
                audioSource.minDistance = 0.3f;
                audioSource.volume = 0.35f;
            }
            audioSource.PlayOneShot(click != null ? click : click = CreateClick());
        }

        // A 25 ms soft tick: a decaying 2.2 kHz sine, so no audio asset is needed.
        private static AudioClip CreateClick()
        {
            const int rate = 44100;
            int length = rate / 40;
            var samples = new float[length];
            for (int index = 0; index < length; index++)
            {
                float time = index / (float)rate;
                samples[index] = Mathf.Sin(2 * Mathf.PI * 2200 * time) * Mathf.Exp(-time * 220) * 0.6f;
            }
            var clip = AudioClip.Create("ChalkLess Click", length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}

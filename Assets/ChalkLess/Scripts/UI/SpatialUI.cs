using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ChalkLess.UI
{
    public enum ButtonKind { Primary, Secondary, Ghost }

    /// <summary>
    /// Builds world-space panels from <see cref="ChalkLessTheme"/> tokens. Positions are from the parent's top-left
    /// in millimetres (one canvas unit), so layouts read like the spec.
    /// </summary>
    public static class SpatialUI
    {
        private const int SpriteSize = 128;
        private const float SpriteRadius = SpriteSize / 2f;
        /// <summary>Width of the glass edge ring, in sprite pixels.</summary>
        private const float RingWidth = 2;
        private static Sprite rounded, ring;
        private static readonly Dictionary<int, Sprite> rings = new Dictionary<int, Sprite>();
        private static TMP_FontAsset font;

        public static Sprite Rounded => rounded != null ? rounded : rounded = CreateRoundedSprite(0);

        /// <summary>The outline of <see cref="Rounded"/> only, so a rim can sit on top of see-through glass.</summary>
        public static Sprite Ring => ring != null ? ring : ring = CreateRoundedSprite(RingWidth);

        public static TMP_FontAsset Font => font != null ? font : font =
            Resources.Load<TMP_FontAsset>("ChalkLessFont") ?? TMP_Settings.defaultFontAsset ??
            Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");

        /// <summary>A world-space panel: glass surface, hairline stroke and a fading <see cref="CanvasGroup"/>.</summary>
        /// <summary>Desktop panels are laid out on a 1080-unit-tall screen, scaled to the window.</summary>
        public const float DesktopReferenceHeight = 720;
        public const float DesktopMargin = 24;

        /// <summary>
        /// A panel: glass surface, hairline stroke and a fading <see cref="CanvasGroup"/> on its canvas root. In the
        /// headset it is a world-space canvas placed on <paramref name="anchor"/> (1 unit = 1 mm). On desktop
        /// (<paramref name="desktopCorner"/> set) it is a flat screen overlay pinned to that corner of the window, so
        /// text stays sharp and square to the viewer. Build content into the returned rect; activate the root
        /// (<c>group.gameObject</c>) when done.
        /// </summary>
        public static RectTransform Panel(string name, Transform anchor, Camera camera, Vector2 size,
            Vector3 localPosition, Quaternion localRotation, Vector2? desktopCorner, out CanvasGroup group)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasGroup),
                typeof(TrackedDeviceGraphicRaycaster), typeof(GraphicRaycaster));
            root.SetActive(false);
            var rootRect = (RectTransform)root.transform;
            rootRect.SetParent(anchor, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.additionalShaderChannels |= AdditionalCanvasShaderChannels.TexCoord1;
            var scaler = root.AddComponent<CanvasScaler>();
            var rect = (RectTransform)new GameObject("Panel", typeof(RectTransform)).transform;
            rect.SetParent(rootRect, false);
            rect.sizeDelta = size;
            rect.gameObject.AddComponent<TouchTargetLayout>();
            rect.gameObject.AddComponent<FocusRing>();
            if (desktopCorner is Vector2 corner)
            {
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.pixelPerfect = false;
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, DesktopReferenceHeight);
                scaler.matchWidthOrHeight = 1;
                rect.anchorMin = rect.anchorMax = rect.pivot = corner;
                rect.anchoredPosition = new Vector2(corner.x < 0.5f ? DesktopMargin : -DesktopMargin,
                    corner.y < 0.5f ? DesktopMargin : -DesktopMargin);
            }
            else
            {
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = camera;
                scaler.dynamicPixelsPerUnit = 4;
                rootRect.localPosition = localPosition;
                rootRect.localRotation = localRotation;
                rootRect.localScale = Vector3.one * ChalkLessTheme.CanvasScale;
                rootRect.sizeDelta = size;
            }
            // The surface is see-through glass, so the shadow only peeks out below it and the rim is drawn on top
            // as a ring: a full-size layer underneath would tint the whole panel.
            Box(rect, "Shadow", 0, ChalkLessTheme.ShadowOffset, size.x, size.y, ChalkLessTheme.MaterialShadow, ChalkLessTheme.PanelRadius);
            Box(rect, "Surface", 0, 0, size.x, size.y, ChalkLessTheme.MaterialRegular, ChalkLessTheme.PanelRadius);
            Outline(rect, "Edge", 0, 0, size.x, size.y, ChalkLessTheme.MaterialEdge, ChalkLessTheme.PanelRadius);
            group = root.GetComponent<CanvasGroup>();
            EnsureEventSystem(anchor);
            return rect;
        }

        /// <summary>Screen pixels per desktop panel unit for the current window.</summary>
        public static float DesktopScale => Screen.height / DesktopReferenceHeight;

        // The workspace camera renders only the table viewport. Paint the UI column every
        // frame so a panel that has faded out leaves no pixels from the previous screen.
        public static RectTransform CreateDesktopSidebar(Transform anchor)
        {
            var sidebar = new GameObject("Workspace sidebar", typeof(RectTransform), typeof(Canvas));
            sidebar.transform.SetParent(anchor, false);
            var canvas = sidebar.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -100;
            var fill = Node((RectTransform)sidebar.transform, "Background", 0, 0, 0, 0);
            fill.anchorMin = Vector2.zero;
            fill.sizeDelta = Vector2.zero;
            fill.anchoredPosition = Vector2.zero;
            var image = fill.gameObject.AddComponent<Image>();
            image.color = ChalkLessTheme.Inset;
            image.raycastTarget = false;
            return fill;
        }

        public static void EnsureEventSystem(Transform anchor)
        {
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>()) return;
            var events = new GameObject("Workspace Input", typeof(EventSystem), typeof(XRUIInputModule));
            events.transform.SetParent(anchor, false);
        }

        public static RectTransform Node(RectTransform parent, string name, float x, float y, float width, float height)
        {
            var child = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)child.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x + width / 2, -y - height / 2);
            return rect;
        }

        /// <summary>A rounded rectangle. A radius of half the height or more draws a pill.</summary>
        public static Image Box(RectTransform parent, string name, float x, float y, float width, float height, Color color, float radius)
        {
            var image = Node(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = Rounded;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = SpriteRadius / Mathf.Max(0.5f, Mathf.Min(radius, Mathf.Min(width, height) / 2));
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A rounded outline, about 1.5 mm wide at a 24 mm radius, with a see-through middle.</summary>
        public static Image Outline(RectTransform parent, string name, float x, float y, float width, float height, Color color, float radius)
        {
            var image = Box(parent, name, x, y, width, height, color, radius);
            image.sprite = Ring;
            image.fillCenter = false;
            return image;
        }

        /// <summary>The corner radius a <see cref="Box"/> was drawn with.</summary>
        public static float RadiusOf(RectTransform box)
        {
            float half = Mathf.Min(box.rect.width, box.rect.height) / 2;
            return box.TryGetComponent<Image>(out var image) && image.type == Image.Type.Sliced
                ? Mathf.Min(half, SpriteRadius / image.pixelsPerUnitMultiplier) : 0;
        }

        /// <summary>Gives an outline a corner radius and a line width, both in canvas units (mm).</summary>
        public static void ShapeRing(Image image, float radius, float lineWidth)
        {
            // The sprite scales with the radius, so each radius needs its own line width in sprite pixels.
            int pixels = Mathf.Clamp(Mathf.RoundToInt(lineWidth / radius * SpriteRadius), 1, SpriteSize / 2 - 2);
            if (!rings.TryGetValue(pixels, out var sprite) || sprite == null)
                rings[pixels] = sprite = CreateRoundedSprite(pixels);
            image.sprite = sprite;
            image.pixelsPerUnitMultiplier = SpriteRadius / radius;
        }

        public static TextMeshProUGUI Text(RectTransform parent, string text, float x, float y, float width, float height,
            float size, Color color, FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.MidlineLeft)
        {
            var label = Node(parent, "Text", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = Font;
            label.fontSize = size;
            label.fontStyle = style;
            label.color = color;
            label.alignment = align;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.overflowMode = TextOverflowModes.Truncate;
            label.raycastTarget = false;
            label.text = text;
            return label;
        }

        public static Button Button(RectTransform parent, string caption, float x, float y, float width, float height,
            ButtonKind kind, Action onClick, bool repeatWhileHeld = false, float fontSize = ChalkLessTheme.Label,
            float? cornerRadius = null)
        {
            var (normal, hover, pressed) = kind switch
            {
                ButtonKind.Primary => (ChalkLessTheme.Accent, ChalkLessTheme.AccentHover, ChalkLessTheme.AccentPressed),
                ButtonKind.Secondary => (ChalkLessTheme.Control, ChalkLessTheme.ControlHover, ChalkLessTheme.ControlPressed),
                _ => (new Color(1, 1, 1, 0), ChalkLessTheme.GhostHover, ChalkLessTheme.GhostPressed)
            };
            var image = Box(parent, caption, x, y, width, height, normal, cornerRadius ?? height / 2);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = image;
            button.onClick.AddListener(() => onClick());
            var label = Text((RectTransform)image.transform, caption, 0, 0, width, height, fontSize,
                ChalkLessTheme.TextPrimary, FontStyles.Bold, TextAlignmentOptions.Center);
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var feedback = image.gameObject.AddComponent<SpatialButtonFeedback>();
            feedback.Configure(button, image, label, normal, hover, pressed, repeatWhileHeld);
            return button;
        }

        /// <summary>Segmented step progress: one rounded tick per step, filled up to and including the current one.</summary>
        public static Image[] Progress(RectTransform parent, int count, float x, float y, float width, float height = 4)
        {
            var ticks = new Image[count];
            float gap = 4;
            float tick = (width - gap * (count - 1)) / Mathf.Max(1, count);
            for (int index = 0; index < count; index++)
                ticks[index] = Box(parent, "Tick", x + index * (tick + gap), y, tick, height, ChalkLessTheme.Control, height / 2);
            return ticks;
        }

        public static void SetProgress(Image[] ticks, int current)
        {
            for (int index = 0; index < ticks.Length; index++)
                ticks[index].color = index < current ? ChalkLessTheme.TextSecondary
                    : index == current ? ChalkLessTheme.Accent : ChalkLessTheme.Control;
        }

        /// <summary>Fades a panel's group in or out; returns whether it is (becoming) visible.</summary>
        public static void Fade(CanvasGroup group, bool visible)
        {
            float target = visible ? 1 : 0;
            group.alpha = Mathf.MoveTowards(group.alpha, target, Time.unscaledDeltaTime / ChalkLessTheme.Fade);
            group.interactable = visible;
            group.blocksRaycasts = visible;
        }

        /// <param name="ringWidth">Line width in sprite pixels, or 0 for a filled shape.</param>
        private static Sprite CreateRoundedSprite(float ringWidth)
        {
            var texture = new Texture2D(SpriteSize, SpriteSize, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontSave
            };
            var pixels = new Color32[SpriteSize * SpriteSize];
            for (int y = 0; y < SpriteSize; y++)
            for (int x = 0; x < SpriteSize; x++)
            {
                float dx = Mathf.Max(0, Mathf.Abs(x + 0.5f - SpriteRadius) - 0.5f);
                float dy = Mathf.Max(0, Mathf.Abs(y + 0.5f - SpriteRadius) - 0.5f);
                float distance = Mathf.Sqrt(dx * dx + dy * dy);
                float inside = Mathf.Clamp01(SpriteRadius - 1 - distance + 0.5f);
                if (ringWidth > 0) inside *= 1 - Mathf.Clamp01(SpriteRadius - 1 - ringWidth - distance + 0.5f);
                byte alpha = (byte)(inside * 255);
                pixels[y * SpriteSize + x] = new Color32(255, 255, 255, alpha);
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            float border = SpriteRadius - 1;
            var sprite = Sprite.Create(texture, new Rect(0, 0, SpriteSize, SpriteSize), new Vector2(0.5f, 0.5f), 100, 0,
                SpriteMeshType.FullRect, new Vector4(border, border, border, border));
            sprite.hideFlags = HideFlags.DontSave;
            return sprite;
        }
    }
}

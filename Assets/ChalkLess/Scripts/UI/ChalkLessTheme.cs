using UnityEngine;

namespace ChalkLess.UI
{
    /// <summary>
    /// Design tokens for ChalkLess panels, following PICO OS 6 Cloud Crystal roles (see docs/design/cloud-crystal.md):
    /// three glass material levels, one ChalkLess accent with a readable foreground on it, and explicit control states.
    /// PICO documents the roles but not universal hex, opacity or blur values for a Unity canvas, so the colours here
    /// are ChalkLess choices, checked for contrast by ChalkLessThemeTests. Pattern guide colours are separate: cut and
    /// stitch lines stay bright and opaque on fabric, never glass.
    /// World-space canvases use <see cref="CanvasScale"/> so one canvas unit is one millimetre.
    /// </summary>
    public static class ChalkLessTheme
    {
        public const float CanvasScale = 0.001f;

        // ---- Cloud Crystal materials (panel backings, lightest to densest) ----
        /// <summary>Base surface of a panel or toolbar: tinted glass that lets the room show through a little.</summary>
        public static readonly Color MaterialRegular = Hex(0x1E242C, 0.88f);
        /// <summary>Large floating sheets, dialogs and menus, and warnings shown over other content.</summary>
        public static readonly Color MaterialThick = Hex(0x1A1F26, 0.94f);
        /// <summary>Small floating containers such as hints and badges.</summary>
        public static readonly Color MaterialThickest = Hex(0x15191F, 0.97f);
        /// <summary>The quiet light rim that separates glass from the room.</summary>
        public static readonly Color MaterialEdge = new Color(1, 1, 1, 0.16f);
        public static readonly Color MaterialShadow = new Color(0, 0, 0, 0.22f);
        /// <summary>Inset wells inside a panel: input boxes, rows, keys.</summary>
        public static readonly Color Inset = Hex(0x13171C, 0.92f);

        // ---- Controls (resting, targeted, pressed, disabled) ----
        public static readonly Color Control = Hex(0x343C47);
        public static readonly Color ControlHover = Hex(0x434D5A);
        public static readonly Color ControlPressed = Hex(0x262C35);
        /// <summary>Fill for any disabled button, whatever its kind, so a disabled primary never reads as the accent.</summary>
        public static readonly Color ControlDisabled = Hex(0x252B33);
        public static readonly Color GhostHover = new Color(1, 1, 1, 0.10f);
        public static readonly Color GhostPressed = new Color(1, 1, 1, 0.05f);

        // ---- Accent (one per area, for the action that commits, e.g. Lock) ----
        public static readonly Color Accent = Hex(0x0B7A70);
        public static readonly Color AccentHover = Hex(0x0C8076);
        public static readonly Color AccentPressed = Hex(0x07625A);
        public static readonly Color OnAccent = Hex(0xFFFFFF);
        /// <summary>Keyboard and gaze focus: a bright accent tint that reads on glass and on the accent itself.</summary>
        public static readonly Color Focus = Hex(0x5FE0D2);

        // ---- Text ----
        public static readonly Color TextPrimary = Hex(0xF5F6F7);
        public static readonly Color TextSecondary = Hex(0xB9C3CE);
        public static readonly Color TextDisabled = new Color(1, 1, 1, 0.32f);

        // ---- Status (always paired with words such as "Alignment locked") ----
        public static readonly Color Positive = Hex(0x31A24C);
        public static readonly Color Warning = Hex(0xF7B928);
        public static readonly Color WarningSurface = Hex(0x3A2F12, 0.95f);
        public static readonly Color Critical = Hex(0xF0284A);

        // ---- Older names, kept so panels can move to the roles above one at a time ----
        public static readonly Color Surface = MaterialRegular;
        public static readonly Color SurfaceStroke = MaterialEdge;
        public static readonly Color SurfaceRaised = Control;
        public static readonly Color SurfaceRaisedHover = ControlHover;
        public static readonly Color SurfaceSunken = Inset;
        public static readonly Color SurfaceDisabled = ControlDisabled;
        public static readonly Color Primary = Accent;
        public static readonly Color PrimaryHover = AccentHover;
        public static readonly Color PrimaryPressed = AccentPressed;

        // ---- Pattern guides (unlit lines drawn on fabric in passthrough) ----
        public static readonly Color GuideActive = Hex(0x47A5FF);
        public static readonly Color GuideStitch = Hex(0xF5F6F7);
        public static readonly Color GuideDone = new Color(0.55f, 0.57f, 0.60f, 0.55f);
        public static readonly Color GuideUpcoming = new Color(0.66f, 0.68f, 0.71f, 0.85f);
        public static readonly Color GuideMeasure = Hex(0x45BD62);
        /// <summary>Transfer marks (fold brackets, grainlines): chalked, never cut.</summary>
        public static readonly Color GuideMark = Hex(0xF7B928);

        public readonly struct GuidePalette
        {
            public readonly Color Active, Stitch, Done, Upcoming, Measure, Mark;

            public GuidePalette(Color active, Color stitch, Color done, Color upcoming, Color measure, Color mark)
            {
                Active = active;
                Stitch = stitch;
                Done = done;
                Upcoming = upcoming;
                Measure = measure;
                Mark = mark;
            }
        }

        public static readonly GuidePalette[] FabricPalettes = {
            new GuidePalette(GuideActive, GuideStitch, GuideDone, GuideUpcoming, GuideMeasure, GuideMark),
            new GuidePalette(Hex(0x00358A), Hex(0x432948), Hex(0x465266, .70f),
                Hex(0x263446, .90f), Hex(0x005937), Hex(0x742A00)),
            new GuidePalette(Hex(0x7DEEFF), Color.white, Hex(0xA4B9C6, .75f),
                Hex(0xCEDFE8), Hex(0x93FFC1), Hex(0xFFE588))
        };

        // ---- Shape (mm) ----
        /// <summary>PICO system windows have 32 dp corners; on the ChalkLess type scale that is 34 mm.</summary>
        public const float PanelRadius = 32 * TypeScale;
        /// <summary>The shadow sits this far below the panel. PICO documents no shadow values; this is a ChalkLess choice.</summary>
        public const float ShadowOffset = 4;
        public const float CardRadius = 14;
        public const float Padding = 24;
        public const float Gap = 8;
        public const float ButtonHeight = 48;
        public const float CompactButtonHeight = 40;
        /// <summary>
        /// PICO's interactive hotspot is 56 x 56 dp. On the ChalkLess type scale (17/16 mm per sp) that is 59.5 mm.
        /// Buttons keep their drawn size; <see cref="TouchTargetLayout"/> widens their hit area toward this.
        /// </summary>
        public const float TouchTarget = 56 * TypeScale;

        // ---- Type (TMP font size in mm on a world canvas) ----
        // PICO's scale is in sp: Headline/Large 24, Title/Large 20, Body/Large 16, Label/Large 14, Body/Small 12, and
        // 12 sp is the recommended minimum. sp does not convert straight to mm, so ChalkLess keeps PICO's hierarchy and
        // anchors it on the body size already tested at the table edge (17 mm), i.e. every size is PICO sp x 17/16.
        public const float TypeScale = 17f / 16f;
        public const float Headline = 26;   // 24 sp: panel titles
        public const float TitleSize = 21;  // 20 sp: section headings, the assistant's question
        public const float Body = 17;       // 16 sp: instructions
        public const float Label = 15;      // 14 sp: button labels (bold)
        public const float Small = 13;      // 12 sp: secondary notes, overlines, badges. Nothing smaller.
        public const float MinText = Small;

        // Older names, kept so panels move over one at a time.
        public const float Title = Headline;
        public const float Caption = Small;
        public const float Overline = Small;

        // ---- Motion (seconds). PICO: small feedback under 300 ms. ----
        public const float Fade = 0.18f;
        public const float HoverScale = 1.03f;

        public static Color Hex(int rgb, float alpha = 1) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);

        /// <summary>WCAG relative luminance of an opaque colour (alpha ignored).</summary>
        public static float Luminance(Color color)
        {
            static float Channel(float c) => c <= 0.03928f ? c / 12.92f : Mathf.Pow((c + 0.055f) / 1.055f, 2.4f);
            return 0.2126f * Channel(color.r) + 0.7152f * Channel(color.g) + 0.0722f * Channel(color.b);
        }

        /// <summary>WCAG contrast ratio between two opaque colours, from 1 to 21.</summary>
        public static float Contrast(Color a, Color b)
        {
            float la = Luminance(a), lb = Luminance(b);
            return (Mathf.Max(la, lb) + 0.05f) / (Mathf.Min(la, lb) + 0.05f);
        }

        /// <summary>A translucent colour laid over an opaque background, as the eye sees it.</summary>
        public static Color Over(Color top, Color background) =>
            new Color(Mathf.Lerp(background.r, top.r, top.a), Mathf.Lerp(background.g, top.g, top.a),
                Mathf.Lerp(background.b, top.b, top.a), 1);
    }
}

using UnityEngine;

namespace ChalkLess.UI
{
    /// <summary>
    /// Design tokens following Meta Horizon OS spatial design: a dark, slightly translucent glass surface,
    /// Meta blue for the one primary action, pill buttons, and sizes in millimetres at the panel's viewing distance.
    /// World-space canvases use <see cref="CanvasScale"/> so one canvas unit is one millimetre.
    /// </summary>
    public static class ChalkLessTheme
    {
        public const float CanvasScale = 0.001f;

        // ---- Colour ----
        public static readonly Color Surface = Hex(0x19212B, 0.98f);
        public static readonly Color SurfaceStroke = Hex(0x64758A, 0.7f);
        public static readonly Color SurfaceRaised = Hex(0x303C4B);
        public static readonly Color SurfaceRaisedHover = Hex(0x405167);
        public static readonly Color SurfaceSunken = Hex(0x141B24);
        /// <summary>Fill for any disabled button, whatever its kind, so a disabled primary never reads as blue.</summary>
        public static readonly Color SurfaceDisabled = Hex(0x232C37);
        public static readonly Color Primary = Hex(0x0064E0);
        public static readonly Color PrimaryHover = Hex(0x1A7CF5);
        public static readonly Color PrimaryPressed = Hex(0x0050B4);
        public static readonly Color TextPrimary = Hex(0xF5F6F7);
        public static readonly Color TextSecondary = Hex(0xB9C6D5);
        public static readonly Color TextDisabled = new Color(1, 1, 1, 0.32f);
        public static readonly Color Positive = Hex(0x31A24C);
        public static readonly Color Warning = Hex(0xF7B928);
        public static readonly Color WarningSurface = Hex(0x3A2F12, 0.95f);
        public static readonly Color Critical = Hex(0xF0284A);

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
        public const float PanelRadius = 24;
        public const float CardRadius = 14;
        public const float Padding = 24;
        public const float Gap = 8;
        public const float ButtonHeight = 48;
        public const float CompactButtonHeight = 40;

        // ---- Type (mm cap-to-descender) ----
        public const float Overline = 12;
        public const float Caption = 14;
        public const float Body = 17;
        public const float Label = 17;
        public const float Title = 26;

        // ---- Motion (seconds) ----
        public const float Fade = 0.18f;
        public const float HoverScale = 1.03f;

        public static Color Hex(int rgb, float alpha = 1) =>
            new Color(((rgb >> 16) & 0xFF) / 255f, ((rgb >> 8) & 0xFF) / 255f, (rgb & 0xFF) / 255f, alpha);
    }
}

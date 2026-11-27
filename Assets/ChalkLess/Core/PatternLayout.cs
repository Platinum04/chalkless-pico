using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    /// <summary>
    /// How a cut layout sits on the stand-in fabric: quarter turns, a left-right mirror, and an offset of the
    /// layout's centre from the fabric's centre. All values are in cm on the 2D drafting axes (X right, Y down).
    /// </summary>
    public readonly struct LayoutPlacement : IEquatable<LayoutPlacement>
    {
        public static readonly LayoutPlacement Identity = default;

        /// <summary>Quarter turns, 0–3. Each one maps (x, y) to (y, width - x).</summary>
        public int QuarterTurns { get; }
        /// <summary>Mirror across the vertical centre line, applied after the turns.</summary>
        public bool Mirrored { get; }
        public double OffsetXCm { get; }
        public double OffsetYCm { get; }

        public LayoutPlacement(int quarterTurns, bool mirrored, double offsetXCm, double offsetYCm)
        {
            QuarterTurns = ((quarterTurns % 4) + 4) % 4;
            Mirrored = mirrored;
            OffsetXCm = offsetXCm;
            OffsetYCm = offsetYCm;
        }

        public bool IsSideways => QuarterTurns % 2 == 1;
        public LayoutPlacement WithTurns(int quarterTurns) => new LayoutPlacement(quarterTurns, Mirrored, OffsetXCm, OffsetYCm);
        public LayoutPlacement WithMirror(bool mirrored) => new LayoutPlacement(QuarterTurns, mirrored, OffsetXCm, OffsetYCm);
        public LayoutPlacement WithOffset(double x, double y) => new LayoutPlacement(QuarterTurns, Mirrored, x, y);

        public bool Equals(LayoutPlacement other) => QuarterTurns == other.QuarterTurns && Mirrored == other.Mirrored &&
            OffsetXCm.Equals(other.OffsetXCm) && OffsetYCm.Equals(other.OffsetYCm);
        public override bool Equals(object obj) => obj is LayoutPlacement other && Equals(other);
        public override int GetHashCode() => (QuarterTurns, Mirrored, OffsetXCm, OffsetYCm).GetHashCode();
    }

    /// <summary>Turns, mirrors and positions a <see cref="PatternDraft"/> on the stand-in fabric.</summary>
    public static class PatternLayout
    {
        /// <summary>
        /// The placement a fresh draft starts with: unturned when it fits, otherwise a quarter turn when that fits.
        /// Returns null when neither orientation fits the fabric.
        /// </summary>
        public static LayoutPlacement? AutoFit(PatternDraft draft, FabricSize? fabric = null)
        {
            if (draft == null) throw new ArgumentNullException(nameof(draft));
            var piece = fabric ?? FabricSize.StandIn;
            if (piece.Fits(draft.WidthCm, draft.LengthCm)) return LayoutPlacement.Identity;
            if (piece.Fits(draft.LengthCm, draft.WidthCm)) return LayoutPlacement.Identity.WithTurns(1);
            return null;
        }

        /// <summary>True when the draft, turned as <paramref name="placement"/> says, fits the fabric.</summary>
        public static bool Fits(PatternDraft draft, LayoutPlacement placement, FabricSize? fabric = null)
        {
            var (width, length) = Footprint(draft, placement.QuarterTurns);
            return (fabric ?? FabricSize.StandIn).Fits(width, length);
        }

        /// <summary>The next quarter turn after the current one that still fits, or the current turn if none does.</summary>
        public static LayoutPlacement Rotate(PatternDraft draft, LayoutPlacement placement, FabricSize? fabric = null)
        {
            for (int step = 1; step < 4; step++)
            {
                var turned = placement.WithTurns(placement.QuarterTurns + step);
                if (Fits(draft, turned, fabric)) return Clamp(draft, turned, fabric);
            }
            return placement;
        }

        /// <summary>Moves the layout by the given amount, keeping it on the fabric.</summary>
        public static LayoutPlacement Nudge(PatternDraft draft, LayoutPlacement placement, double dxCm, double dyCm,
            FabricSize? fabric = null) =>
            Clamp(draft, placement.WithOffset(placement.OffsetXCm + dxCm, placement.OffsetYCm + dyCm), fabric);

        /// <summary>Limits the offset so the turned layout stays inside the fabric. Centres an axis that cannot move.</summary>
        public static LayoutPlacement Clamp(PatternDraft draft, LayoutPlacement placement, FabricSize? fabric = null)
        {
            var piece = fabric ?? FabricSize.StandIn;
            var (width, length) = Footprint(draft, placement.QuarterTurns);
            double slackX = Math.Max(0, (piece.WidthCm - width) / 2);
            double slackY = Math.Max(0, (piece.LengthCm - length) / 2);
            return placement.WithOffset(Math.Max(-slackX, Math.Min(slackX, placement.OffsetXCm)),
                Math.Max(-slackY, Math.Min(slackY, placement.OffsetYCm)));
        }

        /// <summary>Width and length of the layout after the given number of quarter turns.</summary>
        public static (double WidthCm, double LengthCm) Footprint(PatternDraft draft, int quarterTurns)
        {
            if (draft == null) throw new ArgumentNullException(nameof(draft));
            return quarterTurns % 2 == 0 ? (draft.WidthCm, draft.LengthCm) : (draft.LengthCm, draft.WidthCm);
        }

        /// <summary>
        /// Returns the draft turned and mirrored as <paramref name="placement"/> says. Points stay in the layout's own
        /// 0..width, 0..length box; the offset is not baked in, so the View adds it when converting to metres.
        /// </summary>
        public static PatternDraft Apply(PatternDraft draft, LayoutPlacement placement)
        {
            if (draft == null) throw new ArgumentNullException(nameof(draft));
            double width = draft.WidthCm, length = draft.LengthCm;
            var cuts = draft.CutSteps;
            var stitches = draft.StitchSteps;
            for (int turn = 0; turn < placement.QuarterTurns; turn++)
            {
                cuts = Turn(cuts, width);
                stitches = Turn(stitches, width);
                (width, length) = (length, width);
            }
            if (placement.Mirrored)
            {
                cuts = Mirror(cuts, width);
                stitches = Mirror(stitches, width);
            }
            return new PatternDraft(width, length, cuts, stitches, draft.FitWarning, Apply(draft.PieceLabels, draft, placement));
        }

        /// <summary>Moves marks made for <paramref name="draft"/> the same way <see cref="Apply"/> moves its lines.</summary>
        public static PatternMark[] Apply(PatternMark[] marks, PatternDraft draft, LayoutPlacement placement)
        {
            if (marks == null) throw new ArgumentNullException(nameof(marks));
            if (draft == null) throw new ArgumentNullException(nameof(draft));
            double width = draft.WidthCm, length = draft.LengthCm;
            var result = marks;
            for (int turn = 0; turn < placement.QuarterTurns; turn++)
            {
                double w = width;
                result = result.Select(mark => mark.Map(p => (p.Item2, w - p.Item1), d => (d.Item2, -d.Item1))).ToArray();
                (width, length) = (length, width);
            }
            if (placement.Mirrored)
            {
                double w = width;
                result = result.Select(mark => mark.Map(p => (w - p.Item1, p.Item2), d => (-d.Item1, d.Item2))).ToArray();
            }
            return result;
        }

        /// <summary>One quarter turn of every path: (x, y) to (y, width - x).</summary>
        internal static Point[][][] Turn(Point[][][] steps, double width) => Map(steps, point => (point.Item2, width - point.Item1));

        internal static Point[][][] Mirror(Point[][][] steps, double width) => Map(steps, point => (width - point.Item1, point.Item2));

        private static Point[][][] Map(Point[][][] steps, Func<Point, Point> map) =>
            steps.Select(group => group.Select(path => path.Select(map).ToArray()).ToArray()).ToArray();
    }
}

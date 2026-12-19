using System;
using System.Collections.Generic;

namespace ChalkLess.Core
{
    /// <summary>An axis-aligned rectangle on a panel, in panel millimetres. Y grows downward.</summary>
    public readonly struct PanelRect
    {
        public double X { get; }
        public double Y { get; }
        public double Width { get; }
        public double Height { get; }

        public PanelRect(double x, double y, double width, double height)
        {
            X = x;
            Y = y;
            Width = width;
            Height = height;
        }

        public double Right => X + Width;
        public double Bottom => Y + Height;

        public bool Overlaps(PanelRect other) =>
            X < other.Right && other.X < Right && Y < other.Bottom && other.Y < Bottom;

        public override string ToString() => $"({X:0.#}, {Y:0.#}, {Width:0.#} x {Height:0.#})";
    }

    /// <summary>How far a control's hit area reaches past its visible edges on each side, in panel millimetres.</summary>
    public readonly struct TouchMargin
    {
        public double Left { get; }
        public double Top { get; }
        public double Right { get; }
        public double Bottom { get; }

        public TouchMargin(double left, double top, double right, double bottom)
        {
            Left = left;
            Top = top;
            Right = right;
            Bottom = bottom;
        }

        public PanelRect Apply(PanelRect visible) =>
            new PanelRect(visible.X - Left, visible.Y - Top, visible.Width + Left + Right, visible.Height + Top + Bottom);
    }

    /// <summary>
    /// Grows each control's hit area toward PICO's recommended interactive hotspot (56 x 56 dp) without changing what
    /// is drawn. A hit area never takes more than half the gap to a neighbouring control, so two hit areas never
    /// overlap and a pinch or poke always lands on exactly one control.
    /// </summary>
    public static class TouchTargets
    {
        public static TouchMargin[] Expand(IReadOnlyList<PanelRect> visible, double minSize)
        {
            if (visible == null) throw new ArgumentNullException(nameof(visible));
            if (minSize <= 0) throw new ArgumentOutOfRangeException(nameof(minSize));
            var margins = new TouchMargin[visible.Count];
            for (int index = 0; index < visible.Count; index++)
            {
                var rect = visible[index];
                double grow = Math.Max(0, (minSize - rect.Width) / 2);
                double left = grow, right = grow;
                grow = Math.Max(0, (minSize - rect.Height) / 2);
                double top = grow, bottom = grow;
                for (int other = 0; other < visible.Count; other++)
                {
                    if (other == index) continue;
                    var neighbour = visible[other];
                    // Gaps between the visible edges; negative means the two already overlap on that axis.
                    double gapX = Math.Max(neighbour.X - rect.Right, rect.X - neighbour.Right);
                    double gapY = Math.Max(neighbour.Y - rect.Bottom, rect.Y - neighbour.Bottom);
                    if (gapX < 0 && gapY < 0) continue;
                    // Both controls of a pair pick the same axis, so each keeps to its half of that gap.
                    if (gapX >= gapY)
                    {
                        if (neighbour.X >= rect.Right) right = Math.Min(right, gapX / 2);
                        else left = Math.Min(left, gapX / 2);
                    }
                    else
                    {
                        if (neighbour.Y >= rect.Bottom) bottom = Math.Min(bottom, gapY / 2);
                        else top = Math.Min(top, gapY / 2);
                    }
                }
                margins[index] = new TouchMargin(left, top, right, bottom);
            }
            return margins;
        }
    }
}

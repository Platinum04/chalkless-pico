using System;
using System.Collections.Generic;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    public enum MarkKind { Fold, Grain, Piece, Notch }


    /// <summary>
    /// A transfer mark drawn with a guide step but never cut: polylines in cm on the drafting axes, plus a label
    /// anchored at <see cref="LabelAt"/> that reads along <see cref="LabelDirection"/> (a unit vector).
    /// </summary>
    public sealed class PatternMark
    {
        public MarkKind Kind { get; }
        public int Step { get; }
        public Point[][] Paths { get; }
        public string Label { get; }
        public Point LabelAt { get; }
        public Point LabelDirection { get; }

        public PatternMark(MarkKind kind, int step, Point[][] paths, string label, Point labelAt, Point labelDirection)
        {
            Kind = kind;
            Step = step;
            Paths = paths ?? throw new ArgumentNullException(nameof(paths));
            Label = label;
            LabelAt = labelAt;
            LabelDirection = labelDirection;
        }

        internal static PatternMark Piece(int step, string text, Point anchor, Point direction) =>
            new PatternMark(MarkKind.Piece, step, Array.Empty<Point[]>(), text, anchor, direction);

        // Keep the caption on the opposite side of the long axis from the grainline text.
        internal static PatternMark PieceOnOutline(int step, string text, Point[] outline)
        {
            double left = outline.Min(p => p.Item1), right = outline.Max(p => p.Item1);
            double top = outline.Min(p => p.Item2), bottom = outline.Max(p => p.Item2);
            bool vertical = bottom - top >= right - left;
            Point anchor = vertical
                ? (left + (right - left) * 0.25, (top + bottom) / 2)
                : ((left + right) / 2, top + (bottom - top) * 0.25);
            return Piece(step, text, anchor, vertical ? (0d, 1d) : (1d, 0d));
        }

        public PatternMark Map(Func<Point, Point> point, Func<Point, Point> direction) => new PatternMark(Kind, Step,
            Paths.Select(path => path.Select(point).ToArray()).ToArray(), Label, point(LabelAt), direction(LabelDirection));
    }

    /// <summary>
    /// Derives transfer marks from a cut layout: a "place on fold" bracket beside every fold line, and a grainline
    /// arrow on every closed piece that is not cut on a fold (the fold already fixes those pieces' grain).
    /// </summary>
    public static class PatternMarks
    {
        public const double BracketInset = 5;
        public const double ArrowHead = 1.5;
        private const double Tolerance = 1e-6;

        public static PatternMark[] For(PatternDraft draft)
        {
            if (draft == null) throw new ArgumentNullException(nameof(draft));
            var marks = new List<PatternMark>();
            var folds = draft.CutSteps.Length > 0 ? draft.CutSteps[0].Where(IsAxisLine).ToArray() : Array.Empty<Point[]>();
            var outline = draft.CutSteps.Skip(2).SelectMany(group => group).SelectMany(path => path).ToArray();
            foreach (var fold in folds)
            {
                var mark = FoldBracket(fold, outline);
                if (mark != null) marks.Add(mark);
            }
            for (int step = 2; step < draft.CutSteps.Length; step++)
            foreach (var path in draft.CutSteps[step])
            {
                if (path.Length < 4 || !Same(path[0], path[path.Length - 1])) continue;
                if (folds.Any(fold => Touches(path, fold))) continue;
                marks.Add(Grainline(step, path));
            }
            marks.AddRange(draft.PieceLabels);
            return marks.ToArray();
        }

        private static PatternMark FoldBracket(Point[] fold, Point[] outline)
        {
            bool vertical = Math.Abs(fold[0].Item1 - fold[1].Item1) < Tolerance;
            // Along = position along the fold; across = distance from it. Work in that frame, then map back.
            double across = vertical ? fold[0].Item1 : fold[0].Item2;
            double start = Math.Min(Along(fold[0], vertical), Along(fold[1], vertical));
            double end = Math.Max(Along(fold[0], vertical), Along(fold[1], vertical));
            var near = outline.Where(point => Along(point, vertical) > start && Along(point, vertical) < end)
                .Select(point => Across(point, vertical) - across).Where(offset => Math.Abs(offset) > Tolerance)
                .ToArray();
            if (near.Length == 0) return null;
            // The piece on this fold is the one touching it; a neighbouring piece's edge sits further away.
            double side = near.OrderBy(Math.Abs).First() >= 0 ? 1 : -1;
            double inset = across + side * BracketInset;
            double margin = (end - start) * 0.18;
            double top = start + margin, bottom = end - margin;
            Point P(double along, double offset) => vertical ? (offset, along) : (along, offset);
            var bracket = new[] { P(top, across), P(top, inset), P(bottom, inset), P(bottom, across) };
            Point[] Head(double along) => new[]
            {
                P(along - ArrowHead * 0.6, across + side * ArrowHead), P(along, across), P(along + ArrowHead * 0.6, across + side * ArrowHead)
            };
            return new PatternMark(MarkKind.Fold, 0, new[] { bracket, Head(top), Head(bottom) }, "PLACE ON FOLD",
                P((top + bottom) / 2, inset + side * 2.5), vertical ? (0d, 1d) : (1d, 0d));
        }

        private static PatternMark Grainline(int step, Point[] path)
        {
            double minX = path.Min(p => p.Item1), maxX = path.Max(p => p.Item1);
            double minY = path.Min(p => p.Item2), maxY = path.Max(p => p.Item2);
            double cx = (minX + maxX) / 2, cy = (minY + maxY) / 2;
            bool vertical = maxY - minY >= maxX - minX;
            double half = (vertical ? maxY - minY : maxX - minX) * 0.3;
            Point P(double along, double offset) => vertical ? (cx + offset, cy + along) : (cx + along, cy + offset);
            Point[] Head(double tip, double sign) => new[]
                { P(tip - sign * ArrowHead, -ArrowHead * 0.6), P(tip, 0), P(tip - sign * ArrowHead, ArrowHead * 0.6) };
            return new PatternMark(MarkKind.Grain, step, new[] { new[] { P(-half, 0), P(half, 0) }, Head(-half, -1), Head(half, 1) },
                "GRAIN", P(0, 2.5), vertical ? (0d, 1d) : (1d, 0d));
        }

        private static bool IsAxisLine(Point[] path) => path.Length == 2 &&
            (Math.Abs(path[0].Item1 - path[1].Item1) < Tolerance || Math.Abs(path[0].Item2 - path[1].Item2) < Tolerance);

        private static bool Touches(Point[] path, Point[] fold)
        {
            bool vertical = Math.Abs(fold[0].Item1 - fold[1].Item1) < Tolerance;
            double across = vertical ? fold[0].Item1 : fold[0].Item2;
            return path.Any(point => Math.Abs(Across(point, vertical) - across) < 1);
        }

        private static double Along(Point point, bool vertical) => vertical ? point.Item2 : point.Item1;
        private static double Across(Point point, bool vertical) => vertical ? point.Item1 : point.Item2;
        private static bool Same(Point a, Point b) => Math.Abs(a.Item1 - b.Item1) < Tolerance && Math.Abs(a.Item2 - b.Item2) < Tolerance;
    }
}

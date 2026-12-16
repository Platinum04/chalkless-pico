using System;
using System.Collections.Generic;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    public static class BubaConstruction
    {
        private const double Tolerance = 1e-6;

        private sealed class Edge
        {
            public Point Start, End, Offset;
            public double Allowance;
        }

        public static (double WidthCm, double LengthCm, Point[][][] CutSteps, Point[][][] StitchSteps)
            Prepare(Point[][][] steps, double bodyWidth, double topLength, Point sleeveCenter, double bodyAllowance = Allowances.Seam)
        {
            double back = steps[0][1][0].Item1;
            return PrepareOutline(steps, (step, line) => step == 4 ? sleeveCenter : (bodyWidth / 2 + line * back, topLength / 2),
                (step, segment) => step == 2 ? Allowances.Neckline : step == 6 || (step == 4 && segment == 17) ? Allowances.Hem : bodyAllowance);
        }

        internal static (double WidthCm, double LengthCm, Point[][][] CutSteps, Point[][][] StitchSteps)
            PrepareOutline(Point[][][] steps, Func<int, int, Point> centroid, Func<int, int, double> edgeAllowance)
        {
            var paths = new Dictionary<(int Step, int Line), Edge[]>();
            for (int step = 2; step < steps.Length; step++)
            for (int line = 0; line < steps[step].Length; line++)
            {
                var points = steps[step][line];
                bool closed = Same(points[0], points[points.Length - 1]);
                Point center = centroid(step, line);
                double area = points.Zip(points.Skip(1), Cross).Sum();
                paths[(step, line)] = points.Zip(points.Skip(1), (start, end) => (start, end))
                    .Select((pair, segment) =>
                    {
                        var delta = Subtract(pair.end, pair.start);
                        double length = Length(delta);
                        if (length < Tolerance) throw new ArgumentException("Zero-length Buba pattern edge.", nameof(steps));
                        Point normal = (delta.Item2 / length, -delta.Item1 / length);
                        var fromCenter = Subtract(Scale(Add(pair.start, pair.end), 0.5), center);
                        if (closed ? area < 0 : Dot(normal, fromCenter) < 0) normal = Scale(normal, -1);
                        double allowance = edgeAllowance(step, segment);
                        return new Edge { Start = pair.start, End = pair.end, Offset = Scale(normal, allowance), Allowance = allowance };
                    }).ToArray();
            }

            var cut = steps.Select((lines, step) => lines.Select((points, line) =>
            {
                if (step < 2) return points.ToArray();
                var edges = paths[(step, line)];
                bool closed = Same(points[0], points[points.Length - 1]);
                return points.Select((point, index) =>
                {
                    bool atEnd = index == 0 || index == edges.Length;
                    var before = index > 0 ? edges[index - 1] : closed ? edges[edges.Length - 1] : null;
                    var after = index < edges.Length ? edges[index] : closed ? edges[0] : null;
                    if (atEnd && !closed && (before ?? after).Allowance > 0)
                    {
                        var adjacent = paths.Where(path => path.Key != (step, line))
                            .SelectMany(path => new[] { path.Value[0], path.Value[path.Value.Length - 1] })
                            .FirstOrDefault(edge => edge.Allowance > 0 && (Same(edge.Start, point) || Same(edge.End, point)));
                        if (before == null) before = adjacent;
                        else after = adjacent;
                    }
                    var adjusted = before != null && after != null ? Join(point, before, after) : Add(point, (before ?? after).Offset);
                    if (atEnd && !closed && steps[0].Any(fold => Math.Abs(fold[0].Item1 - point.Item1) < Tolerance))
                        adjusted.Item1 = point.Item1;
                    // A horizontal fold (the agbada's shoulder fold) keeps its endpoints on the fold too.
                    if (atEnd && !closed && steps[0].Any(fold => Math.Abs(fold[0].Item2 - fold[1].Item2) < Tolerance &&
                            Math.Abs(fold[0].Item2 - point.Item2) < Tolerance))
                        adjusted.Item2 = point.Item2;
                    return adjusted;
                }).ToArray();
            }).ToArray()).ToArray();

            var outline = cut.Skip(2).SelectMany(lines => lines).SelectMany(points => points).ToArray();
            Point shift = (-Math.Min(0, outline.Min(point => point.Item1)), -Math.Min(0, outline.Min(point => point.Item2)));
            Point[][][] Move(Point[][][] source) => source.Select(lines => lines.Select(points =>
                points.Select(point => Add(point, shift)).ToArray()).ToArray()).ToArray();
            return (outline.Max(point => point.Item1) + shift.Item1, outline.Max(point => point.Item2) + shift.Item2,
                Move(cut), Move(steps.Select((lines, index) => index < 2 ? Array.Empty<Point[]>() : lines).ToArray()));
        }

        private static Point Join(Point point, Edge before, Edge after)
        {
            var first = Subtract(before.End, before.Start);
            var second = Subtract(after.End, after.Start);
            var average = Scale(Add(before.Offset, after.Offset), 0.5);
            double determinant = Cross(first, second);
            if (Math.Abs(determinant) < Tolerance) return Add(point, average);
            var offset = Add(before.Offset, Scale(first, Cross(Subtract(after.Offset, before.Offset), second) / determinant));
            return Add(point, Length(offset) <= 8 * Math.Max(0.1, Math.Max(before.Allowance, after.Allowance)) ? offset : average);
        }

        private static Point Add(Point left, Point right) => (left.Item1 + right.Item1, left.Item2 + right.Item2);
        private static Point Subtract(Point left, Point right) => (left.Item1 - right.Item1, left.Item2 - right.Item2);
        private static Point Scale(Point point, double factor) => (point.Item1 * factor, point.Item2 * factor);
        private static double Dot(Point left, Point right) => left.Item1 * right.Item1 + left.Item2 * right.Item2;
        private static double Cross(Point left, Point right) => left.Item1 * right.Item2 - left.Item2 * right.Item1;
        private static double Length(Point point) => Math.Sqrt(Dot(point, point));
        private static bool Same(Point left, Point right) => Length(Subtract(left, right)) < Tolerance;
    }
}

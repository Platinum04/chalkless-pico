using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    public static class PalazzoRecipe
    {
        public static PatternDraft
            Cut(double waist, double hip, double rise, double length, double hem)
        {
            double quarter = (waist + 2) / 4;
            var pieces = new[]
            {
                Leg(hip / 4 + 3, quarter, hip / 16, rise, length, hem / 2 - 1, 0),
                Leg(hip / 4 + 5, Math.Sqrt(Math.Max(0, quarter * quarter - 4)), hip / 10, rise, length, hem / 2 + 1, -2),
                new Point[] { (0, 0), (10, 0), (10, waist + 5), (0, waist + 5) }
            };
            return PrepareLays(pieces, new[] { FrontLegLabel, BackLegLabel, "Waistband · Cut 1" }, true, null);
        }

        internal const string FrontLegLabel = "Front leg · Cut 2 mirrored";
        internal const string BackLegLabel = "Back leg · Cut 2 mirrored";

        internal static PatternDraft PrepareLays(Point[][] pieces, string[] labels, bool legHemAllowance, string warning)
        {
            var cut = new Point[pieces.Length + 2][][];
            var stitch = new Point[pieces.Length + 2][][];
            cut[0] = stitch[0] = cut[1] = stitch[1] = Array.Empty<Point[]>();
            double width = 0;
            double depth = 0;
            for (int index = 0; index < pieces.Length; index++)
            {
                var piece = pieces[index];
                var outline = Offset(piece, legHemAllowance && index < 2);
                double minX = outline.Min(point => point.Item1);
                double maxX = outline.Max(point => point.Item1);
                double minY = outline.Min(point => point.Item2);
                double maxY = outline.Max(point => point.Item2);
                bool rotate = maxY - minY > StandInFabric.LengthCm;
                Point[] Place(Point[] points) => points.Append(points[0]).Select(point => rotate
                    ? (point.Item2 - (minY + maxY) / 2, (minX + maxX) / 2 - point.Item1)
                    : (point.Item1 - (minX + maxX) / 2, point.Item2 - (minY + maxY) / 2)).ToArray();
                cut[index + 2] = new[] { Place(outline) };
                stitch[index + 2] = new[] { Place(piece) };
                width = Math.Max(width, rotate ? maxY - minY : maxX - minX);
                depth = Math.Max(depth, rotate ? maxX - minX : maxY - minY);
            }
            foreach (var layout in new[] { cut, stitch })
            foreach (var group in layout)
            foreach (var path in group)
                for (int index = 0; index < path.Length; index++)
                    path[index] = (path[index].Item1 + width / 2, path[index].Item2 + depth / 2);
            var marks = labels.Select((label, index) =>
                PatternMark.PieceOnOutline(index + 2, label, cut[index + 2][0])).ToArray();
            return new PatternDraft(width, depth, cut, stitch, warning, marks);
        }

        internal static Point[] Leg(double hip, double waist, double extension, double rise, double length, double hem, double top)
        {
            double center = (hip + extension) / 2;
            return new Point[] { (hip - waist, top), (hip, 0), (hip, rise - 6) }
                .Concat(Enumerable.Range(1, 6).Select(index =>
                {
                    double angle = Math.PI * index / 12;
                    return (hip + extension * (1 - Math.Cos(angle)), rise - 6 + 6 * Math.Sin(angle));
                }))
                .Concat(new Point[] { (center + hem / 2, length), (center - hem / 2, length),
                    (Math.Min(0, center - hem / 2), rise * 0.7) }).ToArray();
        }

        private static Point[] Offset(Point[] points, bool leg)
        {
            var normals = points.Select((start, index) =>
            {
                Point end = points[(index + 1) % points.Length];
                double dx = end.Item1 - start.Item1;
                double dy = end.Item2 - start.Item2;
                double length = Math.Sqrt(dx * dx + dy * dy);
                return (X: dy / length, Y: -dx / length, Allowance: leg && index == 9 ? Allowances.Hem : Allowances.Seam);
            }).ToArray();
            return points.Select((point, index) =>
            {
                var before = normals[(index + normals.Length - 1) % normals.Length];
                var after = normals[index];
                double determinant = before.X * after.Y - before.Y * after.X;
                double x = (before.Allowance * after.Y - before.Y * after.Allowance) / determinant;
                double y = (before.X * after.Allowance - before.Allowance * after.X) / determinant;
                if (Math.Abs(determinant) < 1e-6 || x * x + y * y > 144)
                {
                    x = (before.X * before.Allowance + after.X * after.Allowance) / 2;
                    y = (before.Y * before.Allowance + after.Y * after.Allowance) / 2;
                }
                return (point.Item1 + x, point.Item2 + y);
            }).ToArray();
        }
    }
}

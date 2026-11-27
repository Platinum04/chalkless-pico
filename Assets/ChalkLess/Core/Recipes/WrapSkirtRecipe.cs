using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    public static class WrapSkirtRecipe
    {
        public static PatternDraft
            Cut(double waist, double hip, double skirtLength, double bandWidth)
        {
            const double seam = Allowances.Seam;
            const double hem = 3;
            double waistEdge = waist * 0.75 + 2;
            double hipEdge = hip * 0.75;
            double hipDepth = Math.Min(20, skirtLength / 2);
            double bandStart = skirtLength + 6;
            double bandEnd = bandStart + 2 * bandWidth;
            double slope = (hipEdge - waistEdge) / hipDepth;
            double offset = seam * Math.Sqrt(1 + slope * slope);
            double upperEdge = waistEdge - slope * seam + offset;
            double sideDepth = hipDepth - seam * slope / (1 + Math.Sqrt(1 + slope * slope));
            var cut = new Point[][][]
            {
                new[] { new Point[] { (0, -seam - 2), (0, bandEnd + seam + 2) } },
                Array.Empty<Point[]>(),
                new[] { new Point[] { (0, bandStart - seam), (waistEdge + seam, bandStart - seam), (waistEdge + seam, bandEnd + seam), (0, bandEnd + seam) } },
                new[] { new Point[] { (0, -seam), (upperEdge, -seam), (hipEdge + seam, sideDepth), (hipEdge + seam, skirtLength + hem) } },
                new[] { new Point[] { (hipEdge + seam, skirtLength + hem), (0, skirtLength + hem) } }
            };
            var stitch = new Point[][][]
            {
                Array.Empty<Point[]>(), Array.Empty<Point[]>(),
                new[] { new Point[] { (0, bandStart), (waistEdge, bandStart), (waistEdge, bandEnd), (0, bandEnd) } },
                new[] { new Point[] { (0, 0), (waistEdge, 0), (hipEdge, hipDepth), (hipEdge, skirtLength) } },
                new[] { new Point[] { (hipEdge, skirtLength), (0, skirtLength) } }
            };
            double width = Math.Max(upperEdge, Math.Max(waistEdge + seam, hipEdge + seam));
            double length = bandEnd + 2 * seam;
            bool turn = length > StandInFabric.LengthCm && width < length;
            Point[][][] Place(Point[][][] steps) => steps.Select(group => group.Select(path => path.Select(point =>
                turn ? (point.Item2 + seam, width - point.Item1) : (point.Item1, point.Item2 + seam)).ToArray()).ToArray()).ToArray();
            return new PatternDraft(turn ? length : width, turn ? width : length, Place(cut), Place(stitch), null)
                .LabelLay(2, "Waistband · Cut 1 on fold", 2)
                .LabelLay(3, "Skirt · Cut 1 on fold", 3, 4);
        }
    }
}

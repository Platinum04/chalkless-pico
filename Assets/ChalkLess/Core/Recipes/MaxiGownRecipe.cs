using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    public static class MaxiGownRecipe
    {
        public static (double WidthCm, double LengthCm, Point[][][] CutSteps, Point[][][] StitchSteps, string FitWarning)
            Cut(double neck, double shoulder, double bust, double waist, double bodiceLength, double skirtLength, double sweep)
        {
            double bustWidth = bust / 4 + 3;
            double armDepth = bust / 5 + 3;
            double waistArc = waist / 4 + 2;
            double angle = (sweep / 4 - waistArc) / skirtLength;
            if (bodiceLength <= armDepth + 0.5 || angle <= 0 || angle > Math.PI / 2)
                throw new ArgumentException("Use a bodice longer than the armhole and a skirt sweep larger than the eased waist.");

            var bodice = ALineDressRecipe.Draft(neck, shoulder, bust, waist, bodiceLength, 0, 1).StitchDraft.Take(6).ToArray();
            bodice[5][0] = new Point[] { (bustWidth, armDepth), (waistArc, bodiceLength), (0, bodiceLength) };
            var upper = ALineDressRecipe.FitFabric(BubaConstruction.PrepareOutline(bodice,
                (step, line) => (bustWidth / 2, bodiceLength / 2), (step, edge) => step == 2 ? 1 : 1.5));

            double inner = waistArc / angle;
            double outer = inner + skirtLength;
            Point At(double radius, double theta) => (radius * Math.Sin(theta), radius * Math.Cos(theta) - inner);
            var skirt = new Point[][][]
            {
                new[] { new Point[] { (0, -2), (0, skirtLength + 2) } },
                Array.Empty<Point[]>(),
                new[] { Enumerable.Range(0, 17).Select(index => At(inner, angle * index / 16)).ToArray() },
                new[] { new[] { At(inner, angle), At(outer, angle) } },
                new[] { Enumerable.Range(0, 17).Select(index => At(outer, angle * (16 - index) / 16)).ToArray() }
            };
            var lower = ALineDressRecipe.FitFabric(BubaConstruction.PrepareOutline(skirt,
                (step, line) => At((inner + outer) / 2, angle / 2), (step, edge) => step == 4 ? 3 : 1.5));
            double width = Math.Max(upper.WidthCm, lower.WidthCm);
            double length = Math.Max(upper.LengthCm, lower.LengthCm);
            Point[][][] Center(Point[][][] steps, double layWidth, double layLength) =>
                steps.Select(group => group.Select(path => path.Select(point =>
                    (point.Item1 + (width - layWidth) / 2, point.Item2 + (length - layLength) / 2)).ToArray()).ToArray()).ToArray();
            return (width, length,
                Center(upper.CutSteps, upper.WidthCm, upper.LengthCm).Concat(Center(lower.CutSteps, lower.WidthCm, lower.LengthCm).Skip(2)).ToArray(),
                Center(upper.StitchSteps, upper.WidthCm, upper.LengthCm).Concat(Center(lower.StitchSteps, lower.WidthCm, lower.LengthCm).Skip(2)).ToArray(),
                "Check bodice fit, darts and closure on a test garment. Reposition fresh folded fabric for the skirt lay.");
        }
    }
}

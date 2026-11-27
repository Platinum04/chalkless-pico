using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    public static class BubuGownRecipe
    {
        public static PatternDraft
            Cut(double neck, double shoulder, double bust, double hip, double length, double sleeve, double opening)
        {
            double neckWidth = neck / 6 + 1;
            double shoulderWidth = shoulder / 2;
            double wing = shoulderWidth + sleeve;
            double sleeveTop = 3 + sleeve * 0.12;
            double sleeveBottom = sleeveTop + opening / 2 + 3;
            double underarm = bust / 5 + 14;
            double hipWidth = Math.Max(bust / 4 + 10, hip / 4 + 8);
            double hem = hipWidth + 8;
            var neckline = Enumerable.Range(0, 13).Select(index =>
                (neckWidth * Math.Cos(Math.PI * index / 24), (neck / 6 + 3) * Math.Sin(Math.PI * index / 24))).ToArray();
            var side = Enumerable.Range(0, 13).Select(index =>
            {
                double ratio = index / 12.0;
                double remainder = 1 - ratio;
                return (remainder * remainder * wing + 2 * remainder * ratio * (hipWidth + 4) + ratio * ratio * hipWidth,
                    (1 - ratio * ratio) * sleeveBottom + ratio * ratio * underarm);
            }).Append((hem, length)).ToArray();
            var steps = new Point[][][]
            {
                new[] { new Point[] { (0, -2), (0, length + 2) } },
                Array.Empty<Point[]>(),
                new[] { neckline },
                new[] { new Point[] { (neckWidth, 0), (shoulderWidth, 3), (wing, sleeveTop) } },
                new[] { new Point[] { (wing, sleeveTop), (wing, sleeveBottom) } },
                new[] { side },
                new[] { new Point[] { (hem, length), (0, length) } }
            };
            PatternDraft placed = ALineDressRecipe.FitFabric(BubaConstruction.PrepareOutline(steps,
                (step, line) => (Math.Min(wing, hipWidth) / 2, length / 2),
                (step, edge) => step == 2 ? Allowances.Neckline : step == 6 ? Allowances.Hem : Allowances.Seam));
            return placed.LabelLay(0, "Front and back · Cut 1 each on fold", 2, 3, 4, 5, 6);
        }
    }
}

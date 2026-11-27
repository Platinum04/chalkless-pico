using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    public static class KaftanRecipe
    {
        public static PatternDraft
            Cut(double neck, double shoulder, double chest, double hip, double length, double sleeveLength,
                double arm, double slit, double placket, double? wrist)
        {
            double neckWidth = neck / 6;
            double neckDepth = neckWidth + 2;
            double shoulderWidth = shoulder / 2;
            double chestWidth = chest / 4 + 7;
            double armDepth = chest / 5 + 4;
            double hipWidth = hip / 4 + 5;
            double hipDepth = Math.Min(length - 20, armDepth + 30);
            double hemWidth = hipWidth + 4;
            var armhole = Enumerable.Range(0, 11).Select(index =>
            {
                double angle = Math.PI * index / 20;
                return (shoulderWidth + (chestWidth - shoulderWidth) * (1 - Math.Cos(angle)),
                    4 + (armDepth - 4) * Math.Sin(angle));
            }).ToArray();
            var raw = new Point[][][]
            {
                new[] { new Point[] { (0, -2), (0, length + 2) } }, Array.Empty<Point[]>(),
                new[] { Enumerable.Range(0, 13).Select(index => (neckWidth * Math.Cos(Math.PI * index / 24),
                    neckDepth * Math.Sin(Math.PI * index / 24))).ToArray() },
                new[] { new Point[] { (neckWidth, 0), (shoulderWidth, 4) } },
                new[] { armhole.Append((hipWidth, hipDepth)).Append((hemWidth, length)).ToArray() },
                new[] { new Point[] { (hemWidth, length), (0, length) } }
            };
            var body = BubaConstruction.PrepareOutline(raw, (step, line) => (Math.Min(chestWidth, hipWidth) / 2, length / 2),
                (step, edge) => step == 2 ? Allowances.Neckline : step == 5 ? Allowances.Hem : Allowances.Seam);
            var necklineEnd = body.CutSteps[2][0][12];
            body.CutSteps[1] = new[] { new[] { necklineEnd, (0d, body.StitchSteps[3][0][0].Item2 + neckDepth + placket) } };
            var fit = BubaRecipe.Draft(neck, shoulder, chest, 70, sleeveLength, arm, hip);
            var sleeve = fit.Steps[4][0];
            if (wrist.HasValue)
            {
                double span = sleeve[16].Item2;
                double inset = (span - Math.Min(arm + 6, wrist.Value + 4)) / 2;
                sleeve[17].Item2 = span - inset;
                sleeve[18].Item2 = inset;
            }
            double sleeveOrigin = sleeve.Min(point => point.Item1);
            var sleeveLay = ALineDressRecipe.FitFabric(BubaConstruction.PrepareOutline(
                new[] { Array.Empty<Point[]>(), Array.Empty<Point[]>(),
                    new[] { sleeve.Select(point => (point.Item1 - sleeveOrigin, point.Item2)).ToArray() } },
                (step, line) => (sleeveLength / 2, arm / 2), (step, edge) => edge == 17 ? Allowances.Hem : Allowances.Seam));
            var placed = ALineDressRecipe.FitFabric(body);
            double width = Math.Max(placed.WidthCm, sleeveLay.WidthCm);
            double depth = Math.Max(placed.LengthCm, sleeveLay.LengthCm);
            Point[][] Center(Point[][] paths, double layWidth, double layDepth) => paths.Select(path => path.Select(point =>
                (point.Item1 + (width - layWidth) / 2, point.Item2 + (depth - layDepth) / 2)).ToArray()).ToArray();
            Point[][][] Steps(Point[][][] groups, Point[][] sleevePaths, bool cut) =>
                new[] { groups[0], Array.Empty<Point[]>(), groups[2], cut ? groups[1] : Array.Empty<Point[]>(),
                    groups[3], sleevePaths, groups[4], groups[5] }
                .Select((group, index) => index == 5 ? Center(group, sleeveLay.WidthCm, sleeveLay.LengthCm) :
                    Center(group, placed.WidthCm, placed.LengthCm)).ToArray();
            var layout = new PatternDraft(width, depth, Steps(placed.CutSteps, sleeveLay.CutSteps[2], true),
                Steps(placed.StitchSteps, sleeveLay.StitchSteps[2], false),
                $"Front only: cut the {placket:0} cm placket. Leave the lower {slit:0} cm of each side seam open when sewing. {fit.FitWarning}");
            return layout.LabelLay(0, "Front and back · Cut 1 each on fold", 2, 4, 6, 7)
                .LabelLay(5, "Sleeve · Cut 2 mirrored", 5);
        }
    }
}

using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    public static class WrapDressRecipe
    {
        public static PatternDraft
            Cut(double neck, double shoulder, double bust, double waist, double hip, double length,
                double waistLength, double sleeveLength, double roundSleeve)
        {
            var bodice = ALineDressRecipe.Draft(neck, shoulder, bust, hip, length, 0).StitchDraft;
            double bustWidth = bust / 4 + 3;
            double armhole = bust / 5 + 3;
            double waistDepth = Math.Max(armhole + 6, waistLength);
            double hem = Math.Max(bustWidth, hip / 4 + 2) + 6;
            double neckWidth = neck / 6 + 1;
            double span = 2 * bustWidth - 4;
            var back = Enumerable.Range(0, 9).Select(index =>
            {
                double angle = (8 - index) * Math.PI / 16;
                return (neckWidth * Math.Cos(angle), 2.5 * Math.Sin(angle));
            }).Append((shoulder / 2, 4d)).Concat(bodice[4][0].Skip(1))
                .Concat(new Point[] { (waist / 4 + 3, waistDepth), (hem, length), (0, length) }).ToArray();
            var front = new Point[] { (0, length) }.Concat(bodice[4][0].Reverse()
                .Select(point => (6 + bustWidth - point.Item1, point.Item2)))
                .Concat(new Point[] { (6 + bustWidth - neckWidth, 0), (6 + span, waistDepth), (12 + span, length), (0, length) }).ToArray();
            double sleeveWidth = roundSleeve + 6;
            double cap = Math.Min(10, sleeveLength - 1);
            var sleeve = Enumerable.Range(0, 17).Select(index =>
                (cap * (1 - Math.Sin(Math.PI * index / 16)), sleeveWidth * index / 16))
                .Concat(new Point[] { (sleeveLength, sleeveWidth - 2), (sleeveLength, 2), (cap, 0) }).ToArray();
            double tieLength = (waist + 60) / 2;
            var tie = new Point[] { (0, 0), (8, 0), (8, tieLength), (0, tieLength), (0, 0) };
            var cuts = new Point[6][][];
            var stitches = new Point[6][][];
            cuts[0] = cuts[1] = stitches[0] = stitches[1] = Array.Empty<Point[]>();
            var pieces = new[] { back, front, sleeve, tie };
            var widths = new double[4];
            var lengths = new double[4];
            for (int index = 0; index < pieces.Length; index++)
            {
                var fold = index == 0 ? new[] { new Point[] { (0, -2), (0, length + 2) } } : Array.Empty<Point[]>();
                var raw = new[] { fold, Array.Empty<Point[]>(), new[] { pieces[index] } };
                var cut = ALineDressRecipe.FitFabric(BubaConstruction.PrepareOutline(raw,
                    (step, line) => (hem / 2, length / 2),
                    (step, edge) => index == 0 && edge < 8 || index == 1 && edge == 12 ? Allowances.Neckline :
                        index == 0 && edge == back.Length - 2 || index == 1 && edge == front.Length - 2 ||
                        index == 2 && edge == 17 ? Allowances.Hem : Allowances.Seam));
                cuts[index + 2] = cut.CutSteps[2];
                stitches[index + 2] = cut.StitchSteps[2];
                if (index == 0) cuts[0] = cut.CutSteps[0];
                widths[index] = cut.WidthCm;
                lengths[index] = cut.LengthCm;
            }
            double width = widths.Max();
            double depth = lengths.Max();
            for (int index = 0; index < pieces.Length; index++)
            {
                var paths = cuts[index + 2].Concat(stitches[index + 2]);
                if (index == 0) paths = paths.Concat(cuts[0]);
                foreach (var path in paths)
                    for (int point = 0; point < path.Length; point++)
                        path[point] = (path[point].Item1 + (width - widths[index]) / 2, path[point].Item2 + (depth - lengths[index]) / 2);
            }
            var captions = new[] { "Back · Cut 1 on fold", "Wrap front · Cut 2 mirrored", "Sleeve · Cut 2 mirrored", "Tie · Cut 2" };
            var labels = captions.Select((caption, index) =>
                PatternMark.PieceOnOutline(index + 2, caption, cuts[index + 2][0])).ToArray();
            return new PatternDraft(width, depth, cuts, stitches,
                "Check wrap coverage, neckline finish and sleeve fit on a test garment.", labels);
        }
    }
}

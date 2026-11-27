using System;
using System.Linq;

namespace ChalkLess.Core
{
    public static class BubaRecipe
    {
        public static PatternDraft
            Cut(double neck = 40, double shoulder = 46, double chest = 100, double topLength = 70,
                double sleeveLength = 25, double roundSleeve = 36, double hip = 104, double bodyAllowance = Allowances.Seam)
        {
            var draft = Draft(neck, shoulder, chest, topLength, sleeveLength, roundSleeve, hip);
            double bodyWidth = Math.Max(chest / 4 + 7, hip / 4 + 5);
            var cut = BubaConstruction.Prepare(draft.Steps, bodyWidth, topLength,
                (2 * (bodyWidth + 8) + sleeveLength / 2, (roundSleeve + 6) / 2), bodyAllowance);
            var folds = cut.CutSteps[0];
            (double, double) BodyLabel(int index) =>
                (folds[index][0].Item1 + bodyWidth * 0.65, (folds[index][0].Item2 + folds[index][1].Item2) / 2);
            var labels = new[]
            {
                PatternMark.Piece(0, "Front · Cut 1 on fold", BodyLabel(0), (0, 1)),
                PatternMark.Piece(0, "Back · Cut 1 on fold", BodyLabel(1), (0, 1)),
                PatternMark.PieceOnOutline(4, "Sleeve · Cut 2 mirrored", cut.CutSteps[4][0])
            };
            var marks = labels.ToList();
            var sleeve = cut.StitchSteps[4][0];
            for (int side = 0; side < 2; side++)
            {
                var arm = cut.StitchSteps[5][side].Take(11).ToArray();
                var cap = side == 0 ? sleeve.Take(9).Reverse().ToArray() : sleeve.Skip(8).Take(9).ToArray();
                double distance = Math.Min(Length(arm), Length(cap)) / 2;
                for (int tick = 0; tick <= side; tick++)
                {
                    marks.Add(Notch(5, arm, distance + tick));
                    marks.Add(Notch(4, cap, distance + tick));
                }
            }
            return new PatternDraft(cut.WidthCm, cut.LengthCm, cut.CutSteps, cut.StitchSteps, draft.FitWarning, marks.ToArray());
        }

        // Walk the stitch line from the shoulder or sleeve crown, in centimetres.
        private static PatternMark Notch(int step, (double X, double Y)[] seam, double distance)
        {
            for (int i = 1; i < seam.Length; i++)
            {
                var a = seam[i - 1];
                double dx = seam[i].X - a.X, dy = seam[i].Y - a.Y;
                double length = Math.Sqrt(dx * dx + dy * dy);
                if (length <= 0) continue;
                if (distance <= length)
                {
                    double x = a.X + dx * distance / length, y = a.Y + dy * distance / length;
                    var tick = new[] { (x - dy / length * 0.6, y + dx / length * 0.6),
                        (x + dy / length * 0.6, y - dx / length * 0.6) };
                    return new PatternMark(MarkKind.Notch, step, new[] { tick }, null, (x, y), (1, 0));
                }
                distance -= length;
            }
            throw new ArgumentOutOfRangeException(nameof(distance));
        }

        public static (double WidthCm, double LengthCm, (double X, double Y)[][][] Steps, string FitWarning)
            Draft(double neck = 40, double shoulder = 46, double chest = 100, double topLength = 70,
                double sleeveLength = 25, double roundSleeve = 36, double hip = 104)
        {
            double neckWidth = neck / 6;
            double halfShoulder = shoulder / 2;
            double chestWidth = chest / 4 + 7;
            double hipWidth = hip / 4 + 5;
            double armDepth = chest / 5 + 4;
            double back = Math.Max(chestWidth, hipWidth) + 8;
            double sleeve = 2 * back;
            double span = roundSleeve + 6;
            var armhole = Sample(10, fraction =>
                (halfShoulder + (chestWidth - halfShoulder) * (1 - Math.Cos(fraction * Math.PI / 2)),
                    4 + (armDepth - 4) * Math.Sin(fraction * Math.PI / 2)));
            double target = 2 * Length(armhole);
            double maxCap = Math.Max(0.1, sleeveLength - 1);
            double fitSpan = span;
            double cap;
            string warning = null;
            if (span > target)
            {
                cap = Math.Min(10, maxCap);
                warning = "Arm circumference and armhole conflict. Adjust measurements with a tailor.";
            }
            else
            {
                if (Length(Cap(maxCap, span)) < target)
                {
                    fitSpan = Solve(span, target, width => Length(Cap(maxCap, width)), target);
                    warning = "Short sleeve needs extra upper-arm room to match the armhole. Tailor check required.";
                }
                cap = Solve(0, maxCap, height => Length(Cap(height, fitSpan)), target);
            }
            var crown = Cap(cap, fitSpan).Select(point => (sleeve + point.X, point.Y)).ToArray();
            double inset = (fitSpan - (span - 4)) / 2;
            var sleeveLine = crown.Append((sleeve + sleeveLength, fitSpan - inset))
                .Append((sleeve + sleeveLength, inset)).Append(crown[0]).ToArray();
            var steps = new[]
            {
                Pair(new[] { (0d, -2d), (0d, topLength + 2) }, back),
                Array.Empty<(double, double)[]>(),
                new[] { Neckline(0, neckWidth, neckWidth + 2), Neckline(back, neckWidth, 2.5) },
                Pair(new[] { (neckWidth, 0d), (halfShoulder, 4d) }, back),
                new[] { sleeveLine },
                Pair(armhole.Append((hipWidth, topLength)).ToArray(), back),
                Pair(new[] { (hipWidth, topLength), (0d, topLength) }, back)
            };
            return (sleeve + sleeveLength, Math.Max(topLength, span + 2), steps, warning);
        }

        private static (double X, double Y)[] Neckline(double offset, double width, double depth) =>
            Sample(12, fraction => (offset + width * Math.Cos(fraction * Math.PI / 2), depth * Math.Sin(fraction * Math.PI / 2)));

        private static (double X, double Y)[] Cap(double height, double width) =>
            Sample(16, fraction => (height * (1 - Math.Sin(Math.PI * fraction)), width * fraction));

        private static (double X, double Y)[] Sample(int segments, Func<double, (double, double)> point) =>
            Enumerable.Range(0, segments + 1).Select(index => point((double)index / segments)).ToArray();

        private static (double, double)[][] Pair((double X, double Y)[] front, double offset) =>
            new[] { front, front.Select(point => (point.X + offset, point.Y)).ToArray() };

        private static double Length((double X, double Y)[] points) => points.Zip(points.Skip(1), (start, end) =>
            Math.Sqrt(Math.Pow(end.X - start.X, 2) + Math.Pow(end.Y - start.Y, 2))).Sum();

        private static double Solve(double low, double high, Func<double, double> measure, double target)
        {
            for (int index = 0; index < 50; index++)
            {
                double middle = (low + high) / 2;
                if (measure(middle) < target) low = middle;
                else high = middle;
            }
            return (low + high) / 2;
        }
    }
}

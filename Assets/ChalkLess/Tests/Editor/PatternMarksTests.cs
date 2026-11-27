using System.Linq;
using ChalkLess.Core;
using NUnit.Framework;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core.Tests
{
    public class PatternMarksTests
    {
        [Test]
        public void BubaGetsOneFoldBracketPerPieceOnTheInside()
        {
            var draft = BubaRecipe.Cut();
            var folds = PatternMarks.For(draft).Where(mark => mark.Kind == MarkKind.Fold).ToArray();
            Assert.That(folds, Has.Length.EqualTo(2));
            foreach (var mark in folds)
            {
                var fold = draft.CutSteps[0].OrderBy(line => System.Math.Abs(line[0].Item1 - mark.Paths[0][0].Item1)).First();
                Assert.That(mark.Paths[0][1].Item1, Is.EqualTo(fold[0].Item1 + PatternMarks.BracketInset).Within(1e-9),
                    "The bracket sits inside the piece, to the right of its fold.");
                Assert.That(mark.Step, Is.EqualTo(0));
                Assert.That(mark.Label, Is.EqualTo("PLACE ON FOLD"));
            }
        }

        [Test]
        public void SeparateLayPiecesGetAGrainlineAlongTheirLongSide()
        {
            var draft = PalazzoRecipe.Cut(70, 98, 27, 104, 80);
            var grains = PatternMarks.For(draft).Where(mark => mark.Kind == MarkKind.Grain).ToArray();
            Assert.That(grains.Select(mark => mark.Step), Is.EquivalentTo(new[] { 2, 3, 4 }));
            foreach (var mark in grains)
            {
                var piece = draft.CutSteps[mark.Step][0];
                double width = piece.Max(p => p.Item1) - piece.Min(p => p.Item1);
                double length = piece.Max(p => p.Item2) - piece.Min(p => p.Item2);
                var (start, end) = (mark.Paths[0][0], mark.Paths[0][1]);
                bool vertical = System.Math.Abs(start.Item1 - end.Item1) < 1e-9;
                Assert.That(vertical, Is.EqualTo(length >= width));
            }
        }

        [TestCase("Buba", "Front · Cut 1 on fold|Back · Cut 1 on fold|Sleeve · Cut 2 mirrored", new int[] { 0, 0, 4 })]
        [TestCase("Palazzo trousers", "Front leg · Cut 2 mirrored|Back leg · Cut 2 mirrored|Waistband · Cut 1", new int[] { 2, 3, 4 })]
        [TestCase("Joggers", "Front leg · Cut 2 mirrored|Back leg · Cut 2 mirrored|Elastic casing · Cut 1|Cuff · Cut 2", new int[] { 2, 3, 4, 5 })]
        public void PieceLabelsFollowTheirCuttingStepsAndLayout(string style, string captions, int[] steps)
        {
            var garment = GarmentCatalog.All.Single(item => item.Name == style);
            var draft = garment.Cut(garment.Defaults);
            var labels = PatternMarks.For(draft).Where(mark => mark.Kind == MarkKind.Piece).ToArray();
            Assert.That(labels.Select(mark => mark.Label), Is.EqualTo(captions.Split('|')));
            Assert.That(labels.Select(mark => mark.Step), Is.EqualTo(steps));
            var placement = new LayoutPlacement(1, true, 0, 0);
            var moved = PatternLayout.Apply(draft, placement).PieceLabels;
            for (int i = 0; i < labels.Length; i++)
            {
                var (x, y) = labels[i].LabelAt;
                Assert.That(moved[i].LabelAt, Is.EqualTo((draft.LengthCm - y, draft.WidthCm - x)));
                Assert.That(labels[i].Paths, Is.Empty);
            }
        }

        [Test]
        public void MarksTurnWithTheLayout()
        {
            var draft = BubaRecipe.Cut();
            var marks = PatternMarks.For(draft);
            var placement = new LayoutPlacement(1, true, 0, 0);
            var turned = PatternLayout.Apply(draft, placement);
            var moved = PatternLayout.Apply(marks, draft, placement);
            foreach (var point in moved.SelectMany(mark => mark.Paths).SelectMany(path => path))
            {
                Assert.That(point.Item1, Is.InRange(-1e-9, turned.WidthCm + 1e-9));
                Assert.That(point.Item2, Is.InRange(-3, turned.LengthCm + 3));
            }
            Assert.That(moved[0].LabelDirection, Is.EqualTo(((Point)(-1, 0))));
        }

        [TestCase(76, 16, 24)]
        [TestCase(100, 25, 36)]
        [TestCase(146, 48, 52)]
        public void BubaNotchesMatchByDistanceFromShoulder(double chest, double sleeveLength, double arm)
        {
            var draft = BubaRecipe.Cut(chest: chest, sleeveLength: sleeveLength, roundSleeve: arm);
            var marks = PatternMarks.For(draft).Where(m => m.Kind == MarkKind.Notch).ToArray();
            var cap = draft.StitchSteps[4][0];
            Assert.That(marks.Length, Is.EqualTo(6));
            for (int pair = 0; pair < 3; pair++)
            {
                int side = pair == 0 ? 0 : 1;
                var armhole = draft.StitchSteps[5][side].Take(11).ToArray();
                var halfCap = side == 0 ? cap.Take(9).Reverse().ToArray() : cap.Skip(8).Take(9).ToArray();
                Assert.That(DistanceAlong(armhole, marks[2 * pair].LabelAt),
                    Is.EqualTo(DistanceAlong(halfCap, marks[2 * pair + 1].LabelAt)).Within(1e-7));
            }
        }

        private static double DistanceAlong(Point[] path, Point target)
        {
            double Distance(Point a, Point b) => System.Math.Sqrt(System.Math.Pow(a.Item1 - b.Item1, 2)
                + System.Math.Pow(a.Item2 - b.Item2, 2));
            double walked = 0;
            for (int i = 1; i < path.Length; i++)
            {
                double edge = Distance(path[i - 1], path[i]);
                double partial = Distance(path[i - 1], target);
                if (System.Math.Abs(partial + Distance(target, path[i]) - edge) < 1e-8)
                    return walked + partial;
                walked += edge;
            }
            throw new System.Exception("Notch anchor lies off the stitch line.");
        }
    }
}

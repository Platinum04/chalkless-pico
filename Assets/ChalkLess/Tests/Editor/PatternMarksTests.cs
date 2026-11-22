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
    }
}

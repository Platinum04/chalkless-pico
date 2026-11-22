using System.Linq;
using ChalkLess.Core;
using NUnit.Framework;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core.Tests
{
    public class PatternLayoutTests
    {
        private static PatternDraft Box(double width, double length) => new PatternDraft(width, length,
            new[] { new[] { new Point[] { (0, 0), (width, 0), (width, length) } } },
            new[] { new[] { new Point[] { (1, 2) } } }, "note");

        private static Point[] AllPoints(PatternDraft draft) =>
            draft.CutSteps.Concat(draft.StitchSteps).SelectMany(group => group).SelectMany(path => path).ToArray();

        [Test]
        public void AutoFitKeepsALayoutThatFits() =>
            Assert.That(PatternLayout.AutoFit(Box(100, 70)), Is.EqualTo(LayoutPlacement.Identity));

        [Test]
        public void AutoFitTurnsALayoutThatOnlyFitsSideways() =>
            Assert.That(PatternLayout.AutoFit(Box(70, 120))?.QuarterTurns, Is.EqualTo(1));

        [Test]
        public void AutoFitRejectsALayoutThatFitsNeitherWay() =>
            Assert.That(PatternLayout.AutoFit(Box(160, 100)), Is.Null);

        [Test]
        public void ApplySwapsFootprintAndKeepsPointsInsideIt()
        {
            var turned = PatternLayout.Apply(Box(70, 120), new LayoutPlacement(1, false, 0, 0));
            Assert.That((turned.WidthCm, turned.LengthCm), Is.EqualTo((120d, 70d)));
            Assert.That(AllPoints(turned).All(p => p.Item1 >= 0 && p.Item1 <= 120 && p.Item2 >= 0 && p.Item2 <= 70));
            Assert.That(turned.FitWarning, Is.EqualTo("note"));
        }

        [Test]
        public void FourTurnsReturnTheOriginalPoints()
        {
            var draft = Box(70, 50);
            var once = draft;
            for (int turn = 0; turn < 4; turn++) once = PatternLayout.Apply(once, new LayoutPlacement(1, false, 0, 0));
            Assert.That(AllPoints(once), Is.EqualTo(AllPoints(draft)));
        }

        [Test]
        public void MirrorFlipsAcrossTheCentreLine()
        {
            var mirrored = PatternLayout.Apply(Box(100, 70), new LayoutPlacement(0, true, 0, 0));
            Assert.That(mirrored.StitchSteps[0][0][0], Is.EqualTo(((Point)(99, 2))));
        }

        [Test]
        public void RotateSkipsTurnsThatDoNotFit()
        {
            var draft = Box(140, 70);
            var rotated = PatternLayout.Rotate(draft, LayoutPlacement.Identity);
            Assert.That(rotated.QuarterTurns, Is.EqualTo(2));
        }

        [Test]
        public void NudgeStaysOnTheFabric()
        {
            var draft = Box(100, 70);
            var moved = PatternLayout.Nudge(draft, LayoutPlacement.Identity, 500, -500);
            Assert.That(moved.OffsetXCm, Is.EqualTo((StandInFabric.WidthCm - 100) / 2));
            Assert.That(moved.OffsetYCm, Is.EqualTo(-(StandInFabric.LengthCm - 70) / 2));
        }

        [Test]
        public void RotateReclampsTheOffset()
        {
            var draft = Box(60, 20);
            var shifted = PatternLayout.Nudge(draft, LayoutPlacement.Identity, 0, 100);
            Assert.That(shifted.OffsetYCm, Is.EqualTo((StandInFabric.LengthCm - 20) / 2));
            var turned = PatternLayout.Rotate(draft, shifted);
            Assert.That(turned.QuarterTurns, Is.EqualTo(1));
            Assert.That(turned.OffsetYCm, Is.EqualTo((StandInFabric.LengthCm - 60) / 2));
        }
            [Test]
        public void CustomFabricChangesFitAndClamp()
        {
            var narrow = new FabricSize(114, 90);
            Assert.That(PatternLayout.AutoFit(Box(120, 80), narrow), Is.Null);
            Assert.That(PatternLayout.AutoFit(Box(85, 100)), Is.Null);
            var moved = PatternLayout.Nudge(Box(100, 70), LayoutPlacement.Identity, 500, 500, narrow);
            Assert.That((moved.OffsetXCm, moved.OffsetYCm), Is.EqualTo((7d, 10d)));
        }

        [Test]
        public void FabricSizeStaysWithinTheTable()
        {
            var fabric = new FabricSize(1000, 1);
            Assert.That((fabric.WidthCm, fabric.LengthCm), Is.EqualTo((FabricSize.MaxWidthCm, FabricSize.MinLengthCm)));
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using ChalkLess.Core;
using NUnit.Framework;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core.Tests
{
    public class RecipeTests
    {
        private const double FabricWidth = StandInFabric.WidthCm;
        private const double FabricLength = StandInFabric.LengthCm;

        // Default measurements mirror the workspace garment table.
        private static IEnumerable<TestCaseData> Defaults()
        {
            yield return Case("Buba", () => BubaRecipe.Cut(40, 46, 100, 70, 25, 36, 104));
            yield return Case("Wrap skirt", () => WrapSkirtRecipe.Cut(72, 100, 100, 5));
            yield return Case("Palazzo", () => PalazzoRecipe.Cut(70, 98, 27, 104, 80));
            yield return Case("Joggers", () => JoggersRecipe.Cut(80, 100, 28, 100, 24, 4, 7));
            yield return Case("A-line", () => ALineDressRecipe.Cut(36, 38, 90, 98, 100, 12));
            yield return Case("Sheath", () => SheathDressRecipe.Cut(36, 38, 90, 72, 98, 95, 40));
            yield return Case("Wrap dress", () => WrapDressRecipe.Cut(36, 38, 90, 72, 98, 105, 40, 25, 30));
            yield return Case("Maxi", () => MaxiGownRecipe.Cut(36, 38, 90, 70, 40, 110, 280));
            yield return Case("Bubu", () => BubuGownRecipe.Cut(38, 40, 100, 110, 140, 45, 50));
            yield return Case("Kaftan short", () => KaftanRecipe.Cut(40, 46, 104, 108, 140, 25, 36, 30, 22, null));
            yield return Case("Kaftan long", () => KaftanRecipe.Cut(40, 46, 104, 108, 140, 58, 36, 30, 22, 28));
        }

        private static TestCaseData Case(string name, Func<PatternDraft> cut) => new TestCaseData(cut).SetName("Defaults_" + name.Replace(' ', '_'));

        [TestCaseSource(nameof(Defaults))]
        public void DefaultsFitStandInFabric(Func<PatternDraft> cut)
        {
            var (width, length, _, _, _) = cut();
            Assert.That(width, Is.GreaterThan(0).And.LessThanOrEqualTo(FabricWidth));
            Assert.That(length, Is.GreaterThan(0).And.LessThanOrEqualTo(FabricLength));
        }

        [TestCaseSource(nameof(Defaults))]
        public void CutAndStitchPointsAreFinite(Func<PatternDraft> cut)
        {
            var (_, _, cutSteps, stitchSteps, _) = cut();
            foreach (var point in All(cutSteps).Concat(All(stitchSteps)))
                Assert.That(double.IsNaN(point.Item1) || double.IsInfinity(point.Item1) ||
                            double.IsNaN(point.Item2) || double.IsInfinity(point.Item2), Is.False, $"Bad point {point}");
        }

        [TestCaseSource(nameof(Defaults))]
        public void CutOutlinesStayInsideReportedLayout(Func<PatternDraft> cut)
        {
            var (width, length, cutSteps, _, _) = cut();
            const double tolerance = 0.5;
            foreach (var point in cutSteps.Skip(2).SelectMany(group => group).SelectMany(path => path))
            {
                Assert.That(point.Item1, Is.InRange(-tolerance, width + tolerance), $"X out of layout: {point}");
                Assert.That(point.Item2, Is.InRange(-tolerance, length + tolerance), $"Y out of layout: {point}");
            }
        }

        [TestCaseSource(nameof(Defaults))]
        public void CutLayoutIsAtLeastAsLargeAsStitchLayout(Func<PatternDraft> cut)
        {
            var (_, _, cutSteps, stitchSteps, _) = cut();
            var cutPoints = cutSteps.Skip(2).SelectMany(group => group).SelectMany(path => path).ToArray();
            var stitchPoints = stitchSteps.Skip(2).SelectMany(group => group).SelectMany(path => path).ToArray();
            if (stitchPoints.Length == 0) Assert.Ignore("No stitch lines");
            double Span(Point[] points, Func<Point, double> axis) => points.Max(axis) - points.Min(axis);
            Assert.That(Span(cutPoints, p => p.Item1) + 1e-6, Is.GreaterThanOrEqualTo(Span(stitchPoints, p => p.Item1)));
            Assert.That(Span(cutPoints, p => p.Item2) + 1e-6, Is.GreaterThanOrEqualTo(Span(stitchPoints, p => p.Item2)));
        }

        [Test]
        public void BubaSleeveCrownMatchesArmholeWhenNoWarning()
        {
            var draft = BubaRecipe.Draft();
            Assert.That(draft.FitWarning, Is.Null);
            var armhole = draft.Steps[5][0];
            double armholeLength = Length(armhole.Take(armhole.Length - 1).ToArray());
            var sleeve = draft.Steps[4][0];
            double crownLength = Length(sleeve.Take(17).ToArray());
            Assert.That(crownLength, Is.EqualTo(2 * armholeLength).Within(0.05));
        }

        [Test]
        public void KaftanSleeveFollowsSleeveLength()
        {
            double SleeveExtent(double sleeveLength)
            {
                var sleeve = KaftanRecipe.Cut(40, 46, 104, 108, 140, sleeveLength, 36, 30, 22, null).StitchSteps[5];
                var points = sleeve.SelectMany(path => path).ToArray();
                return points.Max(p => p.Item1) - points.Min(p => p.Item1);
            }
            Assert.That(SleeveExtent(35) - SleeveExtent(20), Is.EqualTo(15).Within(0.5));
        }

        [Test]
        public void KaftanSleeveFollowsRoundSleeve()
        {
            double SleeveSpan(double arm)
            {
                var sleeve = KaftanRecipe.Cut(40, 46, 104, 108, 140, 25, arm, 30, 22, null).StitchSteps[5];
                var points = sleeve.SelectMany(path => path).ToArray();
                return points.Max(p => p.Item2) - points.Min(p => p.Item2);
            }
            Assert.That(SleeveSpan(40), Is.GreaterThan(SleeveSpan(30)));
        }

        [Test]
        public void BubaRejectsZeroLengthEdges()
        {
            var steps = new[]
            {
                new[] { new Point[] { (0, 0), (0, 10) }, new Point[] { (10, 0), (10, 10) } }, Array.Empty<Point[]>(),
                new[] { new Point[] { (1, 1), (1, 1) } }
            };
            Assert.Throws<ArgumentException>(() => BubaConstruction.Prepare(steps, 10, 10, (0, 0)));
        }

        [Test]
        public void TrousersStayFiniteForTinyWaist()
        {
            foreach (var draft in new PatternDraft[] { JoggersRecipe.Cut(1, 1, 20, 70, 18, 3, 4), PalazzoRecipe.Cut(1, 1, 20, 70, 50) })
                Assert.That(All(draft.CutSteps).Concat(All(draft.StitchSteps)).All(p => !double.IsNaN(p.Item1) && !double.IsNaN(p.Item2)), Is.True);
        }

        [Test]
        public void StandInFabricFits()
        {
            Assert.That(StandInFabric.Fits(150, 80), Is.True);
            Assert.That(StandInFabric.Fits(150.1, 80), Is.False);
            Assert.That(StandInFabric.Fits(150, 80.1), Is.False);
        }

        private static IEnumerable<Point> All(Point[][][] steps) => steps.SelectMany(group => group).SelectMany(path => path);

        private static double Length(Point[] points) => points.Zip(points.Skip(1), (a, b) =>
            Math.Sqrt(Math.Pow(b.Item1 - a.Item1, 2) + Math.Pow(b.Item2 - a.Item2, 2))).Sum();
    }
}

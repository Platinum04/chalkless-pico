using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace ChalkLess.Core.Tests
{
    public class GarmentCatalogTests
    {
        private static IEnumerable<TestCaseData> Garments() =>
            GarmentCatalog.All.Select(garment => new TestCaseData(garment).SetName("Catalog_" + garment.Name.Replace(' ', '_').Replace("-", "")));

        [TestCaseSource(nameof(Garments))]
        public void TablesLineUp(GarmentDefinition garment)
        {
            int count = garment.Measurements.Length;
            Assert.That(garment.Defaults.Length, Is.EqualTo(count), "Defaults");
            Assert.That(garment.Minimums.Length, Is.EqualTo(count), "Minimums");
            Assert.That(garment.Maximums.Length, Is.EqualTo(count), "Maximums");
            Assert.That(garment.Instructions.Length, Is.EqualTo(garment.Steps.Length), "Instructions per step");
            Assert.That(garment.Pieces, Is.Not.Empty);
            Assert.That(garment.SewingOrder, Is.Not.Empty, "Sewing order");
            for (int index = 0; index < count; index++)
                Assert.That(garment.Defaults[index], Is.InRange(garment.Minimums[index], garment.Maximums[index]),
                    $"{garment.Measurements[index]} default outside its limits");
        }

        [TestCaseSource(nameof(Garments))]
        public void DefaultsDraftAndFit(GarmentDefinition garment)
        {
            Assert.That(garment.Validate(garment.Defaults), Is.Null);
            var draft = garment.Cut(garment.Defaults);
            Assert.That(draft.FitsStandInFabric, Is.True, $"{draft.WidthCm:0.#} × {draft.LengthCm:0.#} cm");
            Assert.That(draft.CutSteps.Length, Is.GreaterThanOrEqualTo(garment.Steps.Length), "Cut steps");
            Assert.That(draft.StitchSteps.Length, Is.GreaterThanOrEqualTo(garment.Steps.Length), "Stitch steps");
        }

        [TestCaseSource(nameof(Garments))]
        public void MinimumsDraftWithoutCrashOrNaN(GarmentDefinition garment) => AssertFiniteOrRejected(garment, garment.Minimums);

        [TestCaseSource(nameof(Garments))]
        public void MaximumsDraftWithoutCrashOrNaN(GarmentDefinition garment) => AssertFiniteOrRejected(garment, garment.Maximums);

        [TestCase("Agbada", 50, 46)]
        [TestCase("Dashiki", 50, 44)]
        public void TunicOpeningMustLeaveRoomAboveTheHem(string name, int length, int opening)
        {
            var style = GarmentCatalog.All.Single(item => item.Name == name);
            var values = style.Defaults.ToArray();
            values[4] = length;
            values[6] = opening;
            Assert.That(style.Validate(values), Is.Not.Null);
            values[4] += 5;
            Assert.That(style.Validate(values), Is.Null);
        }

        // Extremes may be too big for the stand-in fabric (the workspace reports that), but they
        // must never throw or produce NaN/infinite geometry.
        private static void AssertFiniteOrRejected(GarmentDefinition garment, int[] values)
        {
            if (garment.Validate(values) != null) Assert.Pass("Rejected by validation");
            var draft = garment.Cut(values);
            var points = draft.CutSteps.Concat(draft.StitchSteps).SelectMany(step => step).SelectMany(path => path);
            foreach (var point in points)
                Assert.That(double.IsNaN(point.Item1) || double.IsInfinity(point.Item1) ||
                            double.IsNaN(point.Item2) || double.IsInfinity(point.Item2), Is.False, $"Bad point {point}");
            Assert.That(double.IsNaN(draft.WidthCm) || double.IsNaN(draft.LengthCm), Is.False);
        }
    }
}

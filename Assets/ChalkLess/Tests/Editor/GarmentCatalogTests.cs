using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace ChalkLess.Core.Tests
{
    public class GarmentCatalogTests
    {
        private static double Length((double x,double y) a, (double x,double y) b) =>
            System.Math.Sqrt(System.Math.Pow(a.x-b.x,2) + System.Math.Pow(a.y-b.y,2));

        [TestCase("Ladies' corset", 6)]
        [TestCase("Suit", 7)]
        [TestCase("Blazer", 4)]
        [TestCase("Agbada", 3)]
        [TestCase("Dashiki", 2)]
        public void SeparateLayAllowancesAndJoins(string name, int pieces)
        {
            var garment = GarmentCatalog.All.Single(g => g.Name == name);
            foreach (var values in new[] { garment.Minimums, garment.Defaults, garment.Maximums })
            {
                var draft = garment.Cut(values);
                Assert.That(draft.PieceLabels.Length, Is.EqualTo(pieces));
                for (int i = 2; i < pieces + 2; i++)
                {
                    var cut = draft.CutSteps[i][0];
                    var seam = draft.StitchSteps[i][0];
                    Assert.That(draft.PieceLabels[i-2].Label, Does.Contain("Cut"));
                    Assert.That(cut.Length, Is.EqualTo(seam.Length));
                    Assert.That(cut.Last(), Is.EqualTo(cut.First()));
                    double Area((double x,double y)[] path) => System.Math.Abs(path.Zip(path.Skip(1),
                        (a,b) => a.x*b.y-a.y*b.x).Sum()) / 2;
                    Assert.That(Area(cut), Is.GreaterThan(Area(seam)));
                    // At least one full straight edge per piece must have the specified physical allowance.
                    var offsets = Enumerable.Range(0, seam.Length - 1).Select(k =>
                    {
                        var a = seam[k]; var b = seam[k+1];
                        double normalX = (b.Item2-a.Item2)/Length(a,b), normalY = (a.Item1-b.Item1)/Length(a,b);
                        return ((cut[k].Item1-a.Item1)*normalX + (cut[k].Item2-a.Item2)*normalY,
                            (cut[k+1].Item1-b.Item1)*normalX + (cut[k+1].Item2-b.Item2)*normalY);
                    });
                    Assert.That(offsets.Any(o => System.Math.Abs(o.Item1-Allowances.Seam)<1e-6 &&
                        System.Math.Abs(o.Item2-Allowances.Seam)<1e-6), Is.True);
                }
                if (name == "Agbada" || name == "Dashiki")
                {
                    var front = draft.StitchSteps[2][0];
                    var back = draft.StitchSteps[3][0];
                    // Front and back differ at the neckline only.
                    for (int i = 1; i < front.Length - 2; i++)
                        Assert.That(Length(front[i],front[i+1]), Is.EqualTo(Length(back[i],back[i+1])).Within(1e-6));
                    Assert.That(Length(front[2],front[3]), Is.EqualTo(values[6]).Within(1e-6));
                    if (name == "Agbada")
                    {
                        var wing = draft.StitchSteps[4][0];
                        Assert.That(Length(wing[1],wing[2]), Is.EqualTo(Length(front[2],front[4])).Within(1e-6));
                        Assert.That(draft.PieceLabels[2].Label, Does.Contain("Cut 4"));
                    }
                }
                if (name == "Ladies' corset")
                {
                    var panels = draft.StitchSteps.Skip(2).Select(group => group[0]).ToArray();
                    foreach (var level in new[] { (0,1), (5,2), (4,3) }.Select((edge,i) => (edge,i)))
                        Assert.That(2 * panels.Sum(s => Length(s[level.edge.Item1], s[level.edge.Item2])),
                            Is.EqualTo(values[level.i]).Within(1e-6));
                    for (int i=1;i<panels.Length;i++)
                    {
                        var a = panels[i-1]; var b = panels[i];
                        Assert.That(Length(a[1],a[2]), Is.EqualTo(Length(b[0],b[5])).Within(1e-6));
                        Assert.That(Length(a[2],a[3]), Is.EqualTo(Length(b[5],b[4])).Within(1e-6));
                    }
                }
                if (name == "Suit" || name == "Blazer")
                {
                    var front = draft.StitchSteps[2][0]; var back = draft.StitchSteps[3][0];
                    Assert.That(Length(front[3],front[4]), Is.EqualTo(Length(back[1],back[2])).Within(1e-6));
                    double Armhole((double,double)[] line,int start) => Enumerable.Range(start,10)
                        .Sum(i => Length(line[i],line[i+1]));
                    var sleeve = draft.StitchSteps[4][0];
                    // The clockwise sleeve polygon starts with the two wrist vertices.
                    Assert.That(Enumerable.Range(2,16).Sum(i => Length(sleeve[i],sleeve[i+1])),
                        Is.EqualTo(Armhole(front,4)+Armhole(back,2)).Within(0.1));
                }
            }
        }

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

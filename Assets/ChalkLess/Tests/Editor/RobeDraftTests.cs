using System.Linq;
using NUnit.Framework;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core.Tests
{
    // Checks the agbada and dashiki drafts against the approved table in docs/plans/style-drafts.md.
    public class RobeDraftTests
    {
        private static GarmentDefinition Style(string name) => GarmentCatalog.All.Single(item => item.Name == name);

        private static double Distance(Point a, Point b) =>
            System.Math.Sqrt(System.Math.Pow(a.Item1 - b.Item1, 2) + System.Math.Pow(a.Item2 - b.Item2, 2));

        // The agbada lay is turned on the table: its length runs across, so "along the fold" means along X.
        [Test]
        public void AgbadaQuarterIsNeckToWristByLength()
        {
            var agbada = Style("Agbada");
            int[] v = agbada.Defaults;
            var draft = agbada.Cut(v);
            var side = draft.StitchSteps[4][0];
            var hem = draft.StitchSteps[5][0];
            Assert.That(Distance(side[0], side[1]), Is.EqualTo(v[4]).Within(1e-6), "Outer edge runs the full length");
            Assert.That(Distance(hem[0], hem[1]), Is.EqualTo(v[2]).Within(1e-6), "Hem runs from the outer edge to the centre fold");
            Assert.That(draft.CutSteps[0].Length, Is.EqualTo(2), "Folded across the shoulders and down the centre");
            Assert.That(agbada.NeedsTailorReview, Is.True);
        }

        [Test]
        public void AgbadaNeckFitsInsideTheBodyAndFrontIsDeeper()
        {
            var agbada = Style("Agbada");
            int[] v = agbada.Defaults;
            var draft = agbada.Cut(v);
            var back = draft.StitchSteps[2][0];
            var front = draft.StitchSteps[3][0];
            Assert.That(Distance(back[0], back[12]), Is.LessThan(Distance(front[0], front[12])));
            Assert.That(Distance(front[0], front[12]), Is.LessThan(v[2]));
            var join = draft.StitchSteps[4][1];
            Assert.That(Distance(join[0], join[1]), Is.EqualTo(AgbadaRecipe.SideJoin).Within(1e-6));
            Assert.That(PatternMarks.For(draft).Count(mark => mark.Kind == MarkKind.Notch), Is.EqualTo(1));
        }

        [Test]
        public void DashikiBodyUsesTheSourceFormula()
        {
            var dashiki = Style("Dashiki");
            int[] v = dashiki.Defaults;
            var draft = dashiki.Cut(v);
            var hem = draft.StitchSteps[6][0];
            double expected = (v[1] + DashikiRecipe.BodyEase) / 4 + DashikiRecipe.HemFlare;
            Assert.That(Distance(hem[0], hem[1]), Is.EqualTo(expected).Within(1e-6));
            var sleeve = draft.StitchSteps[4][0];
            Assert.That(Distance(sleeve[1], sleeve[2]), Is.EqualTo(DashikiRecipe.ArmholeFactor * v[2]).Within(1e-6),
                "Each piece's sleeve end is 0.75 × upper arm, so the opening is 1.5 × upper arm round");
            Assert.That(2 * Distance(sleeve[1], sleeve[2]), Is.GreaterThan(v[2]), "The sleeve opening must pass the arm");
            Assert.That(dashiki.NeedsTailorReview, Is.True);
        }

        [Test]
        public void DashikiSlitIsCutOnTheFoldBelowTheFrontNeck()
        {
            var dashiki = Style("Dashiki");
            int[] v = dashiki.Defaults;
            var draft = dashiki.Cut(v);
            var slit = draft.CutSteps[3][1];
            Assert.That(slit[0].Item1, Is.EqualTo(slit[1].Item1).Within(1e-6), "Slit runs straight down the fold");
            Assert.That(draft.StitchSteps[3].Length, Is.EqualTo(1), "The slit is cut, not stitched");
            Assert.That(PatternMarks.For(draft).Count(mark => mark.Kind == MarkKind.Notch), Is.EqualTo(2));
        }

        [Test]
        public void AgbadaFlagsImpossibleCombinations()
        {
            var agbada = Style("Agbada");
            int[] v = agbada.Defaults.ToArray();
            v[3] = v[2];
            Assert.That(agbada.Validate(v), Does.Contain("elbow"), "Elbow mark at or past the wrist");
            v = agbada.Defaults.ToArray();
            v[1] = 4 * v[3];
            Assert.That(agbada.Validate(v), Does.Contain("chest"), "Elbow marks too close to go round the chest");
            v = agbada.Defaults.ToArray();
            v[5] = v[4] / 2;
            Assert.That(agbada.Validate(v), Does.Contain("drop"), "Front drop deeper than half the length");
        }

        [Test]
        public void DashikiFlagsImpossibleCombinations()
        {
            var dashiki = Style("Dashiki");
            int[] v = dashiki.Defaults.ToArray();
            v[3] = 36;
            Assert.That(dashiki.Validate(v), Does.Contain("sleeve end"), "No sleeve past the underarm");
            v = dashiki.Defaults.ToArray();
            v[2] = 56;
            v[4] = 60;
            Assert.That(dashiki.Validate(v), Does.Contain("upper arm"), "Too short for the sleeve depth");
            v = dashiki.Defaults.ToArray();
            v[4] = 52;
            v[5] = 20;
            Assert.That(dashiki.Validate(v), Does.Contain("slit"), "Slit below half the length");
        }
    }
}

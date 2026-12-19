using System.Linq;
using ChalkLess.Core;
using NUnit.Framework;

namespace ChalkLess.Tests
{
    public class TouchTargetsTests
    {
        private const double Target = 59.5; // 56 dp on the ChalkLess type scale (17/16 mm per dp)

        private static PanelRect[] Hits(params PanelRect[] visible)
        {
            var margins = TouchTargets.Expand(visible, Target);
            return visible.Select((rect, index) => margins[index].Apply(rect)).ToArray();
        }

        [Test]
        public void ALoneSmallButtonGrowsToTheTarget()
        {
            var hit = Hits(new PanelRect(100, 100, 40, 44))[0];
            Assert.AreEqual(Target, hit.Width, 1e-9);
            Assert.AreEqual(Target, hit.Height, 1e-9);
            Assert.AreEqual(120, hit.X + hit.Width / 2, 1e-9, "Grows evenly around its centre.");
        }

        [Test]
        public void ALargeButtonKeepsItsSize()
        {
            var hit = Hits(new PanelRect(0, 0, 200, 64))[0];
            Assert.AreEqual(200, hit.Width, 1e-9);
            Assert.AreEqual(64, hit.Height, 1e-9);
        }

        [Test]
        public void StackedButtonsShareTheGapAndNeverOverlap()
        {
            var hits = Hits(new PanelRect(0, 0, 180, 44), new PanelRect(0, 52, 180, 44));
            Assert.IsFalse(hits[0].Overlaps(hits[1]));
            Assert.AreEqual(48, hits[0].Bottom, 1e-9, "Takes half of the 8 mm gap.");
            Assert.AreEqual(48, hits[1].Y, 1e-9);
            Assert.AreEqual(-7.75, hits[0].Y, 1e-9, "Still grows fully on the free side.");
        }

        [Test]
        public void ButtonsInARowShareTheGapSideways()
        {
            var hits = Hits(new PanelRect(0, 0, 30, 30), new PanelRect(40, 0, 30, 30));
            Assert.IsFalse(hits[0].Overlaps(hits[1]));
            Assert.AreEqual(35, hits[0].Right, 1e-9);
            Assert.AreEqual(35, hits[1].X, 1e-9);
        }

        [Test]
        public void ADenseGridNeverOverlaps()
        {
            var grid = (from row in Enumerable.Range(0, 3)
                        from column in Enumerable.Range(0, 4)
                        select new PanelRect(column * 70, row * 50, 66, 32)).ToArray();
            var hits = Hits(grid);
            for (int a = 0; a < hits.Length; a++)
            for (int b = a + 1; b < hits.Length; b++)
                Assert.IsFalse(hits[a].Overlaps(hits[b]), $"{a} {hits[a]} and {b} {hits[b]}");
            Assert.IsTrue(hits.All(hit => hit.Height > 32), "Rows still gain height from their gaps.");
        }

        [Test]
        public void HitAreasAlwaysContainTheVisibleButton()
        {
            var visible = new[] { new PanelRect(0, 0, 30, 30), new PanelRect(31, 0, 30, 30), new PanelRect(0, 31, 61, 20) };
            var margins = TouchTargets.Expand(visible, Target);
            Assert.IsTrue(margins.All(m => m.Left >= 0 && m.Top >= 0 && m.Right >= 0 && m.Bottom >= 0));
        }

        [Test]
        public void ButtonsThatAlreadyOverlapDoNotLimitEachOther()
        {
            var margins = TouchTargets.Expand(new[] { new PanelRect(0, 0, 40, 40), new PanelRect(20, 20, 40, 40) }, Target);
            Assert.AreEqual(9.75, margins[0].Left, 1e-9);
        }
    }
}

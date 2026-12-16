using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    /// <summary>
    /// Agbada as one piece of cloth folded across the shoulders and down the centre, cut as a quarter through
    /// four layers. Values come from docs/plans/style-drafts.md (approved for drafting on 2026-12-16).
    /// needsTailorReview: true
    /// </summary>
    public static class AgbadaRecipe
    {
        public const bool NeedsTailorReview = true;
        /// <summary>Back neck depth below the shoulder fold, cm. 1 in in the source tutorials.</summary>
        public const double BackNeckDepth = 2.5;
        /// <summary>Front and back join this far up from the hem at the elbow mark, cm. 5 in in the sources.</summary>
        public const double SideJoin = 12.5;
        /// <summary>Embroidery area beyond the front neckline, cm. Drawn as a guide, never cut.</summary>
        public const double EmbroideryDepth = 10;

        public static GarmentDefinition Definition() => new GarmentDefinition
        {
            Name = "Agbada",
            NeedsTailorReview = NeedsTailorReview,
            Steps = new[] { "Fold", "Measure", "Back neckline", "Front neckline", "Side and arm opening", "Hem" },
            Instructions = new[]
            {
                "Fold the cloth in half across the shoulders, then in half down the centre. Line up both folds with the guides.",
                "Check the green guides for width and length against your tape. Do not cut them.",
                "Cut the back neckline through all four layers.",
                "Lift the back layers away. Cut the front neckline through the front layers only. The dashed line marks the embroidery area.",
                "Cut the outer edge. It stays open for the arms. The short dashed line near the hem is where front and back join.",
                "Cut the hem through all four layers."
            },
            Measurements = new[] { "Neck", "Chest", "Neck to wrist", "Neck to elbow", "Length (shoulder to ankle)", "Front neck drop" },
            Defaults = new[] { 40, 100, 84, 52, 140, 8 },
            Minimums = new[] { 28, 76, 60, 38, 100, 5 },
            Maximums = new[] { 56, 150, 105, 65, 160, 20 },
            Cut = v => Cut(v[0], v[1], v[2], v[3], v[4], v[5]),
            Validate = v => Check(v[1], v[2], v[3], v[4], v[5]),
            FitCheck = "I am preparing a test garment",
            Pieces = "Pieces: one agbada body, cut on a double fold.",
            SewingOrder = new[]
            {
                "Embroider or finish the front neckline, then face the whole neck.",
                "Join front and back 12.5 cm up from the hem at each elbow notch. Check this join on the toile.",
                "Finish the open outer edges with a narrow double hem.",
                "Hem the body."
            }
        };

        internal static string Check(double chest, double neckToWrist, double neckToElbow, double length, double frontDrop)
        {
            if (neckToElbow >= neckToWrist) return "Neck to elbow must be shorter than neck to wrist.";
            if (4 * neckToElbow <= chest) return "The elbow marks are too close to the centre to go round the chest. Check neck to elbow.";
            if (frontDrop >= length / 2) return "The front neck drop is deeper than half the length. Check the front neck drop.";
            return null;
        }

        public static PatternDraft Cut(double neck, double chest, double neckToWrist, double neckToElbow, double length, double frontDrop)
        {
            double neckWidth = neck / 6;
            var steps = new Point[][][]
            {
                new[] { new Point[] { (0, -2), (0, length + 2) }, new Point[] { (-2, 0), (neckToWrist + 2, 0) } },
                Array.Empty<Point[]>(),
                new[] { Neckline(neckWidth, BackNeckDepth) },
                new[] { Neckline(neckWidth, frontDrop) },
                new[] { new Point[] { (neckToWrist, 0), (neckToWrist, length) } },
                new[] { new Point[] { (neckToWrist, length), (0, length) } }
            };
            var outline = BubaConstruction.PrepareOutline(steps, (step, line) => (neckToWrist / 2, length / 2),
                (step, edge) => step <= 3 ? Allowances.Neckline : step == 5 ? Allowances.Hem : Allowances.Seam);
            var hemEnd = outline.StitchSteps[5][0][1];
            Point shift = (hemEnd.Item1, hemEnd.Item2 - length);
            // Past a fold is the next layer of the same cloth, so the neck cut never crosses either fold.
            for (int step = 2; step <= 3; step++)
                outline.CutSteps[step] = outline.CutSteps[step].Select(path => path.Select(p =>
                    (Math.Max(p.Item1, shift.Item1), Math.Max(p.Item2, shift.Item2))).ToArray()).ToArray();
            // Guides that are sewn, never cut: the embroidery edge and the side join.
            Point[] Shifted(Point[] path) => path.Select(p => (p.Item1 + shift.Item1, p.Item2 + shift.Item2)).ToArray();
            outline.StitchSteps[3] = outline.StitchSteps[3]
                .Append(Shifted(Neckline(neckWidth + EmbroideryDepth, frontDrop + EmbroideryDepth))).ToArray();
            outline.StitchSteps[4] = outline.StitchSteps[4]
                .Append(Shifted(new Point[] { (neckToElbow, length), (neckToElbow, length - SideJoin) })).ToArray();
            var placed = ALineDressRecipe.FitFabric(outline);
            var hem = placed.StitchSteps[5][0];
            var notch = Notch(5, hem[0], hem[1], neckToWrist - neckToElbow);
            string warning = $"New draft, still under tailor review. Sew a toile first. Before folding, the cloth must be at least " +
                $"{2 * (neckToWrist + Allowances.Seam):0} × {2 * (length + Allowances.Hem):0} cm; join a strip at each side if it is narrower. " +
                "Check that the head passes through the neck opening.";
            return new PatternDraft(placed.WidthCm, placed.LengthCm, placed.CutSteps, placed.StitchSteps, warning, new[] { notch })
                .LabelLay(0, "Agbada · Cut 1 on double fold", 2, 3, 4, 5);
        }

        internal static Point[] Neckline(double width, double depth) => Enumerable.Range(0, 13).Select(index =>
            (width * Math.Cos(Math.PI * index / 24), depth * Math.Sin(Math.PI * index / 24))).ToArray();

        /// <summary>A short tick across the stitch line from a to b, at a distance from a in cm.</summary>
        internal static PatternMark Notch(int step, Point a, Point b, double distance)
        {
            double dx = b.Item1 - a.Item1, dy = b.Item2 - a.Item2;
            double length = Math.Sqrt(dx * dx + dy * dy);
            double x = a.Item1 + dx * distance / length, y = a.Item2 + dy * distance / length;
            var tick = new Point[] { (x - dy / length * 0.6, y + dx / length * 0.6), (x + dy / length * 0.6, y - dx / length * 0.6) };
            return new PatternMark(MarkKind.Notch, step, new[] { tick }, null, (x, y), (1, 0));
        }
    }
}

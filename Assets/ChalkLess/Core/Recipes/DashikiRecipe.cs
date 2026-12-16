using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    /// <summary>
    /// Dashiki with front and back each cut on the fold and the sleeve cut in one with the body.
    /// Values come from docs/plans/style-drafts.md (approved for drafting on 2026-12-16).
    /// needsTailorReview: true
    /// </summary>
    public static class DashikiRecipe
    {
        public const bool NeedsTailorReview = true;
        /// <summary>Ease added to the chest before quartering, cm. 10 in in the source.</summary>
        public const double BodyEase = 25;
        /// <summary>Sleeve-end depth on each piece as a share of the upper arm. The source uses 0.75.</summary>
        public const double ArmholeFactor = 0.75;
        /// <summary>Drop of the shoulder line at the sleeve end, cm. Kept from the earlier dashiki draft.</summary>
        public const double ShoulderDrop = 4;
        /// <summary>Size of the curve that joins the underarm to the side seam, cm.</summary>
        public const double UnderarmCurve = 5;
        /// <summary>How far the side seam flares out at the hem, cm.</summary>
        public const double HemFlare = 2;
        public const double BackNeckDepth = 2;
        /// <summary>Extra front neck depth beyond the neck width, cm.</summary>
        public const double FrontNeckExtra = 1;
        /// <summary>Optional side slit, marked from the hem, cm.</summary>
        public const double SideSlit = 10;
        public const double Seam = 1.25;
        public const double Hem = 2.5;

        public static GarmentDefinition Definition() => new GarmentDefinition
        {
            Name = "Dashiki",
            NeedsTailorReview = NeedsTailorReview,
            Steps = new[] { "Fold", "Measure", "Back neckline", "Front neckline and slit", "Sleeve and underarm", "Side seam", "Hem" },
            Instructions = new[]
            {
                "Fold the front and the back piece. Line up the folds with the guide.",
                "Check the green guides for width and length against your tape. Do not cut them.",
                "Cut the back neckline through both pieces.",
                "Move the back piece away. Cut the front neckline and the slit along the fold, front only.",
                "Cut the shoulder, the sleeve end and the curved underarm.",
                "Cut the side seams. The notch marks where an optional side slit starts.",
                "Cut the hem."
            },
            Measurements = new[] { "Neck", "Chest", "Upper arm", "Neck to sleeve end", "Length (back neck to hem)", "Front slit depth" },
            Defaults = new[] { 40, 100, 36, 45, 74, 12 },
            Minimums = new[] { 28, 76, 22, 30, 50, 8 },
            Maximums = new[] { 56, 150, 56, 80, 100, 20 },
            Cut = v => Cut(v[0], v[1], v[2], v[3], v[4], v[5]),
            Validate = v => Check(v[0], v[1], v[2], v[3], v[4], v[5]),
            FitCheck = "I am preparing a test garment",
            Pieces = "Pieces: front and back, each cut on the fold. Trace the neckline 4 cm deep onto scraps for the facing.",
            SewingOrder = new[]
            {
                "Face the neckline and the front slit.",
                "Join the shoulder and sleeve-top seams.",
                "Sew the underarm and side seams in one pass. Stop at the slit notch if you want side slits.",
                "Hem the sleeves and the body."
            }
        };

        internal static string Check(double neck, double chest, double upperArm, double sleeveEnd, double length, double slit)
        {
            double body = (chest + BodyEase) / 4;
            double underarm = ShoulderDrop + ArmholeFactor * upperArm;
            if (sleeveEnd <= body + UnderarmCurve)
                return $"Neck to sleeve end must be more than {body + UnderarmCurve:0} cm for this chest, or there is no sleeve past the underarm.";
            if (length < underarm + UnderarmCurve + SideSlit + 5)
                return "The length is too short for this upper arm. Lengthen the dashiki or check the upper arm.";
            if (neck / 6 + FrontNeckExtra + slit >= length / 2)
                return "The front slit reaches below half the length. Check the front slit depth.";
            return null;
        }

        public static PatternDraft Cut(double neck, double chest, double upperArm, double sleeveEnd, double length, double slit)
        {
            double neckWidth = neck / 6;
            double frontDepth = neckWidth + FrontNeckExtra;
            double body = (chest + BodyEase) / 4;
            double underarm = ShoulderDrop + ArmholeFactor * upperArm;
            double hem = body + HemFlare;
            var curve = Enumerable.Range(1, 6).Select(index =>
            {
                double t = index / 6.0, u = 1 - t;
                return (u * u * (body + UnderarmCurve) + 2 * u * t * body + t * t * body,
                    u * u * underarm + 2 * u * t * underarm + t * t * (underarm + UnderarmCurve));
            });
            var sleeve = new Point[] { (neckWidth, 0), (sleeveEnd, ShoulderDrop), (sleeveEnd, underarm), (body + UnderarmCurve, underarm) }
                .Concat(curve).ToArray();
            var steps = new Point[][][]
            {
                new[] { new Point[] { (0, -2), (0, length + 2) } },
                Array.Empty<Point[]>(),
                new[] { AgbadaRecipe.Neckline(neckWidth, BackNeckDepth) },
                new[] { AgbadaRecipe.Neckline(neckWidth, frontDepth) },
                new[] { sleeve },
                new[] { new Point[] { (body, underarm + UnderarmCurve), (hem, length) } },
                new[] { new Point[] { (hem, length), (0, length) } }
            };
            // The sleeve's inside sits above and left of its underarm, so its centre is taken near the neck.
            var outline = BubaConstruction.PrepareOutline(steps,
                (step, line) => step == 4 ? (neckWidth, underarm / 2) : (body / 2, length / 2),
                (step, edge) => step <= 3 ? Allowances.Neckline : step == 6 || (step == 4 && edge == 1) ? Hem : Seam);
            var neckEnd = outline.StitchSteps[3][0][12];
            outline.CutSteps[3] = outline.CutSteps[3]
                .Append(new[] { outline.CutSteps[3][0][12], (neckEnd.Item1, neckEnd.Item2 + slit) }).ToArray();
            var placed = ALineDressRecipe.FitFabric(outline);
            var stitchedSleeve = placed.StitchSteps[4][0];
            var side = placed.StitchSteps[5][0];
            var marks = new[]
            {
                AgbadaRecipe.Notch(4, stitchedSleeve[2], stitchedSleeve[3], (sleeveEnd - body - UnderarmCurve) / 2),
                AgbadaRecipe.Notch(5, side[1], side[0], SideSlit)
            };
            string warning = "New draft, still under tailor review. Sew a toile first and check the sleeve opening and the head opening.";
            return new PatternDraft(placed.WidthCm, placed.LengthCm, placed.CutSteps, placed.StitchSteps, warning, marks)
                .LabelLay(0, "Front and back · Cut 1 each on fold", 2, 3, 4, 5, 6);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;

namespace ChalkLess.Core
{
    /// <summary>One garment the workspace can draft: its UI text, measurement limits and recipe.</summary>
    public sealed class GarmentDefinition
    {
        public string Name;
        public string[] Steps;
        public string[] Instructions;
        public string[] Measurements;
        public int[] Defaults;
        public int[] Minimums;
        public int[] Maximums;
        public Func<int[], PatternDraft> Cut;
        public Func<int[], string> Validate = _ => null;
        public bool SeparateLays;
        public bool FoldWithPlacket;
        public string FitCheck = "I have checked the sleeve fit";
        /// <summary>The draft's values still wait for a tailor's review (needsTailorReview in the plan docs).</summary>
        public bool NeedsTailorReview;
        public string Pieces;
        /// <summary>Suggested construction order, shown when the cutting guide is complete.</summary>
        public string[] SewingOrder = Array.Empty<string>();
    }

    /// <summary>Every measured garment, in menu order.</summary>
    public static class GarmentCatalog
    {
        private static readonly string[] KaftanSteps = { "Fold", "Measure", "Neckline", "Front placket", "Shoulder", "Sleeve", "Side seam", "Hem" };
        private static readonly string[] KaftanInstructions = { "Place each body piece on the fold.", "Check the cut footprint and grain.",
            "Cut the neckline.", "Cut the placket on the front only.", "Cut both shoulder edges.",
            "Use a separate lay for two mirrored sleeves.", "Return to the body lay. Leave the specified slit open when sewing.", "Cut the ankle hem." };
        private static readonly string[] KaftanMeasurements = { "Neck", "Shoulder", "Chest", "Hip", "Full length", "Sleeve length", "Round sleeve", "Side slit", "Neck placket", "Wrist" };
        private const string KaftanPieces = "Pieces: front and back on the fold, plus two mirrored sleeves.";
        private const string KaftanFitCheck = "I have reviewed placket, slit and sleeve fit";

        private static readonly GarmentDefinition[] Garments =
        {
            new GarmentDefinition
            {
                Name = "Buba",
                Steps = new[] { "Fold", "Measure", "Neckline", "Shoulder", "Sleeve", "Side seam", "Hem" },
                Instructions = new[]
                {
                    "Fold the front and back separately. Align each fold with its guide.",
                    "Check the two green guides for the overall cut width and length. Do not cut these guides.",
                    "Cut the front and back necklines separately.",
                    "Cut both shoulder seams along the solid guides.",
                    "Cut the sleeve outline; prepare two mirrored sleeves.",
                    "Cut both armholes and side seams.",
                    "Cut both hems along the solid guides."
                },
                Measurements = new[] { "Neck", "Shoulder", "Chest", "Top length", "Sleeve length", "Round sleeve", "Hip" },
                Defaults = new[] { 40, 46, 100, 70, 25, 36, 104 },
                Minimums = new[] { 28, 30, 70, 45, 10, 22, 70 },
                Maximums = new[] { 60, 64, 150, 76, 60, 56, 150 },
                Cut = v => BubaRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6]),
                Pieces = "Pieces: front, back and two mirrored sleeves.",
                SewingOrder = new[] { "Finish the neckline with a facing or binding.", "Join front and back at the shoulders.", "Set the sleeves flat into the armholes.", "Sew each underarm and side seam in one pass.", "Hem the sleeves and body." }
            },
            new GarmentDefinition
            {
                Name = "Wrap skirt",
                Steps = new[] { "Fold", "Measure", "Waistband", "Waist and side edges", "Hem" },
                Instructions = new[]
                {
                    "Align the fabric fold to the guide; the layout may be turned to fit.",
                    "Check the two green dimension guides. Do not cut them.",
                    "Cut the waistband along the solid outline, leaving the fold intact.",
                    "Cut the waist and side edges. Leave the folded edge intact.",
                    "Cut the skirt hem along the solid guide."
                },
                Measurements = new[] { "Waist", "Hip", "Skirt length", "Waistband width" },
                Defaults = new[] { 72, 100, 100, 5 },
                Minimums = new[] { 50, 70, 50, 3 },
                Maximums = new[] { 120, 150, 120, 10 },
                Cut = v => WrapSkirtRecipe.Cut(v[0], v[1], v[2], v[3]),
                Pieces = "Pieces: skirt body and waistband.",
                SewingOrder = new[] { "Neaten the side and front edges.", "Fold and press the waistband.", "Attach the waistband, leaving the tie ends free.", "Hem the skirt.", "Add the closure or ties." }
            },
            new GarmentDefinition
            {
                Name = "Palazzo trousers",
                Steps = new[] { "Prepare fabric", "Check layout", "Front leg", "Back leg", "Waistband" },
                Instructions = new[]
                {
                    "Prepare separate lays for the front legs, back legs and waistband.",
                    "Check the maximum footprint. Each piece is shown separately.",
                    "Front leg: prepare two mirrored pieces. Keep the grain along the leg.",
                    "Back leg: prepare two mirrored pieces on a separate lay.",
                    "Waistband: cut one piece with the 3 cm closure overlap included in the draft."
                },
                Measurements = new[] { "Waist", "Hip", "Rise", "Outseam", "Hem circumference" },
                Defaults = new[] { 70, 98, 27, 104, 80 },
                Minimums = new[] { 56, 76, 20, 70, 50 },
                Maximums = new[] { 130, 150, 36, 115, 120 },
                Cut = v => PalazzoRecipe.Cut(v[0], v[1], v[2], v[3], v[4]),
                SeparateLays = true,
                Pieces = "Pieces: two fronts, two backs and one waistband.",
                SewingOrder = new[] { "Join each front to its back at the inseam.", "Sew the crotch seam, right leg inside left.", "Sew the side seams.", "Attach the waistband with its 3 cm overlap.", "Add the closure and hem the legs." }
            },
            new GarmentDefinition
            {
                Name = "Joggers",
                Steps = new[] { "Prepare fabric", "Check layout", "Front leg", "Back leg", "Elastic waistband", "Ankle cuff" },
                Instructions = new[]
                {
                    "Prepare separate lays for legs, waistband and cuffs.",
                    "Check the maximum footprint. Each piece is shown separately.",
                    "Prepare two mirrored front legs.", "Prepare two mirrored back legs.",
                    "Prepare one elastic casing. Check that the opening clears the hips.",
                    "Prepare two cuffs and verify stretch before cutting."
                },
                Measurements = new[] { "Waist", "Hip", "Rise", "Outseam", "Ankle", "Elastic width", "Cuff height" },
                Defaults = new[] { 80, 100, 28, 100, 24, 4, 7 },
                Minimums = new[] { 56, 76, 20, 70, 18, 3, 4 },
                Maximums = new[] { 130, 150, 36, 115, 36, 7, 12 },
                Cut = v => JoggersRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6]),
                SeparateLays = true,
                FitCheck = "I have checked cuff stretch",
                Pieces = "Pieces: two fronts, two backs, waistband and two cuffs.",
                SewingOrder = new[] { "Join each front to its back at the inseam.", "Sew the crotch seam.", "Sew the side seams.", "Make the elastic casing and thread the elastic.", "Attach the cuffs, stretching them to fit." }
            },
            new GarmentDefinition
            {
                Name = "A-line dress",
                Steps = new[] { "Fold", "Measure", "Neckline", "Shoulder", "Armhole", "Side seam", "Hem" },
                Instructions = new[]
                {
                    "Align the fold with the guide. Check the grain before placing each piece.",
                    "Check the layout dimensions. Do not cut the measurement guides.",
                    "Follow the neckline curve.", "Follow the shoulder edge.",
                    "Follow the armhole curve.", "Follow the flared side seam.", "Follow the curved hem."
                },
                Measurements = new[] { "Neck", "Shoulder", "Bust", "Hip", "Dress length", "Hem flare per side" },
                Defaults = new[] { 36, 38, 90, 98, 100, 12 },
                Minimums = new[] { 28, 30, 70, 70, 70, 4 },
                Maximums = new[] { 50, 50, 140, 150, 150, 30 },
                Cut = v => ALineDressRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5]),
                Pieces = "Pieces: front and back, each on the fold. Check neckline and fit before cutting real fabric.",
                SewingOrder = new[] { "Join the shoulders.", "Finish the neckline.", "Finish the armholes with facing or binding.", "Sew the side seams.", "Hem the dress." }
            },
            new GarmentDefinition
            {
                Name = "Sheath dress",
                Steps = new[] { "Fold", "Measure", "Neckline", "Shoulder", "Armhole", "Mark waist dart", "Side seam", "Hem" },
                Instructions = new[] { "Align each piece on the fold.", "Check the layout dimensions. Do not cut the guides.",
                    "Follow the neckline curve.", "Follow the shoulder edge.", "Follow the armhole curve.",
                    "Transfer the dashed waist dart to the fabric. Do not cut the dart.", "Follow the shaped side seam.", "Follow the hem guide." },
                Measurements = new[] { "Neck", "Shoulder", "Bust", "Waist", "Hip", "Dress length", "Nape to waist" },
                Defaults = new[] { 36, 38, 90, 72, 98, 95, 40 },
                Minimums = new[] { 28, 30, 70, 50, 70, 70, 32 },
                Maximums = new[] { 50, 50, 140, 120, 150, 150, 50 },
                Cut = v => SheathDressRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6]),
                Pieces = "Pieces: front and back on the fold, with waist darts marked. Check fit and closure on a toile.",
                SewingOrder = new[] { "Stitch the waist darts.", "Join the shoulders.", "Insert the closure.", "Finish the neckline and armholes.", "Sew the side seams and hem." }
            },
            new GarmentDefinition
            {
                Name = "Wrap dress",
                Steps = new[] { "Fold", "Measure", "Back", "Wrap front", "Sleeve", "Tie belt" },
                Instructions = new[] { "Align the back piece on the fold.", "Check the maximum footprint across separate lays.",
                    "Cut one back on the fold.", "Cut two mirrored wrap fronts.", "Cut two mirrored sleeves.", "Cut two tie belts." },
                Measurements = new[] { "Neck", "Shoulder", "Bust", "Waist", "Hip", "Dress length", "Nape to waist", "Sleeve length", "Round sleeve" },
                Defaults = new[] { 36, 38, 90, 72, 98, 105, 40, 25, 30 },
                Minimums = new[] { 28, 30, 70, 50, 70, 70, 32, 10, 22 },
                Maximums = new[] { 50, 50, 140, 120, 150, 150, 50, 60, 46 },
                Cut = v => WrapDressRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8]),
                SeparateLays = true,
                FitCheck = "I have reviewed fit and coverage",
                Pieces = "Pieces: one back, two fronts, two sleeves and two ties.",
                SewingOrder = new[] { "Join the fronts to the back at the shoulders.", "Set in the sleeves.", "Sew the sleeve and side seams, leaving the tie opening.", "Make and attach the tie belts.", "Finish the front edges and hem." }
            },
            new GarmentDefinition
            {
                Name = "Maxi gown",
                Steps = new[] { "Fold", "Measure", "Bodice neckline", "Shoulder", "Armhole", "Bodice side and waist", "Skirt waist", "Skirt side", "Skirt hem" },
                Instructions = new[] { "Align the bodice on the fold.", "Check the maximum footprint across both lays.",
                    "Cut the bodice neckline.", "Cut the shoulder.", "Cut the armhole.", "Cut the bodice side and waist.",
                    "Reposition fresh folded fabric for the skirt and cut the waist curve.", "Cut the skirt side.", "Cut the curved skirt hem." },
                Measurements = new[] { "Neck", "Shoulder", "Bust", "Waist", "Bodice length", "Skirt length", "Hem sweep" },
                Defaults = new[] { 36, 38, 90, 70, 40, 110, 280 },
                Minimums = new[] { 28, 30, 70, 50, 32, 80, 160 },
                Maximums = new[] { 50, 50, 140, 120, 50, 130, 500 },
                Cut = v => MaxiGownRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6]),
                Validate = v => v[4] <= v[2] / 5.0 + 3.5 ? "Bodice length must extend below the armhole. Increase the bodice length." : null,
                SeparateLays = true,
                FitCheck = "I have reviewed bodice fit and closure",
                Pieces = "Pieces: bodice front and back, and skirt front and back.",
                SewingOrder = new[] { "Join the bodice shoulders and finish the neckline.", "Finish the armholes and sew the bodice sides.", "Sew the skirt side seams.", "Join bodice to skirt at the waist.", "Insert the closure and hem the skirt." }
            },
            new GarmentDefinition
            {
                Name = "Bubu gown",
                Steps = new[] { "Fold", "Measure", "Round neck", "Shoulder and sleeve", "Sleeve opening", "Underarm and side", "Hem" },
                Instructions = new[] { "Align each piece on the fold.", "Check the layout dimensions and grain.",
                    "Cut the round neckline.", "Cut the shoulder and integrated sleeve top.", "Cut the sleeve end; leave it open when sewing.",
                    "Cut the curved underarm and side edge.", "Cut the ankle hem." },
                Measurements = new[] { "Neck", "Shoulder", "Bust", "Hip", "Full length", "Sleeve length", "Sleeve opening" },
                Defaults = new[] { 38, 40, 100, 110, 140, 45, 50 },
                Minimums = new[] { 28, 30, 76, 80, 100, 25, 30 },
                Maximums = new[] { 54, 56, 150, 160, 165, 65, 80 },
                Cut = v => BubuGownRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6]),
                Pieces = "Pieces: front and back on the fold with integrated batwing sleeves.",
                SewingOrder = new[] { "Finish the round neckline.", "Join the shoulder and sleeve tops.", "Finish the sleeve openings.", "Sew the underarm and side seams.", "Hem the gown." }
            },
            new GarmentDefinition
            {
                Name = "Short-sleeve kaftan",
                Steps = KaftanSteps, Instructions = KaftanInstructions,
                Measurements = KaftanMeasurements.Take(9).ToArray(),
                Defaults = new[] { 40, 46, 104, 108, 140, 25, 36, 30, 22 },
                Minimums = new[] { 28, 30, 70, 70, 100, 12, 22, 10, 10 },
                Maximums = new[] { 60, 64, 160, 160, 165, 40, 56, 50, 35 },
                Cut = v => KaftanRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], null),
                SeparateLays = true, FoldWithPlacket = true, FitCheck = KaftanFitCheck, Pieces = KaftanPieces,
                SewingOrder = new[] { "Make the front placket.", "Finish the neckline.", "Join the shoulders.", "Set in the sleeves and sew the sleeve and side seams, leaving the slits open.", "Finish the slits and hem the sleeves and body." }
            },
            new GarmentDefinition
            {
                Name = "Long-sleeve kaftan",
                Steps = KaftanSteps, Instructions = KaftanInstructions,
                Measurements = KaftanMeasurements,
                Defaults = new[] { 40, 46, 104, 108, 140, 58, 36, 30, 22, 28 },
                Minimums = new[] { 28, 30, 70, 70, 100, 40, 22, 10, 10, 16 },
                Maximums = new[] { 60, 64, 160, 160, 165, 75, 56, 50, 35, 40 },
                Cut = v => KaftanRecipe.Cut(v[0], v[1], v[2], v[3], v[4], v[5], v[6], v[7], v[8], v[9]),
                SeparateLays = true, FoldWithPlacket = true, FitCheck = KaftanFitCheck, Pieces = KaftanPieces,
                SewingOrder = new[] { "Make the front placket.", "Finish the neckline.", "Join the shoulders.", "Set in the sleeves and sew the sleeve and side seams, leaving the slits open.", "Finish the slits and cuffs, then hem the body." }
            }
        };

        public static IReadOnlyList<GarmentDefinition> All { get; } = Garments.Concat(new[] {
            AgbadaRecipe.Definition(), DashikiRecipe.Definition(), TailoringRecipes.Corset(),
            TailoringRecipes.Jacket(true), TailoringRecipes.Jacket(false)
        }).ToArray();
    }
}

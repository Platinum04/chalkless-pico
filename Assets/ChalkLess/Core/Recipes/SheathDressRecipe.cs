using System;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    public static class SheathDressRecipe
    {
        public static (double WidthCm, double LengthCm, Point[][][] CutSteps, Point[][][] StitchSteps, string FitWarning)
            Cut(double neck, double shoulder, double bust, double waist, double hip, double length, double waistLength)
        {
            var draft = ALineDressRecipe.Draft(neck, shoulder, bust, hip, length, 0, 2).StitchDraft;
            double armhole = bust / 5 + 3;
            double waistDepth = Math.Max(armhole + 6, waistLength);
            double hipWidth = hip / 4 + 2;
            double dartWidth = Math.Min(5, Math.Max(2, (bust - waist) / 8));
            double dartCenter = (bust / 4 + 3) / 2;
            draft[5][0] = new Point[] { (bust / 4 + 3, armhole), (waist / 4 + 2 + dartWidth, waistDepth),
                (hipWidth, Math.Min(length - 10, waistDepth + 20)), (hipWidth - 2, length) };
            draft[6][0] = new Point[] { (hipWidth - 2, length), (0, length) };
            var outline = BubaConstruction.PrepareOutline(draft, (step, line) => (hipWidth / 2, length / 2),
                (step, segment) => step == 2 ? 1 : step == 6 ? 3 : 1.5);
            double shift = outline.StitchSteps[3][0][0].Item2;
            var cuts = new Point[8][][];
            var stitches = new Point[8][][];
            Array.Copy(outline.CutSteps, cuts, 5);
            Array.Copy(outline.StitchSteps, stitches, 5);
            cuts[5] = Array.Empty<Point[]>();
            stitches[5] = new[] { new Point[] { (dartCenter, armhole + 3 + shift),
                (dartCenter + dartWidth / 2, waistDepth + shift), (dartCenter, Math.Min(length - 4, waistDepth + 14) + shift),
                (dartCenter - dartWidth / 2, waistDepth + shift), (dartCenter, armhole + 3 + shift) } };
            Array.Copy(outline.CutSteps, 5, cuts, 6, 2);
            Array.Copy(outline.StitchSteps, 5, stitches, 6, 2);
            return ALineDressRecipe.FitFabric((outline.WidthCm, outline.LengthCm, cuts, stitches));
        }
    }
}

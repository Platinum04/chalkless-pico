using System;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    public static class JoggersRecipe
    {
        public static PatternDraft
            Cut(double waist, double hip, double rise, double length, double ankle, double elasticWidth, double cuffHeight)
        {
            double opening = Math.Max(waist + 2, hip + 4);
            double quarter = opening / 4;
            double legLength = length - cuffHeight;
            double legOpening = (ankle + 8) / 2;
            return PalazzoRecipe.PrepareLays(new[]
            {
                PalazzoRecipe.Leg(hip / 4 + 4, quarter, hip / 16, rise, legLength, legOpening - 1, 0),
                // Back waist rises 2 cm; keep the slanted edge length equal to the quarter opening.
                PalazzoRecipe.Leg(hip / 4 + 6, Math.Sqrt(Math.Max(0, quarter * quarter - 4)), hip / 10, rise, legLength, legOpening + 1, -2),
                Rectangle((elasticWidth + 0.5) * 2, opening),
                Rectangle(cuffHeight * 2, ankle)
            }, new[] { PalazzoRecipe.FrontLegLabel, PalazzoRecipe.BackLegLabel, "Elastic casing · Cut 1", "Cuff · Cut 2" },
                false, $"Cuffs must stretch at least {Math.Ceiling(800 / ankle)}% to fit the leg opening. Check your rib fabric.");
        }

        private static Point[] Rectangle(double width, double length) =>
            new Point[] { (0, 0), (width, 0), (width, length), (0, length) };
    }
}

namespace ChalkLess.Core
{
    /// <summary>Seam allowances added outside the stitch line, in cm.</summary>
    public static class Allowances
    {
        public const double Neckline = 1;
        public const double Seam = 1.5;
        public const double Hem = 3;
    }

    /// <summary>The stand-in fabric piece the cut layout must fit, in cm.</summary>
    public static class StandInFabric
    {
        public const double WidthCm = 150;
        public const double LengthCm = 80;

        public static bool Fits(double widthCm, double lengthCm) => widthCm <= WidthCm && lengthCm <= LengthCm;
    }
}

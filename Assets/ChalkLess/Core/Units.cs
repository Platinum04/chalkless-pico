namespace ChalkLess.Core
{
    /// <summary>
    /// The one place lengths change unit. Measurements are entered in cm, stored and computed
    /// in mm, and converted to metres only at render time.
    /// </summary>
    public static class Units
    {
        public const double MmPerCm = 10, MmPerMetre = 1000;

        public static double CmToMm(double cm) => cm * MmPerCm;
        public static double MmToCm(double mm) => mm / MmPerCm;
        public static double MmToMetres(double mm) => mm / MmPerMetre;
        public static double MetresToMm(double metres) => metres * MmPerMetre;
    }
}

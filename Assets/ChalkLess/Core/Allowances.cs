using System;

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

    /// <summary>The fabric piece laid on the worktable, in cm. Limited to what the table can show.</summary>
    public readonly struct FabricSize
    {
        public const double MinWidthCm = 60, MaxWidthCm = 180, MinLengthCm = 40, MaxLengthCm = 90;
        public static readonly FabricSize StandIn = new FabricSize(StandInFabric.WidthCm, StandInFabric.LengthCm);

        public double WidthCm { get; }
        public double LengthCm { get; }

        public FabricSize(double widthCm, double lengthCm)
        {
            WidthCm = Math.Max(MinWidthCm, Math.Min(MaxWidthCm, widthCm));
            LengthCm = Math.Max(MinLengthCm, Math.Min(MaxLengthCm, lengthCm));
        }

        public bool Fits(double widthCm, double lengthCm) => widthCm <= WidthCm && lengthCm <= LengthCm;
    }
}

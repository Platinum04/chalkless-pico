using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    public static class ALineDressRecipe
    {
        public static (double WidthCm, double LengthCm, Point[][][] StitchDraft)
            Draft(double neck, double shoulder, double bust, double hip, double length, double hemFlare)
        {
            double neckWidth = neck / 6 + 1;
            double neckDepth = neck / 5 + 3;
            double halfShoulder = shoulder / 2;
            double bustWidth = bust / 4 + 3;
            double armholeDepth = bust / 5 + 3;
            double hemWidth = Math.Max(bustWidth, hip / 4 + 2) + hemFlare;

            var neckline = Sample(12, angle => (neckWidth * Math.Cos(angle), neckDepth * Math.Sin(angle)));
            var armhole = Sample(10, angle => (halfShoulder + (bustWidth - halfShoulder) * (1 - Math.Cos(angle)),
                4 + (armholeDepth - 4) * Math.Sin(angle)));
            var paths = new Point[][][]
            {
                new[] { new Point[] { (0, -2), (0, length + 2) } },
                Array.Empty<Point[]>(),
                new[] { neckline },
                new[] { new Point[] { (neckWidth, 0), (halfShoulder, 4) } },
                new[] { armhole },
                new[] { new Point[] { (bustWidth, armholeDepth), (hemWidth, length - 1.5) } },
                new[] { new Point[] { (hemWidth, length - 1.5), (hemWidth / 2, length - 0.3), (0, length) } }
            };
            return (paths.Skip(2).SelectMany(group => group).SelectMany(path => path).Max(point => point.Item1), length, paths);
        }

        private static Point[] Sample(int segments, Func<double, Point> point) =>
            Enumerable.Range(0, segments + 1).Select(index => point(index * Math.PI / (2 * segments))).ToArray();
    }
}

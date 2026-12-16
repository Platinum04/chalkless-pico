using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core.Tests
{
    public class DefaultDraftSnapshotTests
    {
        private const string Folder = "Assets/ChalkLess/Tests/Editor/DefaultDrafts";
        private static IEnumerable<string> Styles => GarmentCatalog.All.Select(style => style.Name);

        [Test]
        public void CatalogMatchesRecordedStyles()
        {
            var recorded = Directory.GetFiles(Folder, "*.txt").Select(Path.GetFileNameWithoutExtension);
            CollectionAssert.AreEquivalent(recorded, Styles);
        }

        [TestCaseSource(nameof(Styles))]
        public void DefaultDraftMatchesSnapshot(string name)
        {
            var style = GarmentCatalog.All.Single(item => item.Name == name);
            var path = Path.Combine(Folder, name + ".txt");
            var actual = Snapshot(style).ToArray();
            // A changed draft is written to build/outputs so it can be previewed; the golden file is only replaced by hand.
            if (!File.ReadAllLines(path).SequenceEqual(actual))
            {
                Directory.CreateDirectory("build/outputs/draft-snapshots");
                File.WriteAllLines(Path.Combine("build/outputs/draft-snapshots", name + ".txt"), actual);
            }
            CollectionAssert.AreEqual(File.ReadAllLines(path), actual, name);
        }

        // Six fractional cm digits retain sub-micron differences while ignoring numerical noise.
        private static string Number(double value) =>
            (System.Math.Round(value, 6) == 0 ? 0d : value).ToString("0.000000", CultureInfo.InvariantCulture);
        private static string Coordinates(Point point) => Number(point.Item1) + "," + Number(point.Item2);

        private static IEnumerable<string> Lines(string label, Point[][] paths)
        {
            yield return label + " paths=" + paths.Length;
            for (int i = 0; i < paths.Length; i++)
                yield return "  path " + i + " " + string.Join(" ", paths[i].Select(Coordinates));
        }

        private static IEnumerable<string> Snapshot(GarmentDefinition style)
        {
            var draft = style.Cut(style.Defaults);
            yield return style.Name + " | default measurements (cm): " + string.Join(",", style.Defaults);
            yield return "dimensions (cm): " + Number(draft.WidthCm) + " x " + Number(draft.LengthCm);
            foreach (var layer in new[] { ("cut", draft.CutSteps), ("stitch", draft.StitchSteps) })
                for (int step = 0; step < layer.Item2.Length; step++)
                    foreach (string line in Lines(layer.Item1 + " step " + step, layer.Item2[step]))
                        yield return line;
            foreach (var mark in PatternMarks.For(draft))
            {
                yield return "mark " + mark.Kind + " step " + mark.Step + " | " + mark.Label
                    + " | at " + Coordinates(mark.LabelAt) + " | direction " + Coordinates(mark.LabelDirection);
                foreach (string line in Lines("mark geometry", mark.Paths))
                    yield return line;
            }
        }
    }
}

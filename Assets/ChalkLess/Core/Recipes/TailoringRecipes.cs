using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    internal static class TailoringRecipes
    {
        // Separate lays keep every piece at its drafted size. All dimensions are stitch-line cm.
        private static GarmentDefinition Style(string name, string[] fields, int[] defaults, int[] min, int[] max,
            string[] pieces, Func<int[], Point[][]> draw, string[] sewing)
        {
            const string warning = "Development pattern. Sew a toile and verify fit and mating seams before cutting final cloth.";
            return new GarmentDefinition
            {
                Name = name, Measurements = fields, Defaults = defaults, Minimums = min, Maximums = max,
                SeparateLays = true, Pieces = string.Join("; ", pieces), SewingOrder = sewing,
                Steps = new[] { "Prepare fabric", "Measure" }.Concat(pieces.Select(p => p.Split('·')[0].Trim())).ToArray(),
                Instructions = new[] { "Prepare a separate lay for each piece.", "Check grain and dimensions against your tape." }
                    .Concat(pieces.Select(p => p + ". Follow the outer line. The dashed line is the sewing line.")).ToArray(),
                FitCheck = "I am preparing a test garment",
                Cut = v => PalazzoRecipe.PrepareLays(draw(v).Select(Clockwise).ToArray(), pieces, false, warning)
            };
        }

        // The allowance offsetter expects positive signed area on the drafting axes.
        private static Point[] Clockwise(Point[] p)
        {
            double area = 0;
            for (int i = 0; i < p.Length; i++)
            {
                var next = p[(i + 1) % p.Length];
                area += p[i].Item1 * next.Item2 - next.Item1 * p[i].Item2;
            }
            return area >= 0 ? p : p.Reverse().ToArray();
        }

        private static Point[] Rectangle(double width, double height) =>
            new Point[] { (0,0), (width,0), (width,height), (0,height) };

        public static GarmentDefinition Tunic(bool agbada)
        {
            string[] labels = { "Front · Cut 2 mirrored", "Back · Cut 2 mirrored" };
            if (agbada) labels = labels.Append("Wing · Cut 4").ToArray();
            var tunic = Style(agbada ? "Agbada" : "Dashiki",
                new[] { "Neck", "Shoulder", "Chest", "Hip", "Length", "Shoulder to sleeve end", "Sleeve opening depth", "V depth" },
                agbada ? new[] {42,48,108,112,140,68,40,18} : new[] {40,46,104,104,74,22,23,12},
                new[] {28,32,70,70,50,12,14,8}, new[] {56,62,150,160,155,80,46,25}, labels, v =>
                {
                    double neck = v[0]/6d, reach = v[1]/2d + v[5], hip = v[3]/4d + (agbada ? 12 : 7);
                    double bust = v[2]/4d + (agbada ? 12 : 7);
                    double body = Math.Max(bust, hip);
                    double end = agbada ? body : Math.Max(reach, bust + 3);
                    Point[] Panel(double depth) => new Point[] { (0,depth), (neck,0), (end,4),
                        (end,4 + v[6]), (agbada ? body : bust, agbada ? v[4] : Math.Min(v[4]-3,8 + v[6])),
                        (0,v[4]) };
                    var pieces = new[] { Panel(v[7]), Panel(2.5) };
                    if (!agbada)
                        return pieces.Select(p => p.Take(5).Append(((double)hip, (double)v[4])).Append(p[5]).ToArray()).ToArray();
                    return pieces.Append(Rectangle(Math.Max(5, reach-body), v[4]-4)).ToArray();
                }, agbada ? new[] { "Join the centre front and back seams and finish the V neck.", "Attach wings to the body sides.", "Join shoulders and wing tops. Leave sleeve openings and finish side edges and hem." }
                    : new[] { "Join the centre seams and bind the V neck.", "Join shoulders and stitch the underarm and side seams.", "Finish the sleeve openings and hem." });
            tunic.Validate = v => v[4] <= 4 + v[6] + (agbada ? 0 : 3)
                ? "The sleeve opening reaches the hem. Increase garment length or reduce sleeve opening depth."
                : null;
            return tunic;
        }

        public static GarmentDefinition Corset()
        {
            string[] panels = { "Centre front", "Side front", "Front side", "Back side", "Side back", "Centre back" };
            return Style("Ladies' corset", new[] { "Bust", "Waist", "Hip", "Top to waist", "Waist to hip" },
                new[] {88,70,96,28,18}, new[] {65,50,70,18,12}, new[] {145,130,155,38,28},
                panels.Select(p => p + " · Cut 2 mirrored").ToArray(), v =>
                {
                    double[] shares = { .18,.19,.15,.15,.17,.16 };
                    return shares.Select(share =>
                    {
                        // Distribute each circumference change equally across the six panels.
                        // Adjacent edges then travel equal distances between fitting levels.
                        double bust = v[0]*share/2, waist = bust + (v[1]-v[0])/12d, hip = bust + (v[2]-v[0])/12d;
                        return new Point[] { (-bust/2,0),(bust/2,0),(waist/2,v[3]),(hip/2,v[3]+v[4]),
                            (-hip/2,v[3]+v[4]),(-waist/2,v[3]) };
                    }).ToArray();
                }, new[] { "Baste each mirrored half in panel order.", "Join centre front and fit the toile with centre back pinned at the seam line.", "Mark closure and boning positions during fitting." });
        }

        public static GarmentDefinition Jacket(bool suit)
        {
            string[] fields = { "Neck", "Shoulder", "Chest", "Waist", "Jacket length", "Sleeve length", "Upper arm" };
            string[] pieces = { "Front with lapel · Cut 2 mirrored", "Back · Cut 2 mirrored", "Sleeve · Cut 2 mirrored", "Front facing · Cut 2 mirrored" };
            if (suit)
            {
                fields = fields.Concat(new[] { "Hip", "Rise", "Outseam", "Leg hem" }).ToArray();
                pieces = pieces.Concat(new[] { PalazzoRecipe.FrontLegLabel, PalazzoRecipe.BackLegLabel, "Waistband · Cut 1" }).ToArray();
            }
            return Style(suit ? "Suit" : "Blazer", fields,
                new[] {40,46,100,88,72,62,36,100,27,104,42}.Take(fields.Length).ToArray(),
                new[] {28,32,76,58,55,40,24,76,20,72,30}.Take(fields.Length).ToArray(),
                new[] {54,60,150,135,90,76,52,155,38,125,65}.Take(fields.Length).ToArray(),
                pieces, v =>
                {
                    double neck = v[0]/6d, shoulder = v[1]/2d, chest = v[2]/4d + 7;
                    double armDepth = v[2]/5d + 4, waist = v[3]/4d + 5;
                    var buba = BubaRecipe.Draft(v[0],v[1],v[2],v[4],v[5],v[6],v[2]);
                    var armhole = buba.Steps[5][0].Take(11);
                    var side = armhole.Concat(new Point[] { (waist,armDepth + (v[4]-armDepth)*.4),(chest,v[4]) }).ToArray();
                    Point[] lapel = { (-3,v[4]),(-3,v[4]*.54),(neck+4,12),(neck,0) };
                    var front = lapel.Concat(side).ToArray();
                    var back = new Point[] { (0,2.5),(neck,0) }.Concat(side).Append((0d,(double)v[4])).ToArray();
                    var sleeve = buba.Steps[4][0];
                    var facing = lapel.Concat(new Point[] { (Math.Min(shoulder,neck+5),1),(5,v[4]*.54),(5,v[4]) }).ToArray();
                    var jacket = new[] { front,back,sleeve.Take(sleeve.Length-1).ToArray(),facing };
                    if (!suit) return jacket;
                    double q = (v[3]+2)/4d;
                    return jacket.Concat(new[] { PalazzoRecipe.Leg(v[7]/4d+3,q,v[7]/16d,v[8],v[9],v[10]/2d-1,0),
                        PalazzoRecipe.Leg(v[7]/4d+5,Math.Sqrt(q*q-4),v[7]/10d,v[8],v[9],v[10]/2d+1,-2),
                        Rectangle(8,v[3]+5) }).ToArray();
                }, suit ? new[] { "Join jacket back and shoulders. Apply front facings and bind the back neck.", "Set sleeves and fit jacket sides on the toile.", "Join trouser legs, crotch and waistband. Fit and mark hems." }
                    : new[] { "Join centre back and shoulders.", "Apply front facings, bind back neck and press lapels.", "Set sleeves, sew sides and fit the toile before hemming." });
        }
    }
}

using System;
using System.Linq;
using Point = System.ValueTuple<double, double>;

namespace ChalkLess.Core
{
    /// <summary>
    /// A garment's cutting layout, in cm with 2D drafting axes (X right, Y down the fabric).
    /// <see cref="CutSteps"/> and <see cref="StitchSteps"/> are indexed by guide step; each step holds
    /// zero or more polylines. Step 0 is the fold line(s); step 1 is the measuring step (no lines).
    /// </summary>
    public sealed class PatternDraft
    {
        public double WidthCm { get; }
        public double LengthCm { get; }
        /// <summary>Cutting lines (stitch line plus seam allowance) per guide step.</summary>
        public Point[][][] CutSteps { get; }
        /// <summary>Stitch lines per guide step, drawn dashed.</summary>
        public Point[][][] StitchSteps { get; }
        /// <summary>Fit note the user must acknowledge before cutting, or null.</summary>
        public string FitWarning { get; }

        public PatternMark[] PieceLabels { get; }

        public PatternDraft(double widthCm, double lengthCm, Point[][][] cutSteps, Point[][][] stitchSteps,
            string fitWarning, PatternMark[] pieceLabels = null)
        {
            if (cutSteps == null) throw new ArgumentNullException(nameof(cutSteps));
            if (stitchSteps == null) throw new ArgumentNullException(nameof(stitchSteps));
            WidthCm = widthCm;
            LengthCm = lengthCm;
            CutSteps = cutSteps;
            StitchSteps = stitchSteps;
            FitWarning = fitWarning;
            PieceLabels = pieceLabels ?? Array.Empty<PatternMark>();
        }

        public bool FitsStandInFabric => StandInFabric.Fits(WidthCm, LengthCm);

        internal PatternDraft LabelLay(int displayStep, string caption, params int[] outlineSteps)
        {
            var outline = outlineSteps.SelectMany(step => StitchSteps[step]).SelectMany(path => path).ToArray();
            var label = PatternMark.PieceOnOutline(displayStep, caption, outline);
            return new PatternDraft(WidthCm, LengthCm, CutSteps, StitchSteps, FitWarning,
                PieceLabels.Append(label).ToArray());
        }

        public void Deconstruct(out double widthCm, out double lengthCm, out Point[][][] cutSteps,
            out Point[][][] stitchSteps, out string fitWarning)
        {
            widthCm = WidthCm;
            lengthCm = LengthCm;
            cutSteps = CutSteps;
            stitchSteps = StitchSteps;
            fitWarning = FitWarning;
        }

        // Lets the recipes keep building their result as a tuple internally.
        public static implicit operator PatternDraft((double WidthCm, double LengthCm, Point[][][] CutSteps,
            Point[][][] StitchSteps, string FitWarning) draft) =>
            new PatternDraft(draft.WidthCm, draft.LengthCm, draft.CutSteps, draft.StitchSteps, draft.FitWarning);
    }
}

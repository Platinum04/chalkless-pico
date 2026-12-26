using System;

namespace ChalkLess.Core
{
    /// <summary>A point on the table plane in mm. X runs right along the tailor's near edge, Y away from them.</summary>
    public readonly struct TablePoint
    {
        public double XMm { get; }
        public double YMm { get; }

        public TablePoint(double xMm, double yMm)
        {
            XMm = xMm;
            YMm = yMm;
        }

        public static TablePoint operator +(TablePoint a, TablePoint b) => new TablePoint(a.XMm + b.XMm, a.YMm + b.YMm);
        public static TablePoint operator -(TablePoint a, TablePoint b) => new TablePoint(a.XMm - b.XMm, a.YMm - b.YMm);
        public static TablePoint operator *(TablePoint a, double k) => new TablePoint(a.XMm * k, a.YMm * k);
        public double Length => Math.Sqrt(XMm * XMm + YMm * YMm);
        public static double Distance(TablePoint a, TablePoint b) => (a - b).Length;
        public override string ToString() => $"({XMm:0.##}, {YMm:0.##}) mm";
    }

    /// <summary>
    /// Rigid pose of the fabric rectangle on the table: the near-left corner and the direction of the
    /// near edge. Width runs along the near edge, length away from the tailor. Never scales the fabric.
    /// </summary>
    public readonly struct FabricPose
    {
        public TablePoint NearLeft { get; }
        public double YawDeg { get; }
        public double WidthMm { get; }
        public double LengthMm { get; }

        public FabricPose(TablePoint nearLeft, double yawDeg, double widthMm, double lengthMm)
        {
            NearLeft = nearLeft;
            YawDeg = yawDeg;
            WidthMm = widthMm;
            LengthMm = lengthMm;
        }

        private TablePoint WidthAxis => new TablePoint(Math.Cos(YawDeg * Math.PI / 180), Math.Sin(YawDeg * Math.PI / 180));
        // Length axis is the width axis turned 90° toward "away from the tailor".
        private TablePoint LengthAxis => new TablePoint(-WidthAxis.YMm, WidthAxis.XMm);

        public TablePoint NearRight => NearLeft + WidthAxis * WidthMm;
        public TablePoint FarLeft => NearLeft + LengthAxis * LengthMm;
        public TablePoint FarRight => NearRight + LengthAxis * LengthMm;
        public TablePoint[] Corners => new[] { NearLeft, NearRight, FarRight, FarLeft };

        /// <summary>Shift in table axes; the corners keep their shape.</summary>
        public FabricPose Translated(double dxMm, double dyMm) =>
            new FabricPose(NearLeft + new TablePoint(dxMm, dyMm), YawDeg, WidthMm, LengthMm);

        /// <summary>Turn about the near-left corner, which stays fixed.</summary>
        public FabricPose Rotated(double deltaDeg) => new FabricPose(NearLeft, YawDeg + deltaDeg, WidthMm, LengthMm);
    }

    public enum CornerResult { Accepted, CoincidentPoints, WidthMismatch }

    public enum NudgeStep { Fine, Coarse }

    public enum AlignmentState { Editing, Preview, Locked }

    public static class FabricAlignment
    {
        /// <summary>Emulator default, pending tailor trials. A mismatch equal to it is accepted.</summary>
        public const double WidthToleranceMm = 5;
        /// <summary>Picks closer than this cannot define an edge direction.</summary>
        public const double MinEdgeMm = 1;

        public static double TranslateStepMm(NudgeStep step) => step == NudgeStep.Fine ? 1 : 10;
        public static double RotateStepDeg(NudgeStep step) => step == NudgeStep.Fine ? 0.1 : 1;

        /// <summary>
        /// Build the fabric pose from the near-left (A) and near-right (B) corners as picked on the table.
        /// The declared width is kept; B only sets the direction. A width mismatch is reported, never fixed.
        /// </summary>
        public static CornerResult FromCorners(TablePoint a, TablePoint b, double widthMm, double lengthMm,
            out FabricPose pose, out double measuredWidthMm)
        {
            if (!(widthMm > 0) || !(lengthMm > 0) || double.IsInfinity(widthMm) || double.IsInfinity(lengthMm))
                throw new ArgumentOutOfRangeException(nameof(widthMm), "Fabric width and length must be positive and finite.");
            measuredWidthMm = TablePoint.Distance(a, b);
            pose = default;
            if (measuredWidthMm < MinEdgeMm) return CornerResult.CoincidentPoints;
            var edge = b - a;
            pose = new FabricPose(a, Math.Atan2(edge.YMm, edge.XMm) * 180 / Math.PI, widthMm, lengthMm);
            return Math.Abs(measuredWidthMm - widthMm) > WidthToleranceMm ? CornerResult.WidthMismatch : CornerResult.Accepted;
        }

        /// <summary>Largest distance between matching corners of two poses (catches far-corner error from a small yaw).</summary>
        public static double MaxCornerDisplacementMm(FabricPose expected, FabricPose observed)
        {
            var e = expected.Corners;
            var o = observed.Corners;
            double max = 0;
            for (int i = 0; i < e.Length; i++) max = Math.Max(max, TablePoint.Distance(e[i], o[i]));
            return max;
        }
    }

    /// <summary>
    /// Setup states: edit corners, preview, then Lock after the tailor confirms both corners and the
    /// 100 mm test square. A locked pose refuses every edit until Re-align. Nothing here advances a cut.
    /// </summary>
    public sealed class AlignmentSession
    {
        public AlignmentState State { get; private set; } = AlignmentState.Editing;
        public FabricPose? Pose { get; private set; }
        public bool ScaleChecked { get; private set; }

        public CornerResult SetCorners(TablePoint a, TablePoint b, double widthMm, double lengthMm, out double measuredWidthMm)
        {
            measuredWidthMm = 0;
            if (State == AlignmentState.Locked) throw new InvalidOperationException("Re-align before changing a locked alignment.");
            var result = FabricAlignment.FromCorners(a, b, widthMm, lengthMm, out var pose, out measuredWidthMm);
            if (result != CornerResult.Accepted) return result;
            Pose = pose;
            ScaleChecked = false;
            State = AlignmentState.Preview;
            return result;
        }

        public void ConfirmScaleCheck()
        {
            if (State != AlignmentState.Preview) throw new InvalidOperationException("Place both corners before checking the test square.");
            ScaleChecked = true;
        }

        /// <summary>Returns false (and changes nothing) when locked or before corners are set.</summary>
        public bool Nudge(double dxMm, double dyMm, double rotateDeg)
        {
            if (State != AlignmentState.Preview || Pose == null) return false;
            Pose = Pose.Value.Translated(dxMm, dyMm).Rotated(rotateDeg);
            ScaleChecked = false; // a moved pose needs a fresh square check
            return true;
        }

        public bool Lock()
        {
            if (State != AlignmentState.Preview || !ScaleChecked) return false;
            State = AlignmentState.Locked;
            return true;
        }

        /// <summary>One-tap Re-align: drop corners and checks, back to editing.</summary>
        public void ReAlign()
        {
            State = AlignmentState.Editing;
            Pose = null;
            ScaleChecked = false;
        }
    }

    public enum DriftStatus { Ok, Drifting, Warning, Unverified }

    /// <summary>
    /// Warns when an independently observed fabric pose stays more than the threshold away from the
    /// locked pose for the hold time. No observation means "unverified", never "ok".
    /// </summary>
    public sealed class DriftMonitor
    {
        /// <summary>Emulator defaults, pending trials.</summary>
        public const double ThresholdMm = 5, HoldSeconds = 0.5;

        private double exceededFor;

        public DriftStatus Update(FabricPose locked, FabricPose? observed, double deltaSeconds) =>
            Update(observed == null ? (double?)null : FabricAlignment.MaxCornerDisplacementMm(locked, observed.Value), deltaSeconds);

        /// <param name="displacementMm">Largest corner movement since Lock, or null when it cannot be observed.</param>
        public DriftStatus Update(double? displacementMm, double deltaSeconds)
        {
            if (displacementMm == null)
            {
                exceededFor = 0;
                return DriftStatus.Unverified;
            }
            if (displacementMm.Value <= ThresholdMm)
            {
                exceededFor = 0;
                return DriftStatus.Ok;
            }
            exceededFor += deltaSeconds;
            return exceededFor >= HoldSeconds ? DriftStatus.Warning : DriftStatus.Drifting;
        }
    }
}

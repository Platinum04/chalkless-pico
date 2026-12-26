using System;
using ChalkLess.Core;
using NUnit.Framework;

namespace ChalkLess.Core.Tests
{
    public class FabricAlignmentTests
    {
        private const double Tol = 1e-6;
        private static readonly TablePoint Origin = new TablePoint(0, 0);

        private static void AssertPoint(TablePoint actual, double x, double y, double tol = Tol)
        {
            Assert.That(actual.XMm, Is.EqualTo(x).Within(tol), $"x of {actual}");
            Assert.That(actual.YMm, Is.EqualTo(y).Within(tol), $"y of {actual}");
        }

        // ---- Units

        [Test]
        public void UnitsRoundTrip()
        {
            Assert.That(Units.CmToMm(12.5), Is.EqualTo(125));
            Assert.That(Units.MmToCm(125), Is.EqualTo(12.5));
            Assert.That(Units.MmToMetres(1500), Is.EqualTo(1.5));
            Assert.That(Units.MetresToMm(Units.MmToMetres(1234.5)), Is.EqualTo(1234.5).Within(Tol));
        }

        // ---- Two corners

        [Test]
        public void StraightCornersGiveTheDeclaredRectangle()
        {
            var r = FabricAlignment.FromCorners(Origin, new TablePoint(1000, 0), 1000, 600, out var pose, out var measured);
            Assert.That(r, Is.EqualTo(CornerResult.Accepted));
            Assert.That(measured, Is.EqualTo(1000).Within(Tol));
            AssertPoint(pose.NearRight, 1000, 0);
            AssertPoint(pose.FarLeft, 0, 600);
            AssertPoint(pose.FarRight, 1000, 600);
        }

        [Test]
        public void TranslatedAndYawedCornersKeepShape()
        {
            var a = new TablePoint(200, 300);
            var b = a + new TablePoint(Math.Cos(Math.PI / 6), Math.Sin(Math.PI / 6)) * 1200;
            FabricAlignment.FromCorners(a, b, 1200, 800, out var pose, out _);
            Assert.That(pose.YawDeg, Is.EqualTo(30).Within(Tol));
            Assert.That(TablePoint.Distance(pose.NearLeft, pose.NearRight), Is.EqualTo(1200).Within(Tol));
            Assert.That(TablePoint.Distance(pose.NearLeft, pose.FarLeft), Is.EqualTo(800).Within(Tol));
            Assert.That(TablePoint.Distance(pose.NearLeft, pose.FarRight), Is.EqualTo(Math.Sqrt(1200 * 1200 + 800 * 800)).Within(Tol));
        }

        [Test]
        public void ReversedPickPutsTheFabricOnTheTailorsSide()
        {
            // B to the left of A: the length axis now points toward the tailor, which the far-edge preview must reveal.
            FabricAlignment.FromCorners(Origin, new TablePoint(-1000, 0), 1000, 600, out var pose, out _);
            AssertPoint(pose.FarLeft, 0, -600);
        }

        [Test]
        public void CoincidentPicksAreRejected() =>
            Assert.That(FabricAlignment.FromCorners(Origin, new TablePoint(0.5, 0), 1000, 600, out _, out _),
                Is.EqualTo(CornerResult.CoincidentPoints));

        [Test]
        public void WidthMismatchAtToleranceIsAccepted() =>
            Assert.That(FabricAlignment.FromCorners(Origin, new TablePoint(1005, 0), 1000, 600, out _, out _),
                Is.EqualTo(CornerResult.Accepted));

        [Test]
        public void WidthMismatchOverToleranceIsReportedNotStretched()
        {
            var r = FabricAlignment.FromCorners(Origin, new TablePoint(1006, 0), 1000, 600, out var pose, out var measured);
            Assert.That(r, Is.EqualTo(CornerResult.WidthMismatch));
            Assert.That(measured, Is.EqualTo(1006).Within(Tol));
            Assert.That(pose.WidthMm, Is.EqualTo(1000), "declared width is never changed to fit");
        }

        [TestCase(0, 600)]
        [TestCase(1000, -1)]
        [TestCase(double.NaN, 600)]
        [TestCase(double.PositiveInfinity, 600)]
        public void InvalidDimensionsThrow(double width, double length) =>
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                FabricAlignment.FromCorners(Origin, new TablePoint(1000, 0), width, length, out _, out _));

        // ---- Nudge

        [Test]
        public void NudgeStepsMatchThePlan()
        {
            Assert.That(FabricAlignment.TranslateStepMm(NudgeStep.Fine), Is.EqualTo(1));
            Assert.That(FabricAlignment.TranslateStepMm(NudgeStep.Coarse), Is.EqualTo(10));
            Assert.That(FabricAlignment.RotateStepDeg(NudgeStep.Fine), Is.EqualTo(0.1));
            Assert.That(FabricAlignment.RotateStepDeg(NudgeStep.Coarse), Is.EqualTo(1));
        }

        [Test]
        public void TranslateAndInverseReturnToStart()
        {
            var pose = new FabricPose(new TablePoint(10, 20), 15, 1000, 600);
            var back = pose.Translated(7, -3).Translated(-7, 3);
            for (int i = 0; i < 4; i++) AssertPoint(back.Corners[i], pose.Corners[i].XMm, pose.Corners[i].YMm);
        }

        [Test]
        public void RotationPivotsOnTheNearLeftCorner()
        {
            var pose = new FabricPose(new TablePoint(100, 50), 0, 1000, 600).Rotated(90);
            AssertPoint(pose.NearLeft, 100, 50);
            AssertPoint(pose.NearRight, 100, 1050);
        }

        [Test]
        public void OneDegreeMovesTheFarCornerByTheExpectedArc()
        {
            var pose = new FabricPose(Origin, 0, 1000, 0.0001);
            var moved = FabricAlignment.MaxCornerDisplacementMm(pose, pose.Rotated(1));
            Assert.That(moved, Is.EqualTo(2 * 1000 * Math.Sin(Math.PI / 360)).Within(1e-3)); // ≈ 17.45 mm
        }

        // ---- Session states

        private static AlignmentSession PreviewSession()
        {
            var s = new AlignmentSession();
            s.SetCorners(Origin, new TablePoint(1000, 0), 1000, 600, out _);
            return s;
        }

        [Test]
        public void LockNeedsCornersAndScaleCheck()
        {
            var s = new AlignmentSession();
            Assert.That(s.Lock(), Is.False);
            s.SetCorners(Origin, new TablePoint(1000, 0), 1000, 600, out _);
            Assert.That(s.Lock(), Is.False, "scale square not yet confirmed");
            s.ConfirmScaleCheck();
            Assert.That(s.Lock(), Is.True);
            Assert.That(s.State, Is.EqualTo(AlignmentState.Locked));
        }

        [Test]
        public void RejectedCornersLeaveTheSessionEditing()
        {
            var s = new AlignmentSession();
            Assert.That(s.SetCorners(Origin, new TablePoint(1100, 0), 1000, 600, out _), Is.EqualTo(CornerResult.WidthMismatch));
            Assert.That(s.State, Is.EqualTo(AlignmentState.Editing));
            Assert.That(s.Pose, Is.Null);
        }

        [Test]
        public void NudgeInvalidatesTheScaleCheck()
        {
            var s = PreviewSession();
            s.ConfirmScaleCheck();
            Assert.That(s.Nudge(1, 0, 0), Is.True);
            Assert.That(s.ScaleChecked, Is.False);
            Assert.That(s.Lock(), Is.False);
        }

        [Test]
        public void LockedSessionRefusesEveryEdit()
        {
            var s = PreviewSession();
            s.ConfirmScaleCheck();
            s.Lock();
            var before = s.Pose.Value.Corners;
            Assert.That(s.Nudge(1, 0, 0), Is.False);
            Assert.That(s.Nudge(0, 0, 0.1), Is.False);
            Assert.Throws<InvalidOperationException>(() => s.SetCorners(Origin, new TablePoint(1000, 0), 1000, 600, out _));
            Assert.That(s.Lock(), Is.False, "repeated Lock does nothing");
            for (int i = 0; i < 4; i++) AssertPoint(s.Pose.Value.Corners[i], before[i].XMm, before[i].YMm);
        }

        [Test]
        public void ReAlignClearsEverything()
        {
            var s = PreviewSession();
            s.ConfirmScaleCheck();
            s.Lock();
            s.ReAlign();
            Assert.That(s.State, Is.EqualTo(AlignmentState.Editing));
            Assert.That(s.Pose, Is.Null);
            Assert.That(s.ScaleChecked, Is.False);
        }

        // ---- Drift

        private static readonly FabricPose Locked = new FabricPose(Origin, 0, 1000, 600);

        [Test]
        public void NoObservationIsUnverifiedNotOk() =>
            Assert.That(new DriftMonitor().Update(Locked, null, 0.1), Is.EqualTo(DriftStatus.Unverified));

        [Test]
        public void ExactlyAtThresholdIsOk() =>
            Assert.That(new DriftMonitor().Update(Locked, Locked.Translated(5, 0), 1), Is.EqualTo(DriftStatus.Ok));

        [Test]
        public void SustainedDriftWarnsAfterHoldTime()
        {
            var m = new DriftMonitor();
            var off = Locked.Translated(6, 0);
            Assert.That(m.Update(Locked, off, 0.3), Is.EqualTo(DriftStatus.Drifting));
            Assert.That(m.Update(Locked, off, 0.2), Is.EqualTo(DriftStatus.Warning));
        }

        [Test]
        public void TransientExcursionResetsTheTimer()
        {
            var m = new DriftMonitor();
            var off = Locked.Translated(6, 0);
            m.Update(Locked, off, 0.4);
            Assert.That(m.Update(Locked, Locked, 0.1), Is.EqualTo(DriftStatus.Ok));
            Assert.That(m.Update(Locked, off, 0.4), Is.EqualTo(DriftStatus.Drifting));
        }

        [Test]
        public void MeasuredDisplacementFollowsTheSameRules()
        {
            var m = new DriftMonitor();
            Assert.That(m.Update(5.0, 1), Is.EqualTo(DriftStatus.Ok));
            Assert.That(m.Update(5.1, 0.4), Is.EqualTo(DriftStatus.Drifting));
            Assert.That(m.Update((double?)null, 0.1), Is.EqualTo(DriftStatus.Unverified), "losing sight of it is never ok");
            Assert.That(m.Update(5.1, 0.4), Is.EqualTo(DriftStatus.Drifting), "the hold time starts again");
            Assert.That(m.Update(5.1, 0.1), Is.EqualTo(DriftStatus.Warning));
        }

        [Test]
        public void SmallYawIsCaughtAtTheFarCorner()
        {
            // 0.3° about the near-left corner: near edge moves < 6 mm but the far-right corner moves > 5 mm.
            var observed = Locked.Rotated(0.3);
            Assert.That(TablePoint.Distance(Locked.NearLeft, observed.NearLeft), Is.EqualTo(0).Within(Tol));
            Assert.That(FabricAlignment.MaxCornerDisplacementMm(Locked, observed), Is.GreaterThan(5));
            var m = new DriftMonitor();
            m.Update(Locked, observed, 0.25);
            Assert.That(m.Update(Locked, observed, 0.25), Is.EqualTo(DriftStatus.Warning));
        }
    }
}

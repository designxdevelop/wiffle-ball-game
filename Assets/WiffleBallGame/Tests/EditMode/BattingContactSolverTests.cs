using PlasticBallLab.BattingLab;
using PlasticBallLab.GameRules;
using PlasticBallLab.Physics;
using NUnit.Framework;
using UnityEngine;

namespace PlasticBallLab.Tests.EditMode
{
    public sealed class BattingContactSolverTests
    {
        [Test]
        public void QuickGameSwingTypesKeepForgivingDeterministicContactVolumes()
        {
            Assert.That(BattingLabController.ContactAssistFor(SwingType.Contact), Is.GreaterThanOrEqualTo(0.12f));
            Assert.That(BattingLabController.ContactAssistFor(SwingType.Power), Is.GreaterThan(BattingLabController.ContactAssistFor(SwingType.Contact)));
            Assert.That(BattingLabController.ContactAssistFor(SwingType.Bunt), Is.GreaterThanOrEqualTo(0.1f));
        }

        [Test]
        public void Sweep_CatchesFastBallThatCrossesBatBetweenFrames()
        {
            bool hit = BattingContactSolver.TryFindSweptContact(
                new Vector3(0f, 1f, -0.35f),
                new Vector3(0f, 1f, 0.35f),
                new Vector3(-0.45f, 1f, 0f),
                new Vector3(0.45f, 1f, 0f),
                new Vector3(-0.45f, 1f, 0f),
                new Vector3(0.45f, 1f, 0f),
                0.09f,
                out SweptContact contact);

            Assert.That(hit, Is.True);
            Assert.That(contact.Time, Is.InRange(0.35f, 0.65f));
        }

        [Test]
        public void Sweep_DoesNotReportNearMissOutsideCombinedRadius()
        {
            bool hit = BattingContactSolver.TryFindSweptContact(
                new Vector3(0f, 1.2f, -0.35f),
                new Vector3(0f, 1.2f, 0.35f),
                new Vector3(-0.45f, 1f, 0f),
                new Vector3(0.45f, 1f, 0f),
                new Vector3(-0.45f, 1f, 0f),
                new Vector3(0.45f, 1f, 0f),
                0.09f,
                out _);

            Assert.That(hit, Is.False);
        }

        [Test]
        public void Sweep_PitchDepthAssistWidensTimingWithoutWideningVerticalAim()
        {
            bool physicalMiss = BattingContactSolver.TryFindSweptContact(
                new Vector3(0f, 1f, -0.62f),
                new Vector3(0f, 1f, -0.48f),
                new Vector3(-0.45f, 1f, 0f),
                new Vector3(0.45f, 1f, 0f),
                new Vector3(-0.45f, 1f, 0f),
                new Vector3(0.45f, 1f, 0f),
                0.2f,
                out _);
            bool assistedHit = BattingContactSolver.TryFindSweptContact(
                new Vector3(0f, 1f, -0.62f),
                new Vector3(0f, 1f, -0.48f),
                new Vector3(-0.45f, 1f, 0f),
                new Vector3(0.45f, 1f, 0f),
                new Vector3(-0.45f, 1f, 0f),
                new Vector3(0.45f, 1f, 0f),
                0.2f,
                out _,
                0.27f);

            Assert.That(physicalMiss, Is.False);
            Assert.That(assistedHit, Is.True);
        }

        [TestCase(0.3f, SwingTiming.Late)]
        [TestCase(0.56f, SwingTiming.Perfect)]
        [TestCase(0.8f, SwingTiming.Early)]
        public void Hit_ReportsTimingFromSwingProgress(float progress, SwingTiming expected)
        {
            BattingContactResult result = BattingContactSolver.CalculateHit(
                new Vector3(0f, 0f, 25f),
                new Vector3(-12f, 0f, 0f),
                new Vector3(0f, 1.02f, 0f),
                new Vector3(0f, 1f, 0f),
                0.72f,
                progress);

            Assert.That(result.Timing, Is.EqualTo(expected));
            Assert.That(result.ExitVelocity.z, Is.LessThan(0f));
            Assert.That(result.ExitVelocityMph, Is.GreaterThan(0f));
        }

        [Test]
        public void Hit_VerticalOffsetChangesLaunchAndContactQuality()
        {
            BattingContactResult topped = BattingContactSolver.CalculateHit(
                Vector3.forward * 25f,
                Vector3.left * 12f,
                new Vector3(0f, 0.94f, 0f),
                new Vector3(0f, 1f, 0f),
                0.72f,
                0.56f);
            BattingContactResult fly = BattingContactSolver.CalculateHit(
                Vector3.forward * 25f,
                Vector3.left * 12f,
                new Vector3(0f, 1.06f, 0f),
                new Vector3(0f, 1f, 0f),
                0.72f,
                0.56f);

            Assert.That(topped.Quality, Is.EqualTo(ContactQuality.Topped));
            Assert.That(fly.Quality, Is.EqualTo(ContactQuality.DeepFly));
            Assert.That(fly.LaunchAngle, Is.GreaterThan(topped.LaunchAngle));

            AerodynamicsConfig config = AerodynamicBall.BattedBallConfig;
            Vector3 flyForce = AerodynamicsModel.CalculateForce(
                fly.ExitVelocity,
                fly.AngularVelocity,
                Vector3.up,
                Vector3.zero,
                Vector3.zero,
                config);
            Vector3 toppedForce = AerodynamicsModel.CalculateForce(
                topped.ExitVelocity,
                topped.AngularVelocity,
                Vector3.up,
                Vector3.zero,
                Vector3.zero,
                config);
            Vector3 flyWithoutSpin = AerodynamicsModel.CalculateForce(
                fly.ExitVelocity,
                Vector3.zero,
                Vector3.up,
                Vector3.zero,
                Vector3.zero,
                config);
            Vector3 toppedWithoutSpin = AerodynamicsModel.CalculateForce(
                topped.ExitVelocity,
                Vector3.zero,
                Vector3.up,
                Vector3.zero,
                Vector3.zero,
                config);
            Assert.That(flyForce.y, Is.GreaterThan(flyWithoutSpin.y));
            Assert.That(toppedForce.y, Is.LessThan(toppedWithoutSpin.y));
        }

        [Test]
        public void Hit_SweetSpotPerfectLineDriveTriggersExcellentContact()
        {
            BattingContactResult result = BattingContactSolver.CalculateHit(
                Vector3.forward * 29f,
                Vector3.left * 18f,
                new Vector3(0f, 1.02f, 0f),
                new Vector3(0f, 1f, 0f),
                0.72f,
                0.56f);

            Assert.That(result.Timing, Is.EqualTo(SwingTiming.Perfect));
            Assert.That(result.Quality, Is.EqualTo(ContactQuality.LineDrive));
            Assert.That(result.Excellent, Is.True);
        }

        [Test]
        public void Hit_SwingProfileChangesExitSpeedAndLaunch()
        {
            Vector3 incoming = Vector3.forward * 25f;
            Vector3 bat = Vector3.left * 16f;
            Vector3 ball = new Vector3(0f, 1.02f, 0f);
            Vector3 contact = new Vector3(0f, 1f, 0f);

            BattingContactResult contactSwing = BattingContactSolver.CalculateHit(
                incoming, bat, ball, contact, 0.72f, 0.56f, 0.88f, 0f);
            BattingContactResult powerSwing = BattingContactSolver.CalculateHit(
                incoming, bat, ball, contact, 0.72f, 0.56f, 1.52f, 2.5f);
            BattingContactResult bunt = BattingContactSolver.CalculateHit(
                incoming, bat, ball, contact, 0.72f, 0.56f, 0.42f, -10f);

            Assert.That(powerSwing.ExitVelocityMph, Is.GreaterThan(contactSwing.ExitVelocityMph));
            Assert.That(powerSwing.LaunchAngle, Is.GreaterThan(contactSwing.LaunchAngle));
            Assert.That(bunt.ExitVelocityMph, Is.LessThan(contactSwing.ExitVelocityMph));
        }

        [Test]
        public void Hit_SmallInputChangesProduceBoundedContinuousOutput()
        {
            BattingContactResult first = BattingContactSolver.CalculateHit(
                Vector3.forward * 25f,
                Vector3.left * 16f,
                new Vector3(0f, 1.01f, 0f),
                new Vector3(0f, 1f, 0f),
                0.72f,
                0.56f);
            BattingContactResult second = BattingContactSolver.CalculateHit(
                Vector3.forward * 25f,
                Vector3.left * 16f,
                new Vector3(0f, 1.02f, 0f),
                new Vector3(0f, 1f, 0f),
                0.72f,
                0.57f);

            Assert.That(second.LaunchAngle - first.LaunchAngle, Is.InRange(2f, 3.2f));
            Assert.That(Mathf.Abs(second.ExitVelocityMph - first.ExitVelocityMph), Is.LessThan(3f));
            Assert.That(Vector3.Angle(first.ExitVelocity, second.ExitVelocity), Is.LessThan(5f));
        }

        [Test]
        public void Hit_LeftHandedTimingMirrorsSprayWithoutChangingSpeedOrLaunch()
        {
            BattingContactResult right = BattingContactSolver.CalculateHit(
                Vector3.forward * 25f,
                Vector3.left * 16f,
                new Vector3(0f, 1.02f, 0f),
                new Vector3(0f, 1f, 0f),
                0.72f,
                0.72f,
                1f,
                0f,
                1f);
            BattingContactResult left = BattingContactSolver.CalculateHit(
                Vector3.forward * 25f,
                Vector3.left * 16f,
                new Vector3(0f, 1.02f, 0f),
                new Vector3(0f, 1f, 0f),
                0.72f,
                0.72f,
                1f,
                0f,
                -1f);

            Assert.That(left.ExitVelocity.x, Is.EqualTo(-right.ExitVelocity.x).Within(0.001f));
            Assert.That(left.ExitVelocity.y, Is.EqualTo(right.ExitVelocity.y).Within(0.001f));
            Assert.That(left.ExitVelocity.z, Is.EqualTo(right.ExitVelocity.z).Within(0.001f));
            Assert.That(left.ExitVelocityMph, Is.EqualTo(right.ExitVelocityMph).Within(0.001f));
        }

        [Test]
        public void Hit_WellSquaredPowerSwingCanClearBackyardWall()
        {
            BattingContactResult powerSwing = BattingContactSolver.CalculateHit(
                Vector3.forward * 24f,
                Vector3.left * 14f,
                new Vector3(0f, 1.05f, 0f),
                new Vector3(0f, 1f, 0f),
                0.72f,
                0.56f,
                1.52f,
                2.5f);

            AutomaticFieldResolver.BattedBallFlight flight = AutomaticFieldResolver.ProjectFlight(
                powerSwing.ExitVelocity,
                Vector3.zero,
                powerSwing.ContactPoint,
                powerSwing.AngularVelocity);
            Assert.That(powerSwing.Quality, Is.EqualTo(ContactQuality.DeepFly));
            Assert.That(powerSwing.ExitVelocityMph, Is.GreaterThan(65f));
            Assert.That(flight.ClearedWall, Is.True);
        }
    }
}

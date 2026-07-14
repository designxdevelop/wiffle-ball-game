using System.Collections.Generic;
using NUnit.Framework;
using PlasticBallLab.BattingLab;
using PlasticBallLab.GameRules;
using UnityEngine;

namespace PlasticBallLab.Tests.EditMode
{
    public sealed class AutomaticFieldResolverTuningTests
    {
        [Test]
        public void ReachableCatchHasTimeAndRangeForTheResponsibleFielder()
        {
            PlayOutcome outcome = AutomaticFieldResolver.Resolve(Contact(0f, 11f, -17f, 45f, ContactQuality.DeepFly));

            Assert.That(outcome.Result, Is.EqualTo(PlateResult.Flyout));
            Assert.That(outcome.AutomaticPlay.Security, Is.EqualTo(BallSecurity.AirCatch));
            Assert.That(outcome.AutomaticPlay.PursuitDistance, Is.LessThanOrEqualTo(outcome.AutomaticPlay.CatchReach));
            Assert.That(outcome.AutomaticPlay.FielderArrivalTime, Is.LessThan(outcome.AutomaticPlay.BallAvailableTime));
        }

        [Test]
        public void BallOutsideCatchReachMustFallForAHit()
        {
            PlayOutcome outcome = AutomaticFieldResolver.Resolve(Contact(0f, 7f, -18f, 43f, ContactQuality.LineDrive));

            Assert.That(outcome.Result, Is.Not.EqualTo(PlateResult.Flyout));
            Assert.That(outcome.AutomaticPlay.Security, Is.EqualTo(BallSecurity.GroundPickup));
            Assert.That(outcome.AutomaticPlay.BallWinsRace, Is.False);
        }

        [Test]
        public void UncaughtAirBallIsChasedToItsFinalRetrievalPoint()
        {
            BattingContactResult contact = Contact(0f, 7f, -18f, 43f, ContactQuality.LineDrive);
            AutomaticFieldResolver.BattedBallFlight flight = AutomaticFieldResolver.ProjectFlight(
                contact.ExitVelocity,
                Vector3.zero,
                contact.ContactPoint,
                contact.AngularVelocity);
            PlayOutcome outcome = AutomaticFieldResolver.Resolve(contact);

            Assert.That(outcome.AutomaticPlay.Security, Is.EqualTo(BallSecurity.GroundPickup));
            Assert.That(Vector3.Distance(outcome.AutomaticPlay.InterceptPoint, flight.FinalPoint), Is.LessThan(0.001f));
            Assert.That(outcome.AutomaticPlay.SecureTime, Is.GreaterThan(flight.FinalTime));
        }

        [Test]
        public void PitcherCannotCatchAnAirBallThatHasPassedDeepBehindThem()
        {
            BattingContactResult contact = Contact(0f, 10f, -13f, 38f, ContactQuality.DeepFly);
            AutomaticFieldResolver.BattedBallFlight flight = AutomaticFieldResolver.ProjectFlight(contact.ExitVelocity, Vector3.zero);
            PlayOutcome outcome = AutomaticFieldResolver.Resolve(contact);

            Assert.That(flight.LandingPoint.z, Is.LessThan(BackyardFieldGeometry.Pitcher.z - 1.2f));
            Assert.That(outcome.Result, Is.Not.EqualTo(PlateResult.Flyout));
        }

        [Test]
        public void FixedGroundBallRacesIncludeAForceOutAndABallThroughTheGap()
        {
            PlayOutcome direct = AutomaticFieldResolver.Resolve(Contact(0f, 1f, -22.4f, 50f, ContactQuality.Topped));
            PlayOutcome throughGap = AutomaticFieldResolver.Resolve(Contact(10f, 2f, -34f, 80f, ContactQuality.Topped));

            Assert.That(direct.Result, Is.EqualTo(PlateResult.Groundout));
            Assert.That(direct.AutomaticPlay.FielderArrivalTime + 0.08f,
                Is.LessThanOrEqualTo(direct.AutomaticPlay.BallAvailableTime + 0.001f));
            Assert.That(direct.AutomaticPlay.BallArrivalTime, Is.LessThan(direct.AutomaticPlay.RunnerArrivalTime));
            Assert.That(throughGap.Result, Is.EqualTo(PlateResult.Double));
            Assert.That(throughGap.AutomaticPlay.BallWinsRace, Is.False);
            Assert.That(throughGap.AutomaticPlay.BatterBases, Is.EqualTo(2));
        }

        [Test]
        public void FixedSolidContactSetPreservesBelievableHitOutDistribution()
        {
            BattingContactResult[] contacts =
            {
                Contact(0f, 7f, -18f, 43f),
                Contact(5f, 6f, -20f, 47f),
                Contact(-5f, 6f, -20f, 47f),
                Contact(8f, 8f, -22f, 53f),
                Contact(-8f, 8f, -22f, 53f),
                Contact(10f, 5f, -20f, 50f),
                Contact(-10f, 5f, -20f, 50f),
                Contact(0f, 11f, -17f, 45f, ContactQuality.DeepFly),
                Contact(4f, 10f, -18f, 47f, ContactQuality.DeepFly),
                Contact(-4f, 10f, -18f, 47f, ContactQuality.DeepFly),
                Contact(7f, 4f, -24f, 56f),
                Contact(-7f, 4f, -24f, 56f)
            };

            Dictionary<PlateResult, int> results = new Dictionary<PlateResult, int>();
            foreach (BattingContactResult contact in contacts)
            {
                PlayOutcome outcome = AutomaticFieldResolver.Resolve(contact);
                if (!results.ContainsKey(outcome.Result)) results[outcome.Result] = 0;
                results[outcome.Result]++;
                TestContext.WriteLine($"{contact.ExitVelocity} -> {outcome.Result}; fielder={outcome.AutomaticPlay.Fielder}; distance={outcome.AutomaticPlay.PursuitDistance:0.00}; arrival={outcome.AutomaticPlay.FielderArrivalTime:0.00}; ball={outcome.AutomaticPlay.BallAvailableTime:0.00}; reach={outcome.AutomaticPlay.CatchReach:0.00}");
            }

            Assert.That(Count(results, PlateResult.Flyout), Is.EqualTo(3));
            Assert.That(Count(results, PlateResult.Single), Is.EqualTo(3));
            Assert.That(Count(results, PlateResult.Double), Is.EqualTo(6));
            Assert.That(Count(results, PlateResult.Groundout), Is.Zero);
        }

        private static int Count(Dictionary<PlateResult, int> results, PlateResult result)
        {
            return results.TryGetValue(result, out int count) ? count : 0;
        }

        private static BattingContactResult Contact(
            float x,
            float y,
            float z,
            float mph,
            ContactQuality quality = ContactQuality.LineDrive)
        {
            Vector3 velocity = new Vector3(x, y, z);
            float launch = Mathf.Asin(y / velocity.magnitude) * Mathf.Rad2Deg;
            return new BattingContactResult(
                SwingTiming.Perfect,
                quality,
                velocity,
                launch,
                mph,
                quality == ContactQuality.DeepFly);
        }
    }
}

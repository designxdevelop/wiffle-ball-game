using NUnit.Framework;
using PlasticBallLab.BattingLab;
using PlasticBallLab.GameRules;
using PlasticBallLab.PitchLab;
using UnityEngine;

namespace PlasticBallLab.Tests.EditMode
{
    public sealed class BackyardGameRulesTests
    {
        [Test]
        public void ThreeStrikesEndPlateAppearanceAndRecordOut()
        {
            BackyardGameRules rules = new BackyardGameRules();

            rules.Apply(Outcome(PlateResult.CalledStrike));
            rules.Apply(Outcome(PlateResult.Foul));
            RulesTransition transition = rules.Apply(Outcome(PlateResult.SwingingStrike));

            Assert.That(transition.PlateAppearanceEnded, Is.True);
            Assert.That(rules.State.Outs, Is.EqualTo(1));
            Assert.That(rules.State.Balls, Is.Zero);
            Assert.That(rules.State.Strikes, Is.Zero);
        }

        [Test]
        public void FoulWithTwoStrikesDoesNotStrikeOutBatter()
        {
            BackyardGameRules rules = new BackyardGameRules();
            rules.Apply(Outcome(PlateResult.CalledStrike));
            rules.Apply(Outcome(PlateResult.CalledStrike));

            RulesTransition transition = rules.Apply(Outcome(PlateResult.Foul));

            Assert.That(transition.PlateAppearanceEnded, Is.False);
            Assert.That(rules.State.Strikes, Is.EqualTo(2));
            Assert.That(rules.State.Outs, Is.Zero);
        }

        [Test]
        public void BasesLoadedWalkForcesHomeOneRun()
        {
            BackyardGameRules rules = new BackyardGameRules();
            rules.Apply(Outcome(PlateResult.Single));
            rules.Apply(Outcome(PlateResult.Single));
            rules.Apply(Outcome(PlateResult.Single));

            RulesTransition transition = default;
            for (int ball = 0; ball < 4; ball++) transition = rules.Apply(Outcome(PlateResult.Ball));

            Assert.That(transition.RunsScored, Is.EqualTo(1));
            Assert.That(rules.State.VisitorRuns, Is.EqualTo(1));
            Assert.That(rules.State.RunnerOnFirst, Is.True);
            Assert.That(rules.State.RunnerOnSecond, Is.True);
            Assert.That(rules.State.RunnerOnThird, Is.True);
        }

        [Test]
        public void ThreeInningGameTransitionsSidesAndEndsWithWinner()
        {
            BackyardGameRules rules = new BackyardGameRules();

            RetireSide(rules);
            Assert.That(rules.State.BattingSide, Is.EqualTo(BattingSide.Home));
            RetireSide(rules);
            Assert.That(rules.State.Inning, Is.EqualTo(2));
            RetireSide(rules);
            RetireSide(rules);
            Assert.That(rules.State.Inning, Is.EqualTo(3));

            rules.Apply(Outcome(PlateResult.HomeRun));
            RetireSide(rules);
            Assert.That(rules.State.BattingSide, Is.EqualTo(BattingSide.Home));
            RetireSide(rules);

            Assert.That(rules.State.GameOver, Is.True);
            Assert.That(rules.State.VisitorRuns, Is.EqualTo(1));
            Assert.That(rules.State.HomeRuns, Is.Zero);
        }

        [Test]
        public void DeterministicPoolHopUsesHouseRuleDouble()
        {
            BattingContactResult contact = FindContactFor(PlateResult.PoolRuleDouble);

            PlayOutcome first = AutomaticFieldResolver.Resolve(contact);
            PlayOutcome second = AutomaticFieldResolver.Resolve(contact);

            Assert.That(first.Result, Is.EqualTo(PlateResult.PoolRuleDouble));
            Assert.That(second.Result, Is.EqualTo(first.Result));
            Assert.That(second.Zone, Is.EqualTo(first.Zone));
            Assert.That(AutomaticFieldResolver.ProjectFlight(contact.ExitVelocity, Vector3.zero).BouncedOverWall, Is.True);
        }

        [Test]
        public void DirectCoveSplashIsAHomeRunNotAPoolRuleDouble()
        {
            BattingContactResult contact = FindContactFor(PlateResult.HomeRun, FieldZone.Pool);

            PlayOutcome outcome = AutomaticFieldResolver.Resolve(contact);
            AutomaticFieldResolver.BattedBallFlight flight = AutomaticFieldResolver.ProjectFlight(contact.ExitVelocity, Vector3.zero);

            Assert.That(flight.ClearedWall, Is.True);
            Assert.That(flight.BouncedOverWall, Is.False);
            Assert.That(flight.LandedInPool, Is.True);
            Assert.That(outcome.Result, Is.EqualTo(PlateResult.HomeRun));
            Assert.That(outcome.Zone, Is.EqualTo(FieldZone.Pool));
        }

        [Test]
        public void HomeRunRequiresSimulatedBallToClearActualFenceHeight()
        {
            BattingContactResult dyingFly = new BattingContactResult(
                SwingTiming.Perfect,
                ContactQuality.DeepFly,
                new Vector3(9f, 15f, -28f),
                27f,
                66f,
                true);

            AutomaticFieldResolver.BattedBallFlight flight = AutomaticFieldResolver.ProjectFlight(
                dyingFly.ExitVelocity,
                Vector3.zero);
            PlayOutcome outcome = AutomaticFieldResolver.Resolve(dyingFly);

            Assert.That(flight.ClearedWall, Is.False);
            Assert.That(outcome.Result, Is.Not.EqualTo(PlateResult.HomeRun));
        }

        [Test]
        public void SimulatedWallClearingContactProducesHomeRun()
        {
            BattingContactResult contact = FindContactFor(PlateResult.HomeRun);
            AutomaticFieldResolver.BattedBallFlight flight = AutomaticFieldResolver.ProjectFlight(
                contact.ExitVelocity,
                Vector3.zero);

            Assert.That(flight.ClearedWall, Is.True);
            Assert.That(AutomaticFieldResolver.Resolve(contact).Result, Is.EqualTo(PlateResult.HomeRun));
        }

        [Test]
        public void GroundBallOutRequiresThrowToBeatRunner()
        {
            BattingContactResult playableGrounder = new BattingContactResult(
                SwingTiming.Perfect,
                ContactQuality.Topped,
                new Vector3(0f, 1f, -22.4f),
                4f,
                50f,
                false);
            BattingContactResult deepGrounder = new BattingContactResult(
                SwingTiming.Perfect,
                ContactQuality.Topped,
                new Vector3(10f, 2f, -34f),
                3f,
                80f,
                false);

            PlayOutcome defenseWins = AutomaticFieldResolver.Resolve(playableGrounder);
            PlayOutcome runnerWins = AutomaticFieldResolver.Resolve(deepGrounder);

            Assert.That(defenseWins.Result, Is.EqualTo(PlateResult.Groundout));
            Assert.That(defenseWins.AutomaticPlay.Security, Is.EqualTo(BallSecurity.GroundPickup));
            Assert.That(defenseWins.AutomaticPlay.ThrowTarget, Is.EqualTo(ForceBase.First));
            Assert.That(defenseWins.AutomaticPlay.BallWinsRace, Is.True);
            Assert.That(defenseWins.AutomaticPlay.BallArrivalTime, Is.LessThan(defenseWins.AutomaticPlay.RunnerArrivalTime));
            Assert.That(runnerWins.Result, Is.EqualTo(PlateResult.Double));
            Assert.That(runnerWins.AutomaticPlay.BallWinsRace, Is.False);
            Assert.That(runnerWins.AutomaticPlay.BallArrivalTime, Is.GreaterThanOrEqualTo(runnerWins.AutomaticPlay.RunnerArrivalTime - 0.03f));
        }

        [Test]
        public void RunnerOnFirstChangesGroundBallForceToSecond()
        {
            BattingContactResult contact = new BattingContactResult(
                SwingTiming.Perfect,
                ContactQuality.Topped,
                new Vector3(0f, 2f, -35.8f),
                3f,
                80f,
                false);

            PlayOutcome outcome = AutomaticFieldResolver.Resolve(contact, true);

            Assert.That(outcome.Result, Is.EqualTo(PlateResult.Groundout));
            Assert.That(outcome.AutomaticPlay.ThrowTarget, Is.EqualTo(ForceBase.Second));
            Assert.That(outcome.AutomaticPlay.BallWinsRace, Is.True);
        }

        [Test]
        public void FlyoutRequiresDeterministicAirCatchPlan()
        {
            BattingContactResult contact = new BattingContactResult(
                SwingTiming.Perfect,
                ContactQuality.DeepFly,
                new Vector3(0f, 11f, -17f),
                33f,
                45f,
                false);

            PlayOutcome outcome = AutomaticFieldResolver.Resolve(contact);

            Assert.That(outcome.Result, Is.EqualTo(PlateResult.Flyout));
            Assert.That(outcome.AutomaticPlay.Security, Is.EqualTo(BallSecurity.AirCatch));
            Assert.That(outcome.AutomaticPlay.Fielder, Is.Not.EqualTo(DefensiveRole.None));
            Assert.That(outcome.AutomaticPlay.HasThrow, Is.False);
        }

        [Test]
        public void UncatchableAirBallProducesPickupAndSafeArrival()
        {
            BattingContactResult contact = new BattingContactResult(
                SwingTiming.Late,
                ContactQuality.LineDrive,
                new Vector3(6f, 2f, -18f),
                12f,
                43f,
                false);

            PlayOutcome outcome = AutomaticFieldResolver.Resolve(contact);

            Assert.That(outcome.Result, Is.EqualTo(PlateResult.Single));
            Assert.That(outcome.AutomaticPlay.Security, Is.EqualTo(BallSecurity.GroundPickup));
            Assert.That(outcome.AutomaticPlay.ThrowTarget, Is.EqualTo(ForceBase.First));
            Assert.That(outcome.AutomaticPlay.BallWinsRace, Is.False);
        }

        [Test]
        public void SecondBaseRunnerIsPlacedBehindPitcher()
        {
            Assert.That(BackyardFieldGeometry.SecondBase.z, Is.LessThan(BackyardFieldGeometry.Pitcher.z - 3f));
            Assert.That(Vector3.Distance(BackyardFieldGeometry.SecondBase, BackyardFieldGeometry.Pitcher), Is.GreaterThan(3f));
        }

        [TestCase(PlateResult.Single, 1)]
        [TestCase(PlateResult.Double, 2)]
        [TestCase(PlateResult.PoolRuleDouble, 2)]
        [TestCase(PlateResult.Triple, 3)]
        [TestCase(PlateResult.HomeRun, 4)]
        [TestCase(PlateResult.Groundout, 0)]
        public void BatterRunnerDestinationComesFromAuthoritativeOutcome(PlateResult result, int expectedBases)
        {
            Assert.That(BackyardGameController.BasesForOutcome(result), Is.EqualTo(expectedBases));
        }

        [Test]
        public void CornerFieldersStandInsideWidenedFairTerritory()
        {
            float leftAngle = Mathf.Abs(Mathf.Atan2(BackyardFieldGeometry.LeftFielder.x, -BackyardFieldGeometry.LeftFielder.z) * Mathf.Rad2Deg);
            float rightAngle = Mathf.Abs(Mathf.Atan2(BackyardFieldGeometry.RightFielder.x, -BackyardFieldGeometry.RightFielder.z) * Mathf.Rad2Deg);

            Assert.That(leftAngle, Is.LessThan(39f));
            Assert.That(rightAngle, Is.LessThan(39f));
            Assert.That(AutomaticFieldResolver.FieldZoneFor(-rightAngle, 24f), Is.EqualTo(FieldZone.RightField));
            Assert.That(AutomaticFieldResolver.FieldZoneFor(leftAngle, 24f), Is.EqualTo(FieldZone.LeftField));
        }

        [Test]
        public void FirstAndRightFieldShareTheBehindBatterScreenSide()
        {
            Assert.That(BackyardFieldGeometry.FirstBase.x, Is.LessThan(0f));
            Assert.That(BackyardFieldGeometry.RightFielder.x, Is.LessThan(0f));
            Assert.That(BackyardFieldGeometry.PoolMaximumX, Is.LessThan(0f));
            Assert.That(BackyardFieldGeometry.ThirdBase.x, Is.GreaterThan(0f));
            Assert.That(BackyardFieldGeometry.LeftFielder.x, Is.GreaterThan(0f));
        }

        [TestCase(0.0, -2.4f)]
        [TestCase(0.5, 0.35f)]
        [TestCase(1.0, 2.4f)]
        public void AutomaticGameWindStaysBoundedAndAvoidsUnreadableCalm(double unit, float expected)
        {
            Assert.That(BackyardGameController.CrosswindFromUnit(unit), Is.EqualTo(expected).Within(0.001f));
        }

        [Test]
        public void SeededQuickGameRepertoireHasSixUniqueVisibleSlots()
        {
            PitchKind[] first = BackyardGameController.GeneratePitchRepertoire(4242);
            PitchKind[] second = BackyardGameController.GeneratePitchRepertoire(4242);

            Assert.That(first, Has.Length.EqualTo(6));
            Assert.That(new System.Collections.Generic.HashSet<PitchKind>(first).Count, Is.EqualTo(6));
            Assert.That(second, Is.EqualTo(first));
            Assert.That(System.Array.Exists(first, BackyardGameController.IsFastball), Is.True);
            PitchKind[] cpu = BackyardGameController.GeneratePitchRepertoire(7878);
            Assert.That(System.Array.Exists(cpu, BackyardGameController.IsFastball), Is.True);
            Assert.That(BackyardGameController.RepertoiresMatch(first, cpu), Is.False);
        }

        private static void RetireSide(BackyardGameRules rules)
        {
            rules.Apply(Outcome(PlateResult.Groundout));
            rules.Apply(Outcome(PlateResult.Flyout));
            rules.Apply(Outcome(PlateResult.SwingingStrike));
            rules.Apply(Outcome(PlateResult.SwingingStrike));
            rules.Apply(Outcome(PlateResult.SwingingStrike));
        }

        private static PlayOutcome Outcome(PlateResult result)
        {
            return new PlayOutcome(result, FieldZone.Infield, result.ToString(), result.ToString());
        }

        private static BattingContactResult FindContactFor(PlateResult expected, FieldZone? expectedZone = null)
        {
            for (float speed = 24f; speed <= 55f; speed += 1f)
            {
                for (float launch = 4f; launch <= 42f; launch += 1f)
                {
                    for (float spray = -30f; spray <= 30f; spray += 1f)
                    {
                        float launchRadians = launch * Mathf.Deg2Rad;
                        float sprayRadians = spray * Mathf.Deg2Rad;
                        float horizontal = speed * Mathf.Cos(launchRadians);
                        Vector3 velocity = new Vector3(
                            horizontal * Mathf.Sin(sprayRadians),
                            speed * Mathf.Sin(launchRadians),
                            -horizontal * Mathf.Cos(sprayRadians));
                        BattingContactResult contact = new BattingContactResult(
                            SwingTiming.Perfect,
                            ContactQuality.DeepFly,
                            velocity,
                            launch,
                            speed * 2.23694f,
                            true);
                        PlayOutcome outcome = AutomaticFieldResolver.Resolve(contact);
                        if (outcome.Result == expected && (!expectedZone.HasValue || outcome.Zone == expectedZone.Value))
                            return contact;
                    }
                }
            }

            Assert.Fail($"No deterministic contact produced {expected}");
            return default;
        }
    }
}

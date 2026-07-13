using NUnit.Framework;
using PlasticBallLab.BattingLab;
using PlasticBallLab.GameRules;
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
        public void DeterministicPoolArcUsesHouseRuleDouble()
        {
            BattingContactResult contact = new BattingContactResult(
                SwingTiming.Perfect,
                ContactQuality.DeepFly,
                new Vector3(9f, 15f, -28f),
                27f,
                66f,
                true);

            PlayOutcome first = AutomaticFieldResolver.Resolve(contact);
            PlayOutcome second = AutomaticFieldResolver.Resolve(contact);

            Assert.That(first.Result, Is.EqualTo(PlateResult.PoolRuleDouble));
            Assert.That(second.Result, Is.EqualTo(first.Result));
            Assert.That(second.Zone, Is.EqualTo(first.Zone));
        }

        [Test]
        public void GroundBallOutRequiresThrowToBeatRunner()
        {
            BattingContactResult playableGrounder = new BattingContactResult(
                SwingTiming.Perfect,
                ContactQuality.Topped,
                new Vector3(0f, 1f, -13.4f),
                4f,
                30f,
                false);
            BattingContactResult deepGrounder = new BattingContactResult(
                SwingTiming.Perfect,
                ContactQuality.Topped,
                new Vector3(0f, 2f, -35.8f),
                3f,
                80f,
                false);

            PlayOutcome defenseWins = AutomaticFieldResolver.Resolve(playableGrounder);
            PlayOutcome runnerWins = AutomaticFieldResolver.Resolve(deepGrounder);

            Assert.That(defenseWins.Result, Is.EqualTo(PlateResult.Groundout));
            Assert.That(defenseWins.Detail, Does.Contain("ball wins the force"));
            Assert.That(runnerWins.Result, Is.EqualTo(PlateResult.Single));
            Assert.That(runnerWins.Detail, Does.Contain("runner beats it"));
        }

        [Test]
        public void SecondBaseRunnerIsPlacedBehindPitcher()
        {
            Assert.That(BackyardFieldGeometry.SecondBase.z, Is.LessThan(BackyardFieldGeometry.Pitcher.z - 3f));
            Assert.That(Vector3.Distance(BackyardFieldGeometry.SecondBase, BackyardFieldGeometry.Pitcher), Is.GreaterThan(3f));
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
    }
}

using System.Collections.Generic;
using NUnit.Framework;
using PlasticBallLab.Presentation.Audio;

namespace PlasticBallLab.Tests.EditMode
{
    public sealed class GameAudioCuePolicyTests
    {
        [Test]
        public void HigherPriorityCueReplacesLowestFullVoice()
        {
            GameAudioCuePolicy policy = new GameAudioCuePolicy();
            List<ActiveCue> active = new List<ActiveCue>
            {
                new ActiveCue(GameFeedbackCue.PitchRelease, 25),
                new ActiveCue(GameFeedbackCue.PitchCatch, 25),
                new ActiveCue(GameFeedbackCue.Throw, 45),
                new ActiveCue(GameFeedbackCue.BaseArrival, 45)
            };

            CuePolicyResult result = policy.Evaluate(
                new GameFeedbackEvent(GameFeedbackCue.FinalWin, 1f, 7),
                1f,
                active);

            Assert.That(result.Decision, Is.EqualTo(CueDecision.ReplaceLowest));
            Assert.That(result.Priority, Is.EqualTo(100));
        }

        [Test]
        public void EqualPriorityCueIsSuppressedWhenVoicesAreFull()
        {
            GameAudioCuePolicy policy = new GameAudioCuePolicy();
            List<ActiveCue> active = new List<ActiveCue>
            {
                new ActiveCue(GameFeedbackCue.Throw, 45),
                new ActiveCue(GameFeedbackCue.BaseArrival, 45),
                new ActiveCue(GameFeedbackCue.FielderCatch, 45),
                new ActiveCue(GameFeedbackCue.FielderPickup, 45)
            };

            CuePolicyResult result = policy.Evaluate(
                new GameFeedbackEvent(GameFeedbackCue.Throw),
                1f,
                active);

            Assert.That(result.Decision, Is.EqualTo(CueDecision.SuppressPriority));
        }

        [Test]
        public void RepeatedCueWaitsForDeterministicCooldown()
        {
            GameAudioCuePolicy policy = new GameAudioCuePolicy();
            List<ActiveCue> none = new List<ActiveCue>();

            Assert.That(policy.Evaluate(new GameFeedbackEvent(GameFeedbackCue.PitchRelease), 1f, none).ShouldPlay, Is.True);
            Assert.That(policy.Evaluate(new GameFeedbackEvent(GameFeedbackCue.PitchRelease), 1.1f, none).Decision,
                Is.EqualTo(CueDecision.SuppressCooldown));
            Assert.That(policy.Evaluate(new GameFeedbackEvent(GameFeedbackCue.PitchRelease), 1.19f, none).ShouldPlay, Is.True);
        }

        [Test]
        public void ReleaseCatchAndResultAreIndependentCues()
        {
            GameAudioCuePolicy policy = new GameAudioCuePolicy();
            List<ActiveCue> none = new List<ActiveCue>();

            Assert.That(policy.Evaluate(new GameFeedbackEvent(GameFeedbackCue.PitchRelease), 1f, none).ShouldPlay, Is.True);
            Assert.That(policy.Evaluate(new GameFeedbackEvent(GameFeedbackCue.PitchCatch), 1.01f, none).ShouldPlay, Is.True);
            Assert.That(policy.Evaluate(new GameFeedbackEvent(GameFeedbackCue.Strike), 1.02f, none).ShouldPlay, Is.True);
        }

        [Test]
        public void TransitionSequencePlaysOnlyOnce()
        {
            GameAudioCuePolicy policy = new GameAudioCuePolicy();
            List<ActiveCue> none = new List<ActiveCue>();
            GameFeedbackEvent transition = new GameFeedbackEvent(GameFeedbackCue.SideTransition, 1f, 11);

            Assert.That(policy.Evaluate(transition, 1f, none).ShouldPlay, Is.True);
            Assert.That(policy.Evaluate(transition, 2f, none).Decision, Is.EqualTo(CueDecision.SuppressCooldown));
        }

        [Test]
        public void LiveRepetitionScaleChangesCooldownWithoutChangingCuePriority()
        {
            GameAudioCuePolicy policy = new GameAudioCuePolicy { CooldownScale = 2f };
            List<ActiveCue> none = new List<ActiveCue>();
            Assert.That(policy.Evaluate(new GameFeedbackEvent(GameFeedbackCue.Throw), 1f, none).ShouldPlay, Is.True);
            CuePolicyResult result = policy.Evaluate(new GameFeedbackEvent(GameFeedbackCue.Throw), 1.18f, none);

            Assert.That(result.Decision, Is.EqualTo(CueDecision.SuppressCooldown));
            Assert.That(result.Priority, Is.EqualTo(GameAudioCuePolicy.PriorityFor(GameFeedbackCue.Throw)));
        }
    }
}

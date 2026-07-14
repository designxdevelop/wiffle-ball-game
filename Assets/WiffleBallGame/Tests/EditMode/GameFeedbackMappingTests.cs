using NUnit.Framework;
using PlasticBallLab.BattingLab;
using PlasticBallLab.GameRules;
using PlasticBallLab.Presentation.Audio;
using UnityEngine;

namespace PlasticBallLab.Tests.EditMode
{
    public sealed class GameFeedbackMappingTests
    {
        [TestCase(ContactQuality.Topped, GameFeedbackCue.ContactTopped)]
        [TestCase(ContactQuality.Under, GameFeedbackCue.ContactUnder)]
        [TestCase(ContactQuality.Foul, GameFeedbackCue.ContactFoul)]
        [TestCase(ContactQuality.LineDrive, GameFeedbackCue.ContactLineDrive)]
        [TestCase(ContactQuality.DeepFly, GameFeedbackCue.ContactDeepFly)]
        public void ContactQualityMapsToStableCue(ContactQuality quality, GameFeedbackCue expected)
        {
            BattingContactResult contact = new BattingContactResult(
                SwingTiming.Perfect,
                quality,
                new Vector3(0f, 8f, -22f),
                20f,
                72f,
                quality == ContactQuality.DeepFly);

            GameFeedbackEvent feedback = GameFeedbackEvent.FromContact(contact);

            Assert.That(feedback.Cue, Is.EqualTo(expected));
            Assert.That(feedback.Intensity, Is.InRange(0f, 1f));
        }

        [Test]
        public void SecurityTypeMapsWithoutChangingPlayPlan()
        {
            Assert.That(GameFeedbackEvent.FromSecurity(BallSecurity.AirCatch).Cue, Is.EqualTo(GameFeedbackCue.FielderCatch));
            Assert.That(GameFeedbackEvent.FromSecurity(BallSecurity.GroundPickup).Cue, Is.EqualTo(GameFeedbackCue.FielderPickup));
        }

        [Test]
        public void GeneratedSamplesAreFiniteBoundedAndRepeatable()
        {
            foreach (GameFeedbackCue cue in System.Enum.GetValues(typeof(GameFeedbackCue)))
            {
                float[] first = ProceduralSfxLibrary.GenerateSamples(cue, 8000);
                float[] second = ProceduralSfxLibrary.GenerateSamples(cue, 8000);
                Assert.That(first.Length, Is.GreaterThan(100), cue.ToString());
                Assert.That(second, Is.EqualTo(first), cue.ToString());
                for (int index = 0; index < first.Length; index++)
                {
                    Assert.That(float.IsNaN(first[index]) || float.IsInfinity(first[index]), Is.False, cue.ToString());
                    Assert.That(first[index], Is.InRange(-0.96f, 0.96f), cue.ToString());
                }
            }
        }
    }
}

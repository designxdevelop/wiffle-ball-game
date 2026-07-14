using PlasticBallLab.BattingLab;
using PlasticBallLab.GameRules;

namespace PlasticBallLab.Presentation.Audio
{
    public enum GameFeedbackCue
    {
        PitchRelease,
        PitchCatch,
        ContactTopped,
        ContactUnder,
        ContactFoul,
        ContactLineDrive,
        ContactDeepFly,
        Foul,
        Strike,
        Out,
        FielderCatch,
        FielderPickup,
        Throw,
        BaseArrival,
        Safe,
        CoveSplash,
        SideTransition,
        FinalWin,
        FinalLoss
    }

    public readonly struct GameFeedbackEvent
    {
        public GameFeedbackEvent(GameFeedbackCue cue, float intensity = 1f, int sequence = 0)
        {
            Cue = cue;
            Intensity = UnityEngine.Mathf.Clamp01(intensity);
            Sequence = sequence;
        }

        public GameFeedbackCue Cue { get; }
        public float Intensity { get; }
        public int Sequence { get; }

        public static GameFeedbackEvent FromContact(BattingContactResult contact)
        {
            GameFeedbackCue cue;
            switch (contact.Quality)
            {
                case ContactQuality.Topped: cue = GameFeedbackCue.ContactTopped; break;
                case ContactQuality.Under: cue = GameFeedbackCue.ContactUnder; break;
                case ContactQuality.Foul: cue = GameFeedbackCue.ContactFoul; break;
                case ContactQuality.DeepFly: cue = GameFeedbackCue.ContactDeepFly; break;
                default: cue = GameFeedbackCue.ContactLineDrive; break;
            }

            float intensity = UnityEngine.Mathf.InverseLerp(25f, 95f, contact.ExitVelocityMph);
            if (contact.Excellent) intensity = UnityEngine.Mathf.Max(intensity, 0.92f);
            return new GameFeedbackEvent(cue, intensity);
        }

        public static GameFeedbackEvent FromSecurity(BallSecurity security)
        {
            return new GameFeedbackEvent(
                security == BallSecurity.AirCatch
                    ? GameFeedbackCue.FielderCatch
                    : GameFeedbackCue.FielderPickup);
        }
    }

    public sealed class GameFeedbackEventHub
    {
        public event System.Action<GameFeedbackEvent> FeedbackRequested;

        public void Publish(GameFeedbackEvent feedback)
        {
            FeedbackRequested?.Invoke(feedback);
        }
    }
}

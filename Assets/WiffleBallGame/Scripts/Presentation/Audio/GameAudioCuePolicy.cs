using System.Collections.Generic;

namespace PlasticBallLab.Presentation.Audio
{
    public enum CueDecision
    {
        Play,
        ReplaceLowest,
        SuppressCooldown,
        SuppressPriority
    }

    public readonly struct ActiveCue
    {
        public ActiveCue(GameFeedbackCue cue, int priority)
        {
            Cue = cue;
            Priority = priority;
        }

        public GameFeedbackCue Cue { get; }
        public int Priority { get; }
    }

    public readonly struct CuePolicyResult
    {
        public CuePolicyResult(CueDecision decision, int priority, float cooldown)
        {
            Decision = decision;
            Priority = priority;
            Cooldown = cooldown;
        }

        public CueDecision Decision { get; }
        public int Priority { get; }
        public float Cooldown { get; }
        public bool ShouldPlay => Decision == CueDecision.Play || Decision == CueDecision.ReplaceLowest;
    }

    public sealed class GameAudioCuePolicy
    {
        public const int MaximumVoices = 4;
        private readonly Dictionary<GameFeedbackCue, float> lastPlayed = new Dictionary<GameFeedbackCue, float>();
        private readonly HashSet<int> completedSequences = new HashSet<int>();
        private float cooldownScale = 1f;

        public float CooldownScale
        {
            get => cooldownScale;
            set => cooldownScale = System.Math.Max(0.25f, System.Math.Min(2f, value));
        }

        public CuePolicyResult Evaluate(GameFeedbackEvent feedback, float now, IReadOnlyList<ActiveCue> active)
        {
            int priority = PriorityFor(feedback.Cue);
            float cooldown = CooldownFor(feedback.Cue) * CooldownScale;
            if (lastPlayed.TryGetValue(feedback.Cue, out float previous) && now - previous < cooldown)
                return new CuePolicyResult(CueDecision.SuppressCooldown, priority, cooldown);

            if (IsUnique(feedback.Cue) && feedback.Sequence != 0 && completedSequences.Contains(feedback.Sequence))
                return new CuePolicyResult(CueDecision.SuppressCooldown, priority, cooldown);

            if (active.Count < MaximumVoices)
            {
                Remember(feedback, now);
                return new CuePolicyResult(CueDecision.Play, priority, cooldown);
            }

            int lowest = int.MaxValue;
            for (int index = 0; index < active.Count; index++)
                if (active[index].Priority < lowest) lowest = active[index].Priority;
            if (priority > lowest)
            {
                Remember(feedback, now);
                return new CuePolicyResult(CueDecision.ReplaceLowest, priority, cooldown);
            }

            return new CuePolicyResult(CueDecision.SuppressPriority, priority, cooldown);
        }

        public static int PriorityFor(GameFeedbackCue cue)
        {
            switch (cue)
            {
                case GameFeedbackCue.FinalWin:
                case GameFeedbackCue.FinalLoss:
                    return 100;
                case GameFeedbackCue.SideTransition:
                case GameFeedbackCue.Out:
                case GameFeedbackCue.Safe:
                case GameFeedbackCue.CoveSplash:
                    return 85;
                case GameFeedbackCue.Foul:
                case GameFeedbackCue.Strike:
                case GameFeedbackCue.ContactTopped:
                case GameFeedbackCue.ContactUnder:
                case GameFeedbackCue.ContactFoul:
                case GameFeedbackCue.ContactLineDrive:
                case GameFeedbackCue.ContactDeepFly:
                    return 65;
                case GameFeedbackCue.FielderCatch:
                case GameFeedbackCue.FielderPickup:
                case GameFeedbackCue.Throw:
                case GameFeedbackCue.BaseArrival:
                    return 45;
                default:
                    return 25;
            }
        }

        public static float CooldownFor(GameFeedbackCue cue)
        {
            switch (cue)
            {
                case GameFeedbackCue.PitchRelease: return 0.18f;
                case GameFeedbackCue.PitchCatch: return 0.14f;
                case GameFeedbackCue.Throw: return 0.12f;
                case GameFeedbackCue.BaseArrival: return 0.16f;
                case GameFeedbackCue.FinalWin:
                case GameFeedbackCue.FinalLoss:
                case GameFeedbackCue.SideTransition:
                    return 0.8f;
                default: return 0.22f;
            }
        }

        private void Remember(GameFeedbackEvent feedback, float now)
        {
            lastPlayed[feedback.Cue] = now;
            if (IsUnique(feedback.Cue) && feedback.Sequence != 0)
                completedSequences.Add(feedback.Sequence);
        }

        private static bool IsUnique(GameFeedbackCue cue)
        {
            return cue == GameFeedbackCue.SideTransition
                || cue == GameFeedbackCue.FinalWin
                || cue == GameFeedbackCue.FinalLoss;
        }
    }
}

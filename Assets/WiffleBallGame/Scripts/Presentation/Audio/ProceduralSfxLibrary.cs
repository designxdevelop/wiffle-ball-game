using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlasticBallLab.Presentation.Audio
{
    // Original, fixed-seed placeholder sounds. Authored clips can replace this
    // provider without changing any gameplay event publisher.
    public sealed class ProceduralSfxLibrary
    {
        public const int SampleRate = 24000;
        private readonly Dictionary<GameFeedbackCue, AudioClip> clips = new Dictionary<GameFeedbackCue, AudioClip>();

        public AudioClip ClipFor(GameFeedbackCue cue)
        {
            if (clips.TryGetValue(cue, out AudioClip clip)) return clip;
            float[] samples = GenerateSamples(cue, SampleRate);
            clip = AudioClip.Create($"Generated {cue}", samples.Length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            clips.Add(cue, clip);
            return clip;
        }

        public static float[] GenerateSamples(GameFeedbackCue cue, int sampleRate)
        {
            float duration = DurationFor(cue);
            float[] samples = new float[Math.Max(1, Mathf.RoundToInt(sampleRate * duration))];
            uint noise = unchecked((uint)((int)cue * 747796405 + 2891336453));
            float filteredNoise = 0f;
            for (int index = 0; index < samples.Length; index++)
            {
                float time = index / (float)sampleRate;
                float progress = index / (float)Math.Max(1, samples.Length - 1);
                noise = noise * 1664525u + 1013904223u;
                float white = ((noise >> 8) / 8388607.5f) - 1f;
                filteredNoise = Mathf.Lerp(filteredNoise, white, NoiseBlendFor(cue));
                float envelope = Envelope(progress, AttackFor(cue), ReleaseFor(cue));
                float sample = Waveform(cue, time, progress, filteredNoise) * envelope * 0.72f;
                samples[index] = Mathf.Clamp(sample, -0.96f, 0.96f);
            }
            return samples;
        }

        public static float GainFor(GameFeedbackCue cue)
        {
            switch (cue)
            {
                case GameFeedbackCue.PitchRelease:
                case GameFeedbackCue.Throw: return 0.46f;
                case GameFeedbackCue.PitchCatch:
                case GameFeedbackCue.BaseArrival: return 0.6f;
                case GameFeedbackCue.FinalWin:
                case GameFeedbackCue.FinalLoss: return 0.78f;
                default: return 0.68f;
            }
        }

        public static float PitchFor(GameFeedbackCue cue, float intensity)
        {
            float shaped = Mathf.Lerp(0.94f, 1.07f, Mathf.Clamp01(intensity));
            switch (cue)
            {
                case GameFeedbackCue.ContactTopped: return shaped * 0.82f;
                case GameFeedbackCue.ContactUnder: return shaped * 1.12f;
                case GameFeedbackCue.ContactDeepFly: return shaped * 0.92f;
                case GameFeedbackCue.Safe: return 1.08f;
                case GameFeedbackCue.FinalLoss: return 0.88f;
                default: return shaped;
            }
        }

        private static float DurationFor(GameFeedbackCue cue)
        {
            switch (cue)
            {
                case GameFeedbackCue.CoveSplash: return 0.72f;
                case GameFeedbackCue.SideTransition: return 0.62f;
                case GameFeedbackCue.FinalWin:
                case GameFeedbackCue.FinalLoss: return 1.05f;
                case GameFeedbackCue.Throw: return 0.24f;
                default: return 0.16f;
            }
        }

        private static float AttackFor(GameFeedbackCue cue)
        {
            return cue == GameFeedbackCue.SideTransition
                || cue == GameFeedbackCue.FinalWin
                || cue == GameFeedbackCue.FinalLoss ? 0.08f : 0.015f;
        }

        private static float ReleaseFor(GameFeedbackCue cue)
        {
            return cue == GameFeedbackCue.CoveSplash ? 0.72f : 0.86f;
        }

        private static float NoiseBlendFor(GameFeedbackCue cue)
        {
            return cue == GameFeedbackCue.CoveSplash || cue == GameFeedbackCue.Throw
                || cue == GameFeedbackCue.PitchRelease ? 0.22f : 0.62f;
        }

        private static float Envelope(float progress, float attack, float releaseStart)
        {
            float attackEnvelope = Mathf.Clamp01(progress / Mathf.Max(0.001f, attack));
            float releaseEnvelope = progress < releaseStart
                ? 1f
                : 1f - Mathf.InverseLerp(releaseStart, 1f, progress);
            return attackEnvelope * releaseEnvelope * releaseEnvelope;
        }

        private static float Waveform(GameFeedbackCue cue, float time, float progress, float noise)
        {
            const float Tau = Mathf.PI * 2f;
            switch (cue)
            {
                case GameFeedbackCue.PitchRelease:
                    return noise * 0.75f + Mathf.Sin(Tau * (210f - 90f * progress) * time) * 0.25f;
                case GameFeedbackCue.PitchCatch:
                    return noise * 0.48f + Mathf.Sin(Tau * 118f * time) * 0.52f;
                case GameFeedbackCue.ContactTopped:
                    return Mathf.Sin(Tau * (150f - 40f * progress) * time) * 0.75f + noise * 0.25f;
                case GameFeedbackCue.ContactUnder:
                    return Mathf.Sin(Tau * 330f * time) * 0.58f + noise * 0.42f;
                case GameFeedbackCue.ContactFoul:
                    return Mathf.Sin(Tau * 245f * time) * 0.48f + noise * 0.52f;
                case GameFeedbackCue.ContactDeepFly:
                    return Mathf.Sin(Tau * (205f - 35f * progress) * time) * 0.82f + noise * 0.18f;
                case GameFeedbackCue.ContactLineDrive:
                    return Mathf.Sin(Tau * 225f * time) * 0.72f + noise * 0.28f;
                case GameFeedbackCue.Throw:
                    return noise * (0.35f + Mathf.Sin(progress * Mathf.PI) * 0.65f);
                case GameFeedbackCue.CoveSplash:
                    return noise * (0.45f + 0.55f * Mathf.Sin(progress * Mathf.PI))
                        + Mathf.Sin(Tau * 82f * time) * 0.2f * (1f - progress);
                case GameFeedbackCue.FielderCatch:
                case GameFeedbackCue.FielderPickup:
                case GameFeedbackCue.BaseArrival:
                    return noise * 0.38f + Mathf.Sin(Tau * 105f * time) * 0.62f;
                case GameFeedbackCue.Foul:
                    return Mathf.Sin(Tau * 310f * time) * 0.42f + Mathf.Sin(Tau * 465f * time) * 0.3f;
                case GameFeedbackCue.Strike:
                    return Mathf.Sin(Tau * 235f * time) * 0.55f + Mathf.Sin(Tau * 352f * time) * 0.25f;
                case GameFeedbackCue.Out:
                    return Mathf.Sin(Tau * (185f - 55f * progress) * time) * 0.7f + noise * 0.18f;
                case GameFeedbackCue.Safe:
                    return Mathf.Sin(Tau * (260f + 120f * progress) * time) * 0.62f + noise * 0.14f;
                case GameFeedbackCue.SideTransition:
                    return Chime(time, progress, 196f, 247f);
                case GameFeedbackCue.FinalWin:
                    return Chime(time, progress, 220f, 330f) + Mathf.Sin(Tau * 440f * time) * 0.16f;
                case GameFeedbackCue.FinalLoss:
                    return Chime(time, progress, 196f, 147f);
                default:
                    return Mathf.Sin(Tau * 180f * time) * 0.6f + noise * 0.2f;
            }
        }

        private static float Chime(float time, float progress, float first, float second)
        {
            float frequency = progress < 0.48f ? first : second;
            return Mathf.Sin(Mathf.PI * 2f * frequency * time) * 0.58f
                + Mathf.Sin(Mathf.PI * 2f * frequency * 1.5f * time) * 0.18f;
        }
    }
}

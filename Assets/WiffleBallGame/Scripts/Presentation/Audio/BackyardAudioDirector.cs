using System.Collections.Generic;
using UnityEngine;

namespace PlasticBallLab.Presentation.Audio
{
    public sealed class BackyardAudioDirector : MonoBehaviour
    {
        private sealed class Voice
        {
            public AudioSource Source;
            public GameFeedbackCue Cue;
            public int Priority;
        }

        private readonly List<Voice> voices = new List<Voice>();
        private readonly List<ActiveCue> activeCues = new List<ActiveCue>();
        private readonly GameAudioCuePolicy policy = new GameAudioCuePolicy();
        private readonly ProceduralSfxLibrary library = new ProceduralSfxLibrary();
        private GameFeedbackEventHub feedbackHub;
        private GameAudioSettings settings;
        private string lastStatus = "Waiting for a game cue";
        private GameFeedbackEvent lastFeedback = new GameFeedbackEvent(GameFeedbackCue.PitchRelease);
        private bool hasFeedback;
        private float tuningGain = 1f;
        private float tuningPitch = 1f;
        private float tuningRepetition = 1f;
        private bool paused;
        private GameFeedbackEvent? deferredFeedback;

        public bool HudVisible { get; set; }
        public GameAudioSettings Settings => settings;
        public string LastStatus => lastStatus;
        public float TuningGain => tuningGain;
        public float TuningPitch => tuningPitch;
        public float TuningRepetition => tuningRepetition;

        public void Initialize(GameFeedbackEventHub hub, GameAudioSettings audioSettings)
        {
            feedbackHub = hub;
            settings = audioSettings;
            feedbackHub.FeedbackRequested += OnFeedbackRequested;
            for (int index = 0; index < GameAudioCuePolicy.MaximumVoices; index++)
            {
                AudioSource source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                source.ignoreListenerPause = true;
                voices.Add(new Voice { Source = source });
            }
        }

        private void OnDestroy()
        {
            if (feedbackHub != null) feedbackHub.FeedbackRequested -= OnFeedbackRequested;
        }

        public void SetPaused(bool paused)
        {
            this.paused = paused;
            for (int index = 0; index < voices.Count; index++)
            {
                if (paused && voices[index].Source.isPlaying) voices[index].Source.Pause();
                else if (!paused) voices[index].Source.UnPause();
            }
            if (!paused && deferredFeedback.HasValue)
            {
                GameFeedbackEvent feedback = deferredFeedback.Value;
                deferredFeedback = null;
                OnFeedbackRequested(feedback);
            }
        }

        public void SetMaster(float value)
        {
            settings.SetMaster(value);
            RefreshVoiceVolumes();
            Preview(GameFeedbackCue.PitchCatch);
        }

        public void SetSfx(float value)
        {
            settings.SetSfx(value);
            RefreshVoiceVolumes();
            Preview(GameFeedbackCue.ContactLineDrive);
        }

        public bool PointerOverTelemetry()
        {
            if (!HudVisible) return false;
            float scale = BackyardHud.ResponsiveScale(Screen.width, Screen.height);
            Vector2 point = new Vector2(Input.mousePosition.x / scale, (Screen.height - Input.mousePosition.y) / scale);
            float canvasHeight = Screen.height / scale;
            return new Rect(28f, canvasHeight - 316f, 440f, 288f).Contains(point);
        }

        private void OnFeedbackRequested(GameFeedbackEvent feedback)
        {
            if (paused)
            {
                if (!deferredFeedback.HasValue
                    || GameAudioCuePolicy.PriorityFor(feedback.Cue) > GameAudioCuePolicy.PriorityFor(deferredFeedback.Value.Cue))
                    deferredFeedback = feedback;
                lastFeedback = feedback;
                hasFeedback = true;
                lastStatus = $"{feedback.Cue} · DEFERRED WHILE PAUSED";
                return;
            }
            policy.CooldownScale = tuningRepetition;
            RebuildActiveCues();
            CuePolicyResult result = policy.Evaluate(feedback, Time.unscaledTime, activeCues);
            lastFeedback = feedback;
            hasFeedback = true;
            if (!result.ShouldPlay)
            {
                lastStatus = $"{feedback.Cue} · {result.Decision}";
                return;
            }

            Voice voice = result.Decision == CueDecision.ReplaceLowest
                ? LowestPriorityVoice()
                : FirstIdleVoice();
            if (voice == null) voice = LowestPriorityVoice();
            Play(voice, feedback, result.Priority);
            lastStatus = $"{feedback.Cue} · {result.Decision} · P{result.Priority}";
        }

        private void Play(Voice voice, GameFeedbackEvent feedback, int priority)
        {
            voice.Source.Stop();
            voice.Cue = feedback.Cue;
            voice.Priority = priority;
            voice.Source.clip = library.ClipFor(feedback.Cue);
            voice.Source.pitch = ProceduralSfxLibrary.PitchFor(feedback.Cue, feedback.Intensity) * tuningPitch;
            voice.Source.volume = ProceduralSfxLibrary.GainFor(feedback.Cue)
                * Mathf.Lerp(0.82f, 1f, feedback.Intensity)
                * settings.EffectiveSfxVolume
                * tuningGain;
            voice.Source.Play();
        }

        private void Preview(GameFeedbackCue cue)
        {
            Voice voice = FirstIdleVoice() ?? LowestPriorityVoice();
            if (voice == null) return;
            Play(voice, new GameFeedbackEvent(cue), GameAudioCuePolicy.PriorityFor(cue));
        }

        private void RefreshVoiceVolumes()
        {
            for (int index = 0; index < voices.Count; index++)
            {
                Voice voice = voices[index];
                if (voice.Source.isPlaying)
                    voice.Source.volume = ProceduralSfxLibrary.GainFor(voice.Cue)
                        * settings.EffectiveSfxVolume * tuningGain;
            }
        }

        private void RebuildActiveCues()
        {
            activeCues.Clear();
            for (int index = 0; index < voices.Count; index++)
            {
                Voice voice = voices[index];
                if (voice.Source.isPlaying) activeCues.Add(new ActiveCue(voice.Cue, voice.Priority));
            }
        }

        private Voice FirstIdleVoice()
        {
            for (int index = 0; index < voices.Count; index++)
                if (!voices[index].Source.isPlaying) return voices[index];
            return null;
        }

        private Voice LowestPriorityVoice()
        {
            Voice lowest = null;
            for (int index = 0; index < voices.Count; index++)
                if (lowest == null || voices[index].Priority < lowest.Priority) lowest = voices[index];
            return lowest;
        }

        private void OnGUI()
        {
            if (!HudVisible || settings == null) return;
            using (BackyardHud.BeginFrame(out Vector2 canvas))
            {
                float x = 28f;
                float y = canvas.y - 316f;
                Rect panel = new Rect(x, y, 440f, 288f);
                BackyardHud.Panel(panel, "F2 · Audio telemetry", "SFX TUNING");
                BackyardHud.MutedLabel(new Rect(x + 22f, y + 78f, 396f, 24f), lastStatus);
                BackyardHud.Compact(new Rect(x + 22f, y + 111f, 120f, 24f), "SESSION GAIN");
                tuningGain = BackyardHud.LevelControl(new Rect(x + 148f, y + 108f, 270f, 28f), tuningGain, 0.05f, 0f, 1.5f, true);
                BackyardHud.Compact(new Rect(x + 22f, y + 151f, 120f, 24f), "SESSION PITCH");
                tuningPitch = BackyardHud.LevelControl(new Rect(x + 148f, y + 148f, 270f, 28f), tuningPitch, 0.025f, 0.75f, 1.25f, true);
                BackyardHud.Compact(new Rect(x + 22f, y + 191f, 120f, 24f), "REPETITION");
                tuningRepetition = BackyardHud.LevelControl(new Rect(x + 148f, y + 188f, 270f, 28f), tuningRepetition, 0.05f, 0.5f, 2f, true);
                RebuildActiveCues();
                BackyardHud.MutedLabel(new Rect(x + 22f, y + 230f, 240f, 24f), $"VOICES  {activeCues.Count}/{GameAudioCuePolicy.MaximumVoices}");
                if (BackyardHud.Button(new Rect(x + 272f, y + 228f, 146f, 30f), "REPLAY LAST", false, hasFeedback))
                    Preview(lastFeedback.Cue);
            }
        }
    }
}

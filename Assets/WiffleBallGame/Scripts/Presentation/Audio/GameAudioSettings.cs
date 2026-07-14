using UnityEngine;

namespace PlasticBallLab.Presentation.Audio
{
    public interface IAudioSettingsStore
    {
        float GetFloat(string key, float fallback);
        void SetFloat(string key, float value);
        void Save();
    }

    public sealed class PlayerPrefsAudioSettingsStore : IAudioSettingsStore
    {
        public float GetFloat(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
        public void Save() => PlayerPrefs.Save();
    }

    public sealed class GameAudioSettings
    {
        public const string MasterKey = "PlasticBallLab.Audio.Master.v1";
        public const string SfxKey = "PlasticBallLab.Audio.Sfx.v1";
        public const float DefaultMaster = 0.85f;
        public const float DefaultSfx = 0.9f;
        private readonly IAudioSettingsStore store;

        public GameAudioSettings(IAudioSettingsStore store)
        {
            this.store = store;
            MasterVolume = Mathf.Clamp01(store.GetFloat(MasterKey, DefaultMaster));
            SfxVolume = Mathf.Clamp01(store.GetFloat(SfxKey, DefaultSfx));
        }

        public float MasterVolume { get; private set; }
        public float SfxVolume { get; private set; }
        public float EffectiveSfxVolume => MasterVolume * SfxVolume;

        public void SetMaster(float value)
        {
            MasterVolume = Mathf.Clamp01(value);
            store.SetFloat(MasterKey, MasterVolume);
            store.Save();
        }

        public void SetSfx(float value)
        {
            SfxVolume = Mathf.Clamp01(value);
            store.SetFloat(SfxKey, SfxVolume);
            store.Save();
        }
    }
}

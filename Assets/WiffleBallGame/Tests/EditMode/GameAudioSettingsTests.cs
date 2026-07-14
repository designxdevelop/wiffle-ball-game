using System.Collections.Generic;
using NUnit.Framework;
using PlasticBallLab.Presentation.Audio;

namespace PlasticBallLab.Tests.EditMode
{
    public sealed class GameAudioSettingsTests
    {
        private sealed class FakeStore : IAudioSettingsStore
        {
            public readonly Dictionary<string, float> Values = new Dictionary<string, float>();
            public int Saves;
            public float GetFloat(string key, float fallback) => Values.TryGetValue(key, out float value) ? value : fallback;
            public void SetFloat(string key, float value) => Values[key] = value;
            public void Save() => Saves++;
        }

        [Test]
        public void DefaultsAreUsableAndIndependent()
        {
            GameAudioSettings settings = new GameAudioSettings(new FakeStore());

            Assert.That(settings.MasterVolume, Is.EqualTo(GameAudioSettings.DefaultMaster));
            Assert.That(settings.SfxVolume, Is.EqualTo(GameAudioSettings.DefaultSfx));
            Assert.That(settings.EffectiveSfxVolume, Is.EqualTo(GameAudioSettings.DefaultMaster * GameAudioSettings.DefaultSfx));
        }

        [Test]
        public void ValuesClampPersistAndReload()
        {
            FakeStore store = new FakeStore();
            GameAudioSettings settings = new GameAudioSettings(store);
            settings.SetMaster(1.4f);
            settings.SetSfx(-0.3f);
            GameAudioSettings reloaded = new GameAudioSettings(store);

            Assert.That(reloaded.MasterVolume, Is.EqualTo(1f));
            Assert.That(reloaded.SfxVolume, Is.Zero);
            Assert.That(reloaded.EffectiveSfxVolume, Is.Zero);
            Assert.That(store.Saves, Is.EqualTo(2));
        }
    }
}

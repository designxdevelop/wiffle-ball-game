using NUnit.Framework;
using PlasticBallLab.Presentation;

namespace PlasticBallLab.Tests.EditMode
{
    public sealed class BackyardHudTests
    {
        [Test]
        public void ReferenceResolutionUsesOneToOneLayoutScale()
        {
            Assert.That(BackyardHud.ResponsiveScale(1920f, 1080f), Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void UltrawideWindowScalesFromHeightInsteadOfStretchingHud()
        {
            float scale = BackyardHud.ResponsiveScale(3440f, 720f);

            Assert.That(scale, Is.EqualTo(2f / 3f).Within(0.0001f));
            Assert.That(3440f / scale, Is.GreaterThan(BackyardHud.ReferenceWidth));
        }

        [Test]
        public void VeryShallowWindowKeepsMinimumReadableScale()
        {
            float scale = BackyardHud.ResponsiveScale(2048f, 375f);

            Assert.That(scale, Is.EqualTo(BackyardHud.MinimumScale).Within(0.0001f));
            Assert.That(375f / scale, Is.GreaterThan(600f));
        }

        [Test]
        public void InvalidWindowDimensionsFallBackSafely()
        {
            Assert.That(BackyardHud.ResponsiveScale(0f, 0f), Is.EqualTo(1f));
        }
    }
}

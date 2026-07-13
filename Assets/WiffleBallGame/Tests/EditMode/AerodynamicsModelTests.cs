using BackyardWiffle.Physics;
using NUnit.Framework;
using UnityEngine;

namespace BackyardWiffle.Tests.EditMode
{
    public sealed class AerodynamicsModelTests
    {
        private AerodynamicsConfig config;

        [SetUp]
        public void SetUp()
        {
            config = AerodynamicsConfig.PrototypeDefault;
            config.PerforationCoefficient = 0f;
            config.TurbulenceCoefficient = 0f;
        }

        [Test]
        public void StationaryRelativeToAir_HasNoAerodynamicForce()
        {
            Vector3 velocity = new Vector3(3f, 0f, 2f);

            Vector3 force = AerodynamicsModel.CalculateForce(
                velocity,
                Vector3.zero,
                Vector3.up,
                velocity,
                Vector3.zero,
                config);

            Assert.That(force, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void Drag_OpposesRelativeVelocity()
        {
            Vector3 velocity = new Vector3(0f, 0f, 20f);

            Vector3 force = AerodynamicsModel.CalculateForce(
                velocity,
                Vector3.zero,
                Vector3.up,
                Vector3.zero,
                Vector3.zero,
                config);

            Assert.That(Vector3.Dot(force, velocity), Is.LessThan(0f));
        }

        [Test]
        public void Backspin_ProducesUpwardLift()
        {
            Vector3 force = AerodynamicsModel.CalculateForce(
                new Vector3(0f, 0f, 20f),
                new Vector3(-80f, 0f, 0f),
                Vector3.up,
                Vector3.zero,
                Vector3.zero,
                config);

            Assert.That(force.y, Is.GreaterThan(0f));
        }

        [Test]
        public void Tailwind_ReducesDragMagnitude()
        {
            Vector3 noWind = AerodynamicsModel.CalculateForce(
                new Vector3(0f, 0f, 20f),
                Vector3.zero,
                Vector3.up,
                Vector3.zero,
                Vector3.zero,
                config);
            Vector3 tailwind = AerodynamicsModel.CalculateForce(
                new Vector3(0f, 0f, 20f),
                Vector3.zero,
                Vector3.up,
                new Vector3(0f, 0f, 8f),
                Vector3.zero,
                config);

            Assert.That(tailwind.magnitude, Is.LessThan(noWind.magnitude));
        }

        [Test]
        public void TurbulenceSample_IsBoundedBeforeScaling()
        {
            config.DragCoefficient = 0f;
            config.MagnusCoefficient = 0f;
            config.PerforationCoefficient = 0f;
            config.TurbulenceCoefficient = 0.2f;

            Vector3 moderate = AerodynamicsModel.CalculateForce(
                new Vector3(0f, 0f, 20f),
                Vector3.zero,
                Vector3.up,
                Vector3.zero,
                Vector3.right,
                config);
            Vector3 extreme = AerodynamicsModel.CalculateForce(
                new Vector3(0f, 0f, 20f),
                Vector3.zero,
                Vector3.up,
                Vector3.zero,
                Vector3.right * 100f,
                config);

            Assert.That(extreme.magnitude, Is.EqualTo(moderate.magnitude).Within(0.000001f));
        }
    }
}


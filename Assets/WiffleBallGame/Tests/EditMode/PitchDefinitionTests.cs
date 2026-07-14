using System.Collections.Generic;
using PlasticBallLab.Physics;
using PlasticBallLab.PitchLab;
using NUnit.Framework;
using UnityEngine;

namespace PlasticBallLab.Tests.EditMode
{
    public sealed class PitchDefinitionTests
    {
        [Test]
        public void PitchPowerPulseStaysInsideSupportedPhysicsRange()
        {
            for (float time = 0f; time <= 8f; time += 0.031f)
            {
                float power = PitchLabController.PulsePowerAtTime(time);
                Assert.That(power, Is.InRange(0.65f, 1.15f));
            }

            Assert.That(PitchLabController.PulsePowerAtTime(0f), Is.EqualTo(0.65f).Within(0.001f));
            Assert.That(PitchLabController.PulsePowerAtTime(1f / PitchLabController.PowerPulseRate), Is.EqualTo(1.15f).Within(0.001f));
        }

        private static Vector3 ForceFor(PitchKind kind, Vector3 turbulence)
        {
            PitchDefinition pitch = PitchDefinition.For(kind);
            return ForceFor(pitch, turbulence);
        }

        private static Vector3 ForceFor(PitchDefinition pitch, Vector3 turbulence)
        {
            return AerodynamicsModel.CalculateForce(
                new Vector3(0f, 0f, 22f),
                pitch.Spin,
                Vector3.forward,
                Vector3.zero,
                turbulence,
                pitch.Aerodynamics);
        }

        [TestCase(PitchKind.Sweeper)]
        [TestCase(PitchKind.Sinker)]
        [TestCase(PitchKind.PerforatedScrewball)]
        public void LeftHandedDelivery_MirrorsHorizontalBreakAndPreservesVerticalBreak(PitchKind kind)
        {
            PitchDefinition rightHanded = PitchDefinition.For(kind);
            PitchDefinition leftHanded = rightHanded.WithPitcherHandedness(true);
            Vector3 rightForce = ForceFor(rightHanded, Vector3.zero);
            Vector3 leftForce = ForceFor(leftHanded, Vector3.zero);

            Assert.That(leftForce.x, Is.EqualTo(-rightForce.x).Within(0.0001f));
            Assert.That(leftForce.y, Is.EqualTo(rightForce.y).Within(0.0001f));
        }

        [Test]
        public void LeftHandedDelivery_MirrorsLowSlotReleaseAndSpin()
        {
            PitchDefinition rightHanded = PitchDefinition.For(PitchKind.SubmarineSlider);
            PitchDefinition leftHanded = rightHanded.WithPitcherHandedness(true);

            Assert.That(leftHanded.ReleasePoint.x, Is.EqualTo(-rightHanded.ReleasePoint.x).Within(0.0001f));
            Assert.That(leftHanded.ReleasePoint.y, Is.EqualTo(rightHanded.ReleasePoint.y).Within(0.0001f));
            Assert.That(leftHanded.Spin.x, Is.EqualTo(rightHanded.Spin.x).Within(0.0001f));
            Assert.That(leftHanded.Spin.y, Is.EqualTo(-rightHanded.Spin.y).Within(0.0001f));
            Assert.That(leftHanded.Spin.z, Is.EqualTo(-rightHanded.Spin.z).Within(0.0001f));
        }

        [Test]
        public void Sweeper_ProducesStrongLeftwardForce()
        {
            Vector3 sweeper = ForceFor(PitchKind.Sweeper, Vector3.zero);
            Assert.That(sweeper.x, Is.LessThan(-0.05f));
        }

        [Test]
        public void RiserAndDrop_ProduceOppositeVerticalForces()
        {
            Vector3 riser = ForceFor(PitchKind.PlasticRiser, Vector3.zero);
            Vector3 drop = ForceFor(PitchKind.GhostDrop, Vector3.zero);

            Assert.That(riser.y, Is.GreaterThan(0.05f));
            Assert.That(drop.y, Is.LessThan(-0.05f));
        }

        [Test]
        public void PlasticRiser_UsesSubmarineReleaseSlot()
        {
            PitchDefinition riser = PitchDefinition.For(PitchKind.PlasticRiser);

            Assert.That(riser.DeliveryLabel, Is.EqualTo("SUBMARINE"));
            Assert.That(riser.ReleasePoint.y, Is.InRange(0.3f, 0.5f));
            Assert.That(riser.ReleasePoint.x, Is.GreaterThan(0.5f));
        }

        [Test]
        public void SubmarineSlider_SweepsAndResistsDropFromLowSlot()
        {
            PitchDefinition slider = PitchDefinition.For(PitchKind.SubmarineSlider);
            Vector3 force = ForceFor(PitchKind.SubmarineSlider, Vector3.zero);

            Assert.That(slider.DeliveryLabel, Is.EqualTo("SUBMARINE"));
            Assert.That(slider.ReleasePoint.y, Is.InRange(0.3f, 0.5f));
            Assert.That(force.x, Is.LessThan(-0.05f));
            Assert.That(force.y, Is.GreaterThan(0.05f));
        }

        [Test]
        public void Knuckle_RespondsMoreStronglyToTurbulenceThanCurve()
        {
            Vector3 sample = new Vector3(1f, 0f, 0f);
            Vector3 curveWithout = ForceFor(PitchKind.TwelveSixCurve, Vector3.zero);
            Vector3 curveWith = ForceFor(PitchKind.TwelveSixCurve, sample);
            Vector3 knuckleWithout = ForceFor(PitchKind.DancingKnuckle, Vector3.zero);
            Vector3 knuckleWith = ForceFor(PitchKind.DancingKnuckle, sample);

            float curveResponse = (curveWith - curveWithout).magnitude;
            float knuckleResponse = (knuckleWith - knuckleWithout).magnitude;
            Assert.That(knuckleResponse, Is.GreaterThan(curveResponse * 5f));
        }

        public static IEnumerable<PitchKind> AllPitchKinds => PitchDefinition.Catalog;

        [TestCaseSource(nameof(AllPitchKinds))]
        public void PredictiveAim_CrossesAtSelectedTarget(PitchKind kind)
        {
            PitchDefinition pitch = PitchDefinition.For(kind);
            Vector3 release = pitch.ReleasePoint;
            Vector3 target = new Vector3(0.35f, 1.2f, 0f);
            Vector3 wind = new Vector3(1.5f, 0f, 0f);

            Vector3 initialVelocity = PitchTrajectorySolver.SolveInitialVelocity(
                pitch,
                release,
                target,
                wind,
                0.9f);
            Vector3 crossing = PitchTrajectorySolver.PredictPlateCrossing(
                pitch,
                release,
                initialVelocity,
                wind);

            Assert.That(crossing.x, Is.EqualTo(target.x).Within(0.04f));
            Assert.That(crossing.y, Is.EqualTo(target.y).Within(0.04f));
        }

        [TestCaseSource(nameof(AllPitchKinds))]
        public void LeftHandedPredictiveAim_CrossesAtSelectedTarget(PitchKind kind)
        {
            PitchDefinition pitch = PitchDefinition.For(kind).WithPitcherHandedness(true);
            Vector3 release = pitch.ReleasePoint;
            Vector3 target = new Vector3(-0.25f, 1.15f, 0f);
            Vector3 wind = new Vector3(-1.2f, 0f, 0f);

            Vector3 initialVelocity = PitchTrajectorySolver.SolveInitialVelocity(
                pitch,
                release,
                target,
                wind,
                0.92f);
            Vector3 crossing = PitchTrajectorySolver.PredictPlateCrossing(
                pitch,
                release,
                initialVelocity,
                wind);

            Assert.That(crossing.x, Is.EqualTo(target.x).Within(0.04f));
            Assert.That(crossing.y, Is.EqualTo(target.y).Within(0.04f));
        }

        [Test]
        public void AngledPitcherViewProjectsMouseAcrossZoneAndOffEdges()
        {
            GameObject cameraObject = new GameObject("Pitch Aim Test Camera");
            try
            {
                Camera camera = cameraObject.AddComponent<Camera>();
                camera.pixelRect = new Rect(0f, 0f, 1920f, 1080f);
                camera.fieldOfView = 41f;
                camera.transform.position = new Vector3(3.35f, 2.06f, -17.75f);
                camera.transform.LookAt(new Vector3(0f, 1.02f, -0.4f));
                Vector2[] aims =
                {
                    Vector2.zero,
                    new Vector2(-0.43f, -0.45f),
                    new Vector2(0.43f, 0.45f),
                    new Vector2(PitchLabController.MinimumAimX, PitchLabController.MinimumAimY),
                    new Vector2(PitchLabController.MaximumAimX, PitchLabController.MaximumAimY)
                };

                foreach (Vector2 expected in aims)
                {
                    Vector3 world = new Vector3(expected.x, 1.05f + expected.y, 0.08f);
                    Vector3 screen = camera.WorldToScreenPoint(world);
                    bool projected = PitchLabController.TryAimFromScreenPoint(camera, screen, out Vector2 actual);

                    Assert.That(projected, Is.True);
                    Assert.That(actual.x, Is.EqualTo(expected.x).Within(0.002f));
                    Assert.That(actual.y, Is.EqualTo(expected.y).Within(0.002f));
                }
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
            }
        }

        [Test]
        public void KeyboardPitchAimClampsBeyondEveryPlayableEdge()
        {
            Vector2 low = PitchLabController.ClampAim(new Vector2(-10f, -10f));
            Vector2 high = PitchLabController.ClampAim(new Vector2(10f, 10f));

            Assert.That(low, Is.EqualTo(new Vector2(PitchLabController.MinimumAimX, PitchLabController.MinimumAimY)));
            Assert.That(high, Is.EqualTo(new Vector2(PitchLabController.MaximumAimX, PitchLabController.MaximumAimY)));
        }
    }
}

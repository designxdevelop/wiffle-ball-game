using PlasticBallLab.Physics;
using UnityEngine;

namespace PlasticBallLab.PitchLab
{
    public static class PitchTrajectorySolver
    {
        private const float BallMass = 0.02f;
        private const float SimulationStep = 0.005f;
        private const int MaximumSimulationSteps = 1200;
        private const int SolverIterations = 8;
        private const float DerivativeSampleDistance = 0.1f;
        private const float SpinDecayPerSecond = 0.08f;
        private static readonly Vector3 Gravity = new Vector3(0f, -9.81f, 0f);

        public static Vector3 SolveInitialVelocity(
            PitchDefinition pitch,
            Vector3 releasePoint,
            Vector3 targetPoint,
            Vector3 steadyWind,
            float power)
        {
            float speed = pitch.Speed * Mathf.Clamp(power, 0.65f, 1.15f);
            Vector3 adjustedAimPoint = targetPoint + Vector3.up;
            Vector3 velocity = (adjustedAimPoint - releasePoint).normalized * speed;

            for (int iteration = 0; iteration < SolverIterations; iteration++)
            {
                velocity = VelocityToward(releasePoint, adjustedAimPoint, speed);
                Vector3 crossing = PredictPlateCrossing(
                    pitch,
                    releasePoint,
                    velocity,
                    steadyWind);
                Vector3 error = targetPoint - crossing;
                error.z = 0f;

                if (error.sqrMagnitude < 0.0001f)
                {
                    break;
                }

                Vector3 crossingFromXSample = PredictPlateCrossing(
                    pitch,
                    releasePoint,
                    VelocityToward(releasePoint, adjustedAimPoint + Vector3.right * DerivativeSampleDistance, speed),
                    steadyWind);
                Vector3 crossingFromYSample = PredictPlateCrossing(
                    pitch,
                    releasePoint,
                    VelocityToward(releasePoint, adjustedAimPoint + Vector3.up * DerivativeSampleDistance, speed),
                    steadyWind);

                float dxFromAimX = (crossingFromXSample.x - crossing.x) / DerivativeSampleDistance;
                float dyFromAimX = (crossingFromXSample.y - crossing.y) / DerivativeSampleDistance;
                float dxFromAimY = (crossingFromYSample.x - crossing.x) / DerivativeSampleDistance;
                float dyFromAimY = (crossingFromYSample.y - crossing.y) / DerivativeSampleDistance;
                float determinant = dxFromAimX * dyFromAimY - dxFromAimY * dyFromAimX;

                Vector2 aimCorrection;
                if (Mathf.Abs(determinant) > 0.0001f)
                {
                    aimCorrection = new Vector2(
                        (error.x * dyFromAimY - dxFromAimY * error.y) / determinant,
                        (dxFromAimX * error.y - error.x * dyFromAimX) / determinant);
                }
                else
                {
                    aimCorrection = new Vector2(error.x, error.y);
                }

                aimCorrection = Vector2.ClampMagnitude(aimCorrection, 2f);
                adjustedAimPoint += new Vector3(aimCorrection.x, aimCorrection.y, 0f);
            }

            return VelocityToward(releasePoint, adjustedAimPoint, speed);
        }

        private static Vector3 VelocityToward(Vector3 releasePoint, Vector3 aimPoint, float speed)
        {
            return (aimPoint - releasePoint).normalized * speed;
        }

        public static Vector3 PredictPlateCrossing(
            PitchDefinition pitch,
            Vector3 releasePoint,
            Vector3 initialVelocity,
            Vector3 steadyWind)
        {
            Vector3 position = releasePoint;
            Vector3 velocity = initialVelocity;
            Vector3 angularVelocity = pitch.Spin;
            Vector3 perforationAxis = pitch.InitialPerforationAxis;
            float plateZ = 0f;

            for (int step = 0; step < MaximumSimulationSteps; step++)
            {
                Vector3 previousPosition = position;
                Vector3 aerodynamicForce = AerodynamicsModel.CalculateForce(
                    velocity,
                    angularVelocity,
                    perforationAxis,
                    steadyWind,
                    Vector3.zero,
                    pitch.Aerodynamics);

                velocity += (Gravity + aerodynamicForce / BallMass) * SimulationStep;
                position += velocity * SimulationStep;

                float spinRadians = angularVelocity.magnitude * SimulationStep;
                if (spinRadians > 0.00001f)
                {
                    perforationAxis = Quaternion.AngleAxis(
                        spinRadians * Mathf.Rad2Deg,
                        angularVelocity.normalized) * perforationAxis;
                }
                angularVelocity *= Mathf.Exp(-SpinDecayPerSecond * SimulationStep);

                if (position.z >= plateZ)
                {
                    float crossingFraction = Mathf.InverseLerp(previousPosition.z, position.z, plateZ);
                    return Vector3.Lerp(previousPosition, position, crossingFraction);
                }
            }

            return position;
        }
    }
}

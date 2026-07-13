using UnityEngine;

namespace BackyardWiffle.Physics
{
    public static class AerodynamicsModel
    {
        private const float MinimumAirSpeed = 0.01f;

        public static Vector3 CalculateForce(
            Vector3 worldVelocity,
            Vector3 angularVelocity,
            Vector3 perforationAxis,
            Vector3 windVelocity,
            Vector3 turbulenceSample,
            AerodynamicsConfig config,
            float airDensity = 1.225f)
        {
            Vector3 relativeVelocity = worldVelocity - windVelocity;
            float speed = relativeVelocity.magnitude;

            if (speed < MinimumAirSpeed || config.BallRadius <= 0f || airDensity <= 0f)
            {
                return Vector3.zero;
            }

            Vector3 travelDirection = relativeVelocity / speed;
            float area = Mathf.PI * config.BallRadius * config.BallRadius;
            float dynamicPressureArea = 0.5f * airDensity * area * speed * speed;

            Vector3 normalizedAxis = perforationAxis.sqrMagnitude > 0.000001f
                ? perforationAxis.normalized
                : Vector3.up;
            float airflowAlignment = Mathf.Abs(Vector3.Dot(normalizedAxis, -travelDirection));
            float orientationDrag = config.OrientationDragVariation * (airflowAlignment * 2f - 1f);
            float effectiveDragCoefficient = Mathf.Max(0f, config.DragCoefficient + orientationDrag);

            Vector3 drag = -travelDirection * (dynamicPressureArea * effectiveDragCoefficient);

            Vector3 liftDirection = Vector3.Cross(angularVelocity, relativeVelocity);
            Vector3 lift = Vector3.zero;
            if (liftDirection.sqrMagnitude > 0.000001f)
            {
                float spinRatio = config.BallRadius * angularVelocity.magnitude / speed;
                float liftCoefficient = Mathf.Min(
                    config.MaximumLiftCoefficient,
                    config.MagnusCoefficient * spinRatio);
                lift = liftDirection.normalized * (dynamicPressureArea * liftCoefficient);
            }

            Vector3 projectedAxis = Vector3.ProjectOnPlane(normalizedAxis, travelDirection);
            Vector3 perforationForce = projectedAxis.sqrMagnitude > 0.000001f
                ? projectedAxis.normalized
                    * (dynamicPressureArea * config.PerforationCoefficient * projectedAxis.magnitude)
                : Vector3.zero;

            Vector3 wakeDirection = Vector3.ProjectOnPlane(config.WakeDirection, travelDirection);
            Vector3 wakeForce = wakeDirection.sqrMagnitude > 0.000001f
                ? wakeDirection.normalized * (dynamicPressureArea * config.WakeCoefficient)
                : Vector3.zero;

            float spinSuppression = 1f / (1f + config.BallRadius * angularVelocity.magnitude);
            Vector3 boundedTurbulence = Vector3.ClampMagnitude(turbulenceSample, 1f);
            Vector3 turbulence = boundedTurbulence
                * (dynamicPressureArea * config.TurbulenceCoefficient * spinSuppression);

            return drag + lift + perforationForce + wakeForce + turbulence;
        }
    }
}

using UnityEngine;

namespace PlasticBallLab.BattingLab
{
    public enum SwingTiming
    {
        Early,
        Perfect,
        Late
    }

    public enum ContactQuality
    {
        Topped,
        Under,
        Foul,
        LineDrive,
        DeepFly
    }

    public readonly struct SweptContact
    {
        public SweptContact(float time, Vector3 ballCenter, Vector3 batPoint, float batSegmentTime)
        {
            Time = time;
            BallCenter = ballCenter;
            BatPoint = batPoint;
            BatSegmentTime = batSegmentTime;
        }

        public float Time { get; }
        public Vector3 BallCenter { get; }
        public Vector3 BatPoint { get; }
        public float BatSegmentTime { get; }
    }

    public readonly struct BattingContactResult
    {
        public BattingContactResult(
            SwingTiming timing,
            ContactQuality quality,
            Vector3 exitVelocity,
            float launchAngle,
            float exitVelocityMph,
            bool excellent,
            Vector3 contactPoint = default,
            Vector3 angularVelocity = default)
        {
            Timing = timing;
            Quality = quality;
            ExitVelocity = exitVelocity;
            LaunchAngle = launchAngle;
            ExitVelocityMph = exitVelocityMph;
            Excellent = excellent;
            ContactPoint = contactPoint;
            AngularVelocity = angularVelocity.sqrMagnitude > 0.001f
                ? angularVelocity
                : Vector3.Cross(exitVelocity.normalized, Vector3.up) * 75f;
        }

        public SwingTiming Timing { get; }
        public ContactQuality Quality { get; }
        public Vector3 ExitVelocity { get; }
        public float LaunchAngle { get; }
        public float ExitVelocityMph { get; }
        public bool Excellent { get; }
        public Vector3 ContactPoint { get; }
        public Vector3 AngularVelocity { get; }
    }

    public static class BattingContactSolver
    {
        private const int SweepSteps = 32;
        private const int RefinementSteps = 7;

        public static bool TryFindSweptContact(
            Vector3 previousBall,
            Vector3 currentBall,
            Vector3 previousBatBase,
            Vector3 previousBatTip,
            Vector3 currentBatBase,
            Vector3 currentBatTip,
            float combinedRadius,
            out SweptContact contact,
            float pitchDepthScale = 1f)
        {
            float previousTime = 0f;
            if (DistanceAtTime(
                    previousTime,
                    previousBall,
                    currentBall,
                    previousBatBase,
                    previousBatTip,
                    currentBatBase,
                    currentBatTip,
                    pitchDepthScale,
                    out Vector3 initialBall,
                    out Vector3 initialBat,
                    out float initialBatTime) <= combinedRadius)
            {
                contact = new SweptContact(0f, initialBall, initialBat, initialBatTime);
                return true;
            }

            for (int step = 1; step <= SweepSteps; step++)
            {
                float time = step / (float)SweepSteps;
                float distance = DistanceAtTime(
                    time,
                    previousBall,
                    currentBall,
                    previousBatBase,
                    previousBatTip,
                    currentBatBase,
                    currentBatTip,
                    pitchDepthScale,
                    out _,
                    out _,
                    out _);

                if (distance <= combinedRadius)
                {
                    float low = previousTime;
                    float high = time;
                    for (int refinement = 0; refinement < RefinementSteps; refinement++)
                    {
                        float midpoint = (low + high) * 0.5f;
                        float midpointDistance = DistanceAtTime(
                            midpoint,
                            previousBall,
                            currentBall,
                            previousBatBase,
                            previousBatTip,
                            currentBatBase,
                            currentBatTip,
                            pitchDepthScale,
                            out _,
                            out _,
                            out _);
                        if (midpointDistance <= combinedRadius) high = midpoint;
                        else low = midpoint;
                    }

                    DistanceAtTime(
                        high,
                        previousBall,
                        currentBall,
                        previousBatBase,
                        previousBatTip,
                        currentBatBase,
                        currentBatTip,
                        pitchDepthScale,
                        out Vector3 ballCenter,
                        out Vector3 batPoint,
                        out float batTime);
                    contact = new SweptContact(high, ballCenter, batPoint, batTime);
                    return true;
                }

                previousTime = time;
            }

            contact = default;
            return false;
        }

        public static BattingContactResult CalculateHit(
            Vector3 incomingVelocity,
            Vector3 batVelocity,
            Vector3 ballCenter,
            Vector3 batPoint,
            float batSegmentTime,
            float swingProgress,
            float exitSpeedMultiplier = 1f,
            float launchAngleBias = 0f,
            float batterHandedness = 1f)
        {
            float timingError = swingProgress - 0.56f;
            SwingTiming timing = timingError > 0.2f
                ? SwingTiming.Early
                : timingError < -0.2f
                    ? SwingTiming.Late
                    : SwingTiming.Perfect;

            float verticalOffset = ballCenter.y - batPoint.y;
            float sweetSpot = 1f - Mathf.Clamp01(Mathf.Abs(batSegmentTime - 0.72f) / 0.72f);
            float launchAngle = Mathf.Clamp(
                12f
                + verticalOffset * 260f
                + batVelocity.y * 0.45f
                - incomingVelocity.y * 0.16f
                + launchAngleBias,
                -16f,
                54f);
            float sprayAngle = Mathf.Clamp(
                timingError * -82f * Mathf.Sign(batterHandedness)
                - incomingVelocity.x * 1.1f
                + batVelocity.z * 0.65f
                + (batSegmentTime - 0.72f) * 11f * Mathf.Sign(batterHandedness),
                -46f,
                46f);

            bool foul = Mathf.Abs(timingError) > 0.42f
                || sweetSpot < 0.16f
                || Mathf.Abs(sprayAngle) > 39f;
            ContactQuality quality;
            if (foul) quality = ContactQuality.Foul;
            else if (launchAngle < 5f) quality = ContactQuality.Topped;
            else if (launchAngle > 44f) quality = ContactQuality.Under;
            else if (launchAngle >= 25f) quality = ContactQuality.DeepFly;
            else quality = ContactQuality.LineDrive;

            float batSpeed = batVelocity.magnitude;
            float rawExitSpeed = incomingVelocity.magnitude * 0.34f + batSpeed * 0.92f + 6f;
            float qualityMultiplier = Mathf.Lerp(0.62f, 1.08f, sweetSpot);
            if (foul) qualityMultiplier *= 0.68f;
            float launchPenalty = Mathf.InverseLerp(0f, 38f, Mathf.Abs(launchAngle - 18f));
            qualityMultiplier *= Mathf.Lerp(1f, 0.8f, launchPenalty);
            float exitSpeed = Mathf.Clamp(rawExitSpeed * qualityMultiplier * exitSpeedMultiplier, 5f, 50f);

            Quaternion spray = Quaternion.AngleAxis(sprayAngle, Vector3.up);
            Vector3 flatDirection = spray * Vector3.back;
            float launchRadians = launchAngle * Mathf.Deg2Rad;
            Vector3 exitDirection = (flatDirection * Mathf.Cos(launchRadians) + Vector3.up * Mathf.Sin(launchRadians)).normalized;
            Vector3 exitVelocity = exitDirection * exitSpeed;
            float exitVelocityMph = exitSpeed * 2.23694f;
            bool excellent = timing == SwingTiming.Perfect
                && (quality == ContactQuality.LineDrive || quality == ContactQuality.DeepFly)
                && exitVelocityMph >= 55f;
            Vector3 angularVelocity = DefaultBattedSpin(exitVelocity, launchAngle, sprayAngle);

            return new BattingContactResult(
                timing,
                quality,
                exitVelocity,
                launchAngle,
                exitVelocityMph,
                excellent,
                ballCenter,
                angularVelocity);
        }

        private static Vector3 DefaultBattedSpin(Vector3 exitVelocity, float launchAngle, float sprayAngle)
        {
            if (exitVelocity.sqrMagnitude < 0.001f) return Vector3.zero;
            Vector3 direction = exitVelocity.normalized;
            Vector3 backspinAxis = Vector3.Cross(direction, Vector3.up).normalized;
            float backspinMagnitude = launchAngle < 5f
                ? Mathf.Lerp(-52f, -28f, Mathf.InverseLerp(-18f, 5f, launchAngle))
                : Mathf.Lerp(48f, 108f, Mathf.InverseLerp(5f, 48f, launchAngle));
            float sideSpin = sprayAngle * 0.55f;
            return backspinAxis * backspinMagnitude + Vector3.up * sideSpin;
        }

        private static float DistanceAtTime(
            float time,
            Vector3 previousBall,
            Vector3 currentBall,
            Vector3 previousBatBase,
            Vector3 previousBatTip,
            Vector3 currentBatBase,
            Vector3 currentBatTip,
            float pitchDepthScale,
            out Vector3 ballCenter,
            out Vector3 batPoint,
            out float batTime)
        {
            ballCenter = Vector3.Lerp(previousBall, currentBall, time);
            Vector3 batBase = Vector3.Lerp(previousBatBase, currentBatBase, time);
            Vector3 batTip = Vector3.Lerp(previousBatTip, currentBatTip, time);
            Vector3 bat = batTip - batBase;
            float denominator = bat.sqrMagnitude;
            batTime = denominator > 0.000001f
                ? Mathf.Clamp01(Vector3.Dot(ballCenter - batBase, bat) / denominator)
                : 0f;
            batPoint = batBase + bat * batTime;
            Vector3 separation = ballCenter - batPoint;
            separation.z *= Mathf.Clamp(pitchDepthScale, 0.05f, 1f);
            return separation.magnitude;
        }
    }
}

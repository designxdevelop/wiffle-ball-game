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
            bool excellent)
        {
            Timing = timing;
            Quality = quality;
            ExitVelocity = exitVelocity;
            LaunchAngle = launchAngle;
            ExitVelocityMph = exitVelocityMph;
            Excellent = excellent;
        }

        public SwingTiming Timing { get; }
        public ContactQuality Quality { get; }
        public Vector3 ExitVelocity { get; }
        public float LaunchAngle { get; }
        public float ExitVelocityMph { get; }
        public bool Excellent { get; }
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
            out SweptContact contact)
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
            float launchAngleBias = 0f)
        {
            float timingError = swingProgress - 0.56f;
            SwingTiming timing = timingError > 0.11f
                ? SwingTiming.Early
                : timingError < -0.11f
                    ? SwingTiming.Late
                    : SwingTiming.Perfect;

            float verticalOffset = ballCenter.y - batPoint.y;
            float sweetSpot = 1f - Mathf.Clamp01(Mathf.Abs(batSegmentTime - 0.72f) / 0.72f);
            float launchAngle = Mathf.Clamp(13f + verticalOffset * 430f + launchAngleBias, -18f, 58f);
            float sprayAngle = Mathf.Clamp(timingError * -105f, -48f, 48f);

            bool foul = Mathf.Abs(timingError) > 0.32f
                || sweetSpot < 0.16f
                || Mathf.Abs(sprayAngle) > 40f;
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
            if (quality == ContactQuality.Topped || quality == ContactQuality.Under) qualityMultiplier *= 0.82f;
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

            return new BattingContactResult(
                timing,
                quality,
                exitVelocity,
                launchAngle,
                exitVelocityMph,
                excellent);
        }

        private static float DistanceAtTime(
            float time,
            Vector3 previousBall,
            Vector3 currentBall,
            Vector3 previousBatBase,
            Vector3 previousBatTip,
            Vector3 currentBatBase,
            Vector3 currentBatTip,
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
            return Vector3.Distance(ballCenter, batPoint);
        }
    }
}

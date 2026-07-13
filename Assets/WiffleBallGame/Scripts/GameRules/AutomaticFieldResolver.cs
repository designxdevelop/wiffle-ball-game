using PlasticBallLab.BattingLab;
using UnityEngine;

namespace PlasticBallLab.GameRules
{
    public static class AutomaticFieldResolver
    {
        private const float Gravity = 9.81f;

        public static PlayOutcome Resolve(BattingContactResult contact, bool forceAtSecond = false)
        {
            Vector3 velocity = contact.ExitVelocity;
            float forward = Mathf.Max(0.01f, -velocity.z);
            float sprayDegrees = Mathf.Atan2(velocity.x, forward) * Mathf.Rad2Deg;
            float distance = ProjectedDistance(velocity);
            FieldZone zone = FieldZoneFor(sprayDegrees, distance);

            if (contact.Quality == ContactQuality.Foul || Mathf.Abs(sprayDegrees) > 47f || velocity.z >= -0.5f)
                return new PlayOutcome(PlateResult.Foul, FieldZone.Foul, "FOUL BALL", "Strike added unless the count already has two");

            bool rightFieldPoolArc = sprayDegrees > 9f && sprayDegrees < 25f && distance >= 41f;
            if (rightFieldPoolArc)
                return new PlayOutcome(PlateResult.PoolRuleDouble, FieldZone.Pool, "SPLASH DOUBLE", "House rule: pool shot is an automatic double");

            if (distance >= 37f && contact.LaunchAngle >= 16f)
                return new PlayOutcome(PlateResult.HomeRun, FieldZone.OverFence, "HOME RUN", "Clears the backyard wall");

            if (contact.LaunchAngle < 8f || contact.Quality == ContactQuality.Topped)
            {
                return ResolveGroundBall(contact, zone, forceAtSecond);
            }

            if (distance < 18f)
            {
                bool softDrop = contact.ExitVelocityMph < 38f && contact.LaunchAngle < 28f;
                return softDrop
                    ? new PlayOutcome(PlateResult.Single, zone, "BLOOP SINGLE", $"Falls into {ZoneLabel(zone)}")
                    : new PlayOutcome(PlateResult.Flyout, zone, "FLYOUT", $"Tracked down in {ZoneLabel(zone)}");
            }

            if (distance < 27f && contact.LaunchAngle >= 30f)
                return new PlayOutcome(PlateResult.Flyout, zone, "FLYOUT", $"Tracked down in {ZoneLabel(zone)}");

            bool gap = zone == FieldZone.LeftGap || zone == FieldZone.RightGap;
            if (distance >= 34f && gap)
                return new PlayOutcome(PlateResult.Triple, zone, "TRIPLE", $"Rolls deep into the {ZoneLabel(zone)}");
            if (distance >= 25f || gap)
                return new PlayOutcome(PlateResult.Double, zone, "DOUBLE", $"Finds room in {ZoneLabel(zone)}");

            return new PlayOutcome(PlateResult.Single, zone, "SINGLE", $"Drops safely in {ZoneLabel(zone)}");
        }

        public static float ProjectedDistance(Vector3 velocity)
        {
            float horizontalSpeed = new Vector2(velocity.x, velocity.z).magnitude;
            float verticalSpeed = velocity.y;
            float flightTime = (verticalSpeed + Mathf.Sqrt(verticalSpeed * verticalSpeed + 2f * Gravity * 0.9f)) / Gravity;
            return horizontalSpeed * Mathf.Max(0f, flightTime);
        }

        public static Vector3 ProjectedLandingPoint(Vector3 velocity)
        {
            Vector3 direction = new Vector3(velocity.x, 0f, velocity.z).normalized;
            return direction * ProjectedDistance(velocity);
        }

        private static PlayOutcome ResolveGroundBall(BattingContactResult contact, FieldZone zone, bool forceAtSecond)
        {
            Vector3 direction = new Vector3(contact.ExitVelocity.x, 0f, contact.ExitVelocity.z).normalized;
            float rollDistance = Mathf.Clamp(contact.ExitVelocityMph * 0.24f, 4f, 22f);
            Vector3 fieldPoint = direction * rollDistance;
            Vector3[] defenderHomes =
            {
                BackyardFieldGeometry.Pitcher,
                new Vector3(-12.5f, 0f, -21f),
                new Vector3(0f, 0f, -25f),
                new Vector3(12.5f, 0f, -21f)
            };

            float nearestFielderDistance = float.MaxValue;
            for (int index = 0; index < defenderHomes.Length; index++)
                nearestFielderDistance = Mathf.Min(nearestFielderDistance, Vector3.Distance(defenderHomes[index], fieldPoint));

            float horizontalBallSpeed = new Vector2(contact.ExitVelocity.x, contact.ExitVelocity.z).magnitude;
            float ballArrival = rollDistance / Mathf.Max(4f, horizontalBallSpeed * 0.55f);
            float fielderArrival = nearestFielderDistance / 5.8f;
            float securedAt = Mathf.Max(ballArrival, fielderArrival) + 0.28f;
            Vector3 forceBase = forceAtSecond
                ? BackyardFieldGeometry.SecondBase
                : BackyardFieldGeometry.FirstBase;
            float throwArrival = securedAt + 0.18f + Vector3.Distance(fieldPoint, forceBase) / 16f;
            float runnerArrival = forceAtSecond ? 1.75f : 2.15f;
            string baseName = forceAtSecond ? "second" : "first";
            string race = $"Throw {throwArrival:0.00}s · runner {runnerArrival:0.00}s at {baseName}";

            if (throwArrival + 0.03f < runnerArrival)
                return new PlayOutcome(PlateResult.Groundout, zone, "GROUND-BALL OUT", $"{race} — ball wins the force");

            return new PlayOutcome(PlateResult.Single, zone, "GROUND-BALL SINGLE", $"{race} — runner beats it");
        }

        public static FieldZone FieldZoneFor(float sprayDegrees, float distance)
        {
            if (Mathf.Abs(sprayDegrees) > 47f) return FieldZone.Foul;
            if (distance < 14f) return FieldZone.Infield;
            if (sprayDegrees < -24f) return FieldZone.LeftField;
            if (sprayDegrees < -9f) return FieldZone.LeftGap;
            if (sprayDegrees <= 9f) return FieldZone.CenterField;
            if (sprayDegrees <= 24f) return FieldZone.RightGap;
            return FieldZone.RightField;
        }

        private static string ZoneLabel(FieldZone zone)
        {
            switch (zone)
            {
                case FieldZone.LeftField: return "left field";
                case FieldZone.LeftGap: return "left-center gap";
                case FieldZone.RightGap: return "right-center gap";
                case FieldZone.RightField: return "right field";
                case FieldZone.Infield: return "the infield";
                default: return "center field";
            }
        }
    }
}

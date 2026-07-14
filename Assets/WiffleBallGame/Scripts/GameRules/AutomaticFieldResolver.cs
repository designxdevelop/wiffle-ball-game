using PlasticBallLab.BattingLab;
using PlasticBallLab.Physics;
using UnityEngine;

namespace PlasticBallLab.GameRules
{
    public static class AutomaticFieldResolver
    {
        private const float Gravity = 9.81f;
        private const float BallMass = 0.02f;
        private const float FielderPursuitSpeed = 4.35f;
        public const float FielderReactionSeconds = 0.34f;
        private const float FielderAccelerationPenalty = 0.12f;
        private const float AirCatchSetupTime = 0.08f;
        private const float PitcherMaximumAirReach = 5.6f;
        private const float OutfielderMaximumAirReach = 9.2f;
        private const float ThrowSpeed = 15.2f;
        private const float TransferTime = 0.22f;
        private const float GroundSecureTime = 0.26f;
        private const float GroundInterceptSetupTime = 0.08f;
        private const float BatterRunnerSpeed = 4.65f;
        private const float ForcedRunnerSpeed = 5f;
        private const float FlightStep = 0.01f;
        private const int MaximumFlightSteps = 700;
        private const float BattedSpinDecay = 0.08f;
        private const float TurfBounce = 0.68f;
        private const float TurfRollRetention = 0.82f;

        public readonly struct BattedBallFlight
        {
            public BattedBallFlight(
                Vector3 landingPoint,
                Vector3 finalPoint,
                float flightTime,
                float finalTime,
                bool clearedWall,
                bool bouncedOverWall,
                bool landedInPool)
            {
                LandingPoint = landingPoint;
                FinalPoint = finalPoint;
                FlightTime = flightTime;
                FinalTime = finalTime;
                ClearedWall = clearedWall;
                BouncedOverWall = bouncedOverWall;
                LandedInPool = landedInPool;
            }

            public Vector3 LandingPoint { get; }
            public Vector3 FinalPoint { get; }
            public float FlightTime { get; }
            public float FinalTime { get; }
            public bool ClearedWall { get; }
            public bool BouncedOverWall { get; }
            public bool LandedInPool { get; }
        }

        private static readonly DefensiveRole[] DefensiveRoles =
        {
            DefensiveRole.Pitcher,
            DefensiveRole.LeftFielder,
            DefensiveRole.CenterRover,
            DefensiveRole.RightFielder
        };

        private static readonly Vector3[] DefenderHomes =
        {
            BackyardFieldGeometry.Pitcher,
            BackyardFieldGeometry.LeftFielder,
            BackyardFieldGeometry.CenterRover,
            BackyardFieldGeometry.RightFielder
        };

        public static PlayOutcome Resolve(
            BattingContactResult contact,
            bool forceAtSecond = false,
            Vector3 steadyWind = default)
        {
            Vector3 velocity = contact.ExitVelocity;
            float forward = Mathf.Max(0.01f, -velocity.z);
            float sprayDegrees = Mathf.Atan2(velocity.x, forward) * Mathf.Rad2Deg;
            Vector3 contactPoint = contact.ContactPoint.y > 0.05f
                ? contact.ContactPoint
                : new Vector3(0f, 0.9f, 0f);
            BattedBallFlight flight = ProjectFlight(velocity, steadyWind, contactPoint, contact.AngularVelocity);
            float distance = new Vector2(flight.LandingPoint.x, flight.LandingPoint.z).magnitude;
            FieldZone zone = FieldZoneFor(sprayDegrees, distance);

            if (contact.Quality == ContactQuality.Foul || Mathf.Abs(sprayDegrees) > BackyardFieldGeometry.FairTerritoryHalfAngle || velocity.z >= -0.5f)
                return new PlayOutcome(PlateResult.Foul, FieldZone.Foul, "FOUL BALL", "Strike added unless the count already has two");

            if (flight.ClearedWall && !flight.BouncedOverWall)
            {
                AutomaticPlayPlan homeRun = RunOnlyPlan(4, flight.FinalPoint);
                return new PlayOutcome(
                    PlateResult.HomeRun,
                    flight.LandedInPool ? FieldZone.Pool : FieldZone.OverFence,
                    flight.LandedInPool ? "SPLASH HOME RUN" : "HOME RUN",
                    flight.LandedInPool ? "Clears the right-field wall on the fly and lands in the cove" : "Clears the backyard wall",
                    homeRun);
            }

            if (flight.BouncedOverWall && flight.LandedInPool)
            {
                AutomaticPlayPlan poolRun = RunOnlyPlan(2, flight.FinalPoint);
                return new PlayOutcome(
                    PlateResult.PoolRuleDouble,
                    FieldZone.Pool,
                    "COVE-HOP DOUBLE",
                    "Bounces in fair territory, hops the right-field wall, and lands in the cove",
                    poolRun);
            }

            if (flight.BouncedOverWall)
            {
                AutomaticPlayPlan groundRuleRun = RunOnlyPlan(2, flight.FinalPoint);
                return new PlayOutcome(
                    PlateResult.Double,
                    FieldZone.OverFence,
                    "GROUND-RULE DOUBLE",
                    "Bounces in fair territory and hops over the backyard wall",
                    groundRuleRun);
            }

            if (contact.LaunchAngle < 8f || contact.Quality == ContactQuality.Topped)
                return ResolveGroundBall(contact, zone, forceAtSecond);

            return ResolveAirBall(contact, zone, distance, flight);
        }

        public static float ProjectedDistance(Vector3 velocity)
        {
            Vector3 landing = ProjectFlight(velocity, Vector3.zero).LandingPoint;
            return new Vector2(landing.x, landing.z).magnitude;
        }

        public static Vector3 ProjectedLandingPoint(Vector3 velocity)
        {
            return ProjectFlight(velocity, Vector3.zero).LandingPoint;
        }

        public static BattedBallFlight ProjectFlight(
            Vector3 exitVelocity,
            Vector3 steadyWind,
            Vector3 contactPoint = default,
            Vector3 angularVelocity = default)
        {
            AerodynamicsConfig config = AerodynamicBall.BattedBallConfig;
            Vector3 position = contactPoint.y > 0.05f ? contactPoint : new Vector3(0f, 0.9f, 0f);
            Vector3 velocity = exitVelocity;
            if (angularVelocity.sqrMagnitude < 0.001f)
                angularVelocity = Vector3.Cross(exitVelocity.normalized, Vector3.up) * 75f;
            bool clearedWall = false;
            bool touchedGround = false;
            bool bouncedOverWall = false;
            Vector3 firstLandingPoint = Vector3.zero;
            float firstLandingTime = 0f;

            for (int step = 1; step <= MaximumFlightSteps; step++)
            {
                Vector3 previousPosition = position;
                Vector3 force = AerodynamicsModel.CalculateForce(
                    velocity,
                    angularVelocity,
                    Vector3.up,
                    steadyWind,
                    Vector3.zero,
                    config);
                velocity += (Vector3.down * Gravity + force / BallMass) * FlightStep;
                position += velocity * FlightStep;
                angularVelocity *= Mathf.Exp(-BattedSpinDecay * FlightStep);
                float time = step * FlightStep;

                if (!clearedWall && TryWallCrossing(previousPosition, position, out Vector3 wallCrossing))
                {
                    if (wallCrossing.y > BackyardFieldGeometry.FenceHeight + BackyardFieldGeometry.BallRadius)
                    {
                        clearedWall = true;
                        bouncedOverWall = touchedGround;
                    }
                    else
                    {
                        wallCrossing.y = 0.06f;
                        Vector3 intercept = touchedGround ? firstLandingPoint : wallCrossing;
                        float interceptTime = touchedGround ? firstLandingTime : time;
                        return new BattedBallFlight(intercept, wallCrossing, interceptTime, time, false, false, false);
                    }
                }

                if (time > 0.05f && position.y <= 0.06f && velocity.y <= 0f)
                {
                    position.y = 0.06f;
                    if (!touchedGround)
                    {
                        touchedGround = true;
                        firstLandingPoint = position;
                        firstLandingTime = time;
                    }

                    if (clearedWall)
                    {
                        bool inPool = IsInRightFieldPool(position);
                        return new BattedBallFlight(firstLandingPoint, position, firstLandingTime, time, true, bouncedOverWall, inPool);
                    }

                    float reboundSpeed = Mathf.Abs(velocity.y) * TurfBounce;
                    if (reboundSpeed < 0.7f)
                        return new BattedBallFlight(firstLandingPoint, position, firstLandingTime, time, false, false, false);

                    position.y = 0.065f;
                    velocity = new Vector3(
                        velocity.x * TurfRollRetention,
                        reboundSpeed,
                        velocity.z * TurfRollRetention);
                }
            }

            position.y = Mathf.Max(0.06f, position.y);
            Vector3 landing = touchedGround ? firstLandingPoint : position;
            float landingTime = touchedGround ? firstLandingTime : MaximumFlightSteps * FlightStep;
            return new BattedBallFlight(landing, position, landingTime, MaximumFlightSteps * FlightStep, clearedWall, bouncedOverWall, IsInRightFieldPool(position));
        }

        private static bool IsInRightFieldPool(Vector3 point)
        {
            return point.x >= BackyardFieldGeometry.PoolMinimumX
                && point.x <= BackyardFieldGeometry.PoolMaximumX
                && point.z >= BackyardFieldGeometry.PoolMinimumZ
                && point.z <= BackyardFieldGeometry.PoolMaximumZ;
        }

        private static bool TryWallCrossing(Vector3 previous, Vector3 current, out Vector3 crossing)
        {
            crossing = default;
            float earliest = float.MaxValue;

            if (previous.z > BackyardFieldGeometry.CenterWallZ && current.z <= BackyardFieldGeometry.CenterWallZ)
            {
                float fraction = Mathf.InverseLerp(previous.z, current.z, BackyardFieldGeometry.CenterWallZ);
                Vector3 candidate = Vector3.Lerp(previous, current, fraction);
                if (Mathf.Abs(candidate.x) <= BackyardFieldGeometry.SideWallX)
                {
                    earliest = fraction;
                    crossing = candidate;
                }
            }

            for (int sideIndex = 0; sideIndex < 2; sideIndex++)
            {
                float wallX = sideIndex == 0 ? -BackyardFieldGeometry.SideWallX : BackyardFieldGeometry.SideWallX;
                bool crossed = sideIndex == 0
                    ? previous.x > wallX && current.x <= wallX
                    : previous.x < wallX && current.x >= wallX;
                if (!crossed) continue;
                float fraction = Mathf.InverseLerp(previous.x, current.x, wallX);
                Vector3 candidate = Vector3.Lerp(previous, current, fraction);
                if (fraction < earliest
                    && candidate.z <= -0.5f
                    && candidate.z >= BackyardFieldGeometry.CenterWallZ)
                {
                    earliest = fraction;
                    crossing = candidate;
                }
            }

            return earliest < float.MaxValue;
        }

        public static Vector3 ForceBasePosition(ForceBase forceBase)
        {
            switch (forceBase)
            {
                case ForceBase.First: return BackyardFieldGeometry.FirstBase;
                case ForceBase.Second: return BackyardFieldGeometry.SecondBase;
                case ForceBase.Third: return BackyardFieldGeometry.ThirdBase;
                default: return BackyardFieldGeometry.HomePlate;
            }
        }

        private static PlayOutcome ResolveAirBall(
            BattingContactResult contact,
            FieldZone zone,
            float distance,
            BattedBallFlight flight)
        {
            Vector3 landingPoint = flight.LandingPoint;
            FindResponsibleFielder(landingPoint, out DefensiveRole fielder, out Vector3 fielderHome, out float fielderDistance);
            float flightTime = flight.FlightTime;
            float retreatDistance = Mathf.Max(0f, fielderHome.z - landingPoint.z);
            float fielderArrival = PursuitArrivalTime(fielderDistance) + retreatDistance * 0.055f;
            float retreatReachScale = Mathf.Lerp(1f, 0.76f, Mathf.InverseLerp(0.5f, 6f, retreatDistance));
            float catchReach = MaximumAirCatchReach(fielder, flightTime) * retreatReachScale;
            bool passedPitcher = fielder == DefensiveRole.Pitcher && retreatDistance > 1.2f;
            bool caught = fielderDistance <= catchReach
                && fielderArrival + AirCatchSetupTime <= flightTime
                && !passedPitcher;

            if (caught)
            {
                AutomaticPlayPlan catchPlan = new AutomaticPlayPlan(
                    fielder,
                    landingPoint,
                    BallSecurity.AirCatch,
                    flightTime,
                    ForceBase.None,
                    0f,
                    0f,
                    0f,
                    0,
                    true,
                    fielderDistance,
                    fielderArrival,
                    flightTime,
                    catchReach);
                return new PlayOutcome(
                    PlateResult.Flyout,
                    zone,
                    "CAUGHT",
                    $"{FielderLabel(fielder)} gets there before the ball drops",
                    catchPlan);
            }

            Vector3 retrievalPoint = flight.FinalPoint;
            FindResponsibleFielder(retrievalPoint, out fielder, out _, out fielderDistance);
            fielderArrival = PursuitArrivalTime(fielderDistance);
            bool gap = zone == FieldZone.LeftGap || zone == FieldZone.RightGap;
            int bases = distance >= 34f && gap ? 3 : distance >= 25f || gap ? 2 : 1;
            PlateResult result = bases == 3 ? PlateResult.Triple : bases == 2 ? PlateResult.Double : PlateResult.Single;
            ForceBase returnBase = bases == 3 ? ForceBase.Third : bases == 2 ? ForceBase.Second : ForceBase.First;
            float secureTime = Mathf.Max(flight.FinalTime, fielderArrival) + GroundSecureTime;
            float throwRelease = secureTime + TransferTime;
            float throwArrival = throwRelease + Vector3.Distance(retrievalPoint, ForceBasePosition(returnBase)) / ThrowSpeed;
            float runnerArrival = RunnerArrivalForBases(bases);
            AutomaticPlayPlan safePlan = new AutomaticPlayPlan(
                fielder,
                retrievalPoint,
                BallSecurity.GroundPickup,
                secureTime,
                returnBase,
                throwRelease,
                throwArrival,
                runnerArrival,
                bases,
                false,
                fielderDistance,
                fielderArrival,
                flight.FinalTime,
                0f);
            string headline = bases == 3 ? "TRIPLE" : bases == 2 ? "DOUBLE" : contact.ExitVelocityMph < 38f ? "BLOOP SINGLE" : "SINGLE";
            return new PlayOutcome(
                result,
                zone,
                headline,
                $"{FielderLabel(fielder)} retrieves it and throws toward {BaseLabel(returnBase)}; runner arrives safely",
                safePlan);
        }

        private static PlayOutcome ResolveGroundBall(BattingContactResult contact, FieldZone zone, bool forceAtSecond)
        {
            Vector3 direction = new Vector3(contact.ExitVelocity.x, 0f, contact.ExitVelocity.z).normalized;
            float horizontalBallSpeed = new Vector2(contact.ExitVelocity.x, contact.ExitVelocity.z).magnitude;
            float rollDistance = Mathf.Clamp(contact.ExitVelocityMph * 0.33f, 5f, 30f);
            bool intercepted = TryFindGroundInterceptor(
                direction,
                rollDistance,
                horizontalBallSpeed,
                out DefensiveRole fielder,
                out Vector3 fieldPoint,
                out float fielderDistance,
                out float ballAtIntercept,
                out float fielderArrival);
            if (!intercepted)
            {
                fieldPoint = direction * rollDistance;
                fieldPoint.y = 0.06f;
                FindResponsibleFielder(fieldPoint, out fielder, out _, out fielderDistance);
                ballAtIntercept = GroundBallTime(rollDistance, horizontalBallSpeed);
                fielderArrival = PursuitArrivalTime(fielderDistance);
            }
            float secureTime = Mathf.Max(ballAtIntercept, fielderArrival) + GroundSecureTime;
            ForceBase forceBase = forceAtSecond ? ForceBase.Second : ForceBase.First;
            Vector3 forcePosition = ForceBasePosition(forceBase);
            float throwRelease = secureTime + TransferTime;
            float throwArrival = throwRelease + Vector3.Distance(fieldPoint, forcePosition) / ThrowSpeed;
            float runnerDistance = forceAtSecond
                ? Vector3.Distance(BackyardFieldGeometry.FirstBase, BackyardFieldGeometry.SecondBase)
                : Vector3.Distance(BackyardFieldGeometry.HomePlate, BackyardFieldGeometry.FirstBase);
            float runnerArrival = runnerDistance / (forceAtSecond ? ForcedRunnerSpeed : BatterRunnerSpeed);
            bool ballWinsRace = intercepted && throwArrival + 0.01f < runnerArrival;
            int safeBases = !intercepted && rollDistance >= 25f ? 2 : 1;
            AutomaticPlayPlan plan = new AutomaticPlayPlan(
                fielder,
                fieldPoint,
                BallSecurity.GroundPickup,
                secureTime,
                forceBase,
                throwRelease,
                throwArrival,
                runnerArrival,
                ballWinsRace ? 0 : safeBases,
                ballWinsRace,
                fielderDistance,
                fielderArrival,
                ballAtIntercept,
                0f);
            string fielderName = FielderLabel(fielder);
            string baseName = BaseLabel(forceBase);

            if (ballWinsRace)
            {
                return new PlayOutcome(
                    PlateResult.Groundout,
                    zone,
                    "OUT ON THE FORCE",
                    $"{fielderName} fields it cleanly; the throw reaches {baseName} before the runner",
                    plan);
            }

            PlateResult safeResult = safeBases == 2 ? PlateResult.Double : PlateResult.Single;
            return new PlayOutcome(
                safeResult,
                zone,
                safeBases == 2 ? "THROUGH THE GAP" : "INFIELD SINGLE",
                intercepted
                    ? $"{fielderName} throws to {baseName}, but the runner arrives first"
                    : $"The ball gets through; {fielderName} retrieves it after the runner is safe",
                plan);
        }

        private static bool TryFindGroundInterceptor(
            Vector3 direction,
            float rollDistance,
            float horizontalBallSpeed,
            out DefensiveRole role,
            out Vector3 interceptPoint,
            out float pursuitDistance,
            out float ballArrival,
            out float fielderArrival)
        {
            role = DefensiveRole.None;
            interceptPoint = default;
            pursuitDistance = 0f;
            ballArrival = 0f;
            fielderArrival = 0f;
            float earliestSecure = float.MaxValue;

            for (int index = 0; index < DefenderHomes.Length; index++)
            {
                Vector3 home = DefenderHomes[index];
                float alongPath = Vector3.Dot(new Vector3(home.x, 0f, home.z), direction);
                if (alongPath < 3f || alongPath > rollDistance) continue;
                Vector3 candidate = direction * alongPath;
                candidate.y = 0.06f;
                float candidateDistance = Vector2.Distance(
                    new Vector2(home.x, home.z),
                    new Vector2(candidate.x, candidate.z));
                float candidateBallArrival = GroundBallTime(alongPath, horizontalBallSpeed);
                float candidateFielderArrival = PursuitArrivalTime(candidateDistance);
                if (candidateFielderArrival + GroundInterceptSetupTime > candidateBallArrival) continue;
                float candidateSecure = Mathf.Max(candidateBallArrival, candidateFielderArrival) + GroundSecureTime;
                if (candidateSecure >= earliestSecure) continue;

                earliestSecure = candidateSecure;
                role = DefensiveRoles[index];
                interceptPoint = candidate;
                pursuitDistance = candidateDistance;
                ballArrival = candidateBallArrival;
                fielderArrival = candidateFielderArrival;
            }

            return role != DefensiveRole.None;
        }

        private static float GroundBallTime(float distance, float horizontalBallSpeed)
        {
            return distance / Mathf.Max(3.8f, horizontalBallSpeed * 0.48f);
        }

        private static AutomaticPlayPlan RunOnlyPlan(int bases, Vector3 landingPoint)
        {
            return new AutomaticPlayPlan(
                DefensiveRole.None,
                landingPoint,
                BallSecurity.None,
                0f,
                ForceBase.None,
                0f,
                0f,
                RunnerArrivalForBases(bases),
                bases,
                false);
        }

        private static float RunnerArrivalForBases(int bases)
        {
            float distance = 0f;
            Vector3 previous = BackyardFieldGeometry.HomePlate;
            Vector3[] route =
            {
                BackyardFieldGeometry.FirstBase,
                BackyardFieldGeometry.SecondBase,
                BackyardFieldGeometry.ThirdBase,
                BackyardFieldGeometry.HomePlate
            };
            for (int index = 0; index < Mathf.Clamp(bases, 0, 4); index++)
            {
                distance += Vector3.Distance(previous, route[index]);
                previous = route[index];
            }
            return distance / BatterRunnerSpeed;
        }

        public static float PursuitArrivalTime(float distance)
        {
            if (distance <= 0.01f) return FielderReactionSeconds;
            float acceleration = Mathf.Min(FielderAccelerationPenalty, distance * 0.055f);
            return FielderReactionSeconds + acceleration + distance / FielderPursuitSpeed;
        }

        public static float MaximumAirCatchReach(DefensiveRole role, float flightTime)
        {
            float roleLimit = role == DefensiveRole.Pitcher
                ? PitcherMaximumAirReach
                : OutfielderMaximumAirReach;
            float timeLimitedReach = Mathf.Max(0f, flightTime - FielderReactionSeconds - AirCatchSetupTime)
                * FielderPursuitSpeed;
            return Mathf.Min(roleLimit, timeLimitedReach);
        }

        private static void FindResponsibleFielder(
            Vector3 interceptPoint,
            out DefensiveRole role,
            out Vector3 home,
            out float distance)
        {
            role = DefensiveRole.Pitcher;
            home = DefenderHomes[0];
            distance = float.MaxValue;
            for (int index = 0; index < DefenderHomes.Length; index++)
            {
                float candidateDistance = Vector3.Distance(DefenderHomes[index], interceptPoint);
                if (candidateDistance >= distance) continue;
                role = DefensiveRoles[index];
                home = DefenderHomes[index];
                distance = candidateDistance;
            }
        }

        public static FieldZone FieldZoneFor(float sprayDegrees, float distance)
        {
            if (Mathf.Abs(sprayDegrees) > BackyardFieldGeometry.FairTerritoryHalfAngle) return FieldZone.Foul;
            if (distance < 14f) return FieldZone.Infield;
            if (sprayDegrees < -22f) return FieldZone.RightField;
            if (sprayDegrees < -9f) return FieldZone.RightGap;
            if (sprayDegrees <= 9f) return FieldZone.CenterField;
            if (sprayDegrees <= 22f) return FieldZone.LeftGap;
            return FieldZone.LeftField;
        }

        private static string FielderLabel(DefensiveRole role)
        {
            switch (role)
            {
                case DefensiveRole.Pitcher: return "Pitcher";
                case DefensiveRole.LeftFielder: return "Left fielder";
                case DefensiveRole.RightFielder: return "Right fielder";
                default: return "Center rover";
            }
        }

        private static string BaseLabel(ForceBase forceBase)
        {
            switch (forceBase)
            {
                case ForceBase.First: return "first";
                case ForceBase.Second: return "second";
                case ForceBase.Third: return "third";
                default: return "home";
            }
        }
    }
}

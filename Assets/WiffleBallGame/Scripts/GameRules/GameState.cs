namespace PlasticBallLab.GameRules
{
    public static class BackyardFieldGeometry
    {
        public const float BallRadius = 0.0365f;
        public const float FenceHeight = 2.1f;
        public const float CenterWallZ = -37f;
        public const float SideWallX = 29f;
        public const float FairTerritoryHalfAngle = 39f;
        public const float PoolMinimumX = -22.75f;
        public const float PoolMaximumX = -7.25f;
        public const float PoolMinimumZ = -46.2f;
        public const float PoolMaximumZ = -39.2f;
        public static readonly UnityEngine.Vector3 HomePlate = new UnityEngine.Vector3(0f, 0.052f, 0.35f);
        // The gameplay camera looks toward negative Z, which mirrors world X
        // on screen. First/right field therefore use negative world X.
        public static readonly UnityEngine.Vector3 FirstBase = new UnityEngine.Vector3(-3.86f, 0.052f, -8.35f);
        public static readonly UnityEngine.Vector3 SecondBase = new UnityEngine.Vector3(0f, 0.052f, -16.55f);
        public static readonly UnityEngine.Vector3 ThirdBase = new UnityEngine.Vector3(3.86f, 0.052f, -8.35f);
        public static readonly UnityEngine.Vector3 Pitcher = new UnityEngine.Vector3(0f, 0.13f, -12.55f);
        public static readonly UnityEngine.Vector3 LeftFielder = new UnityEngine.Vector3(12.5f, 0.03f, -21f);
        public static readonly UnityEngine.Vector3 CenterRover = new UnityEngine.Vector3(0f, 0.03f, -25f);
        public static readonly UnityEngine.Vector3 RightFielder = new UnityEngine.Vector3(-12.5f, 0.03f, -21f);
    }

    public enum BattingSide
    {
        Visitors,
        Home
    }

    public enum PlateResult
    {
        Ball,
        CalledStrike,
        SwingingStrike,
        Foul,
        Groundout,
        Flyout,
        Single,
        Double,
        Triple,
        HomeRun,
        PoolRuleDouble
    }

    public enum FieldZone
    {
        Foul,
        Infield,
        LeftField,
        CenterField,
        RightField,
        LeftGap,
        RightGap,
        Pool,
        OverFence
    }

    public enum DefensiveRole
    {
        None,
        Pitcher,
        LeftFielder,
        CenterRover,
        RightFielder
    }

    public enum BallSecurity
    {
        None,
        AirCatch,
        GroundPickup
    }

    public enum ForceBase
    {
        None,
        First,
        Second,
        Third
    }

    // Deterministic facts that explain how the automatic defense reached the
    // official result. Presentation consumes these facts; BackyardGameRules
    // remains authoritative by applying only the enclosing PlayOutcome.
    public readonly struct AutomaticPlayPlan
    {
        public AutomaticPlayPlan(
            DefensiveRole fielder,
            UnityEngine.Vector3 interceptPoint,
            BallSecurity security,
            float secureTime,
            ForceBase throwTarget,
            float throwReleaseTime,
            float ballArrivalTime,
            float runnerArrivalTime,
            int batterBases,
            bool ballWinsRace,
            float pursuitDistance = 0f,
            float fielderArrivalTime = 0f,
            float ballAvailableTime = 0f,
            float catchReach = 0f)
        {
            Fielder = fielder;
            InterceptPoint = interceptPoint;
            Security = security;
            SecureTime = secureTime;
            ThrowTarget = throwTarget;
            ThrowReleaseTime = throwReleaseTime;
            BallArrivalTime = ballArrivalTime;
            RunnerArrivalTime = runnerArrivalTime;
            BatterBases = batterBases;
            BallWinsRace = ballWinsRace;
            PursuitDistance = pursuitDistance;
            FielderArrivalTime = fielderArrivalTime;
            BallAvailableTime = ballAvailableTime;
            CatchReach = catchReach;
        }

        public DefensiveRole Fielder { get; }
        public UnityEngine.Vector3 InterceptPoint { get; }
        public BallSecurity Security { get; }
        public float SecureTime { get; }
        public ForceBase ThrowTarget { get; }
        public float ThrowReleaseTime { get; }
        public float BallArrivalTime { get; }
        public float RunnerArrivalTime { get; }
        public int BatterBases { get; }
        public bool BallWinsRace { get; }
        public float PursuitDistance { get; }
        public float FielderArrivalTime { get; }
        public float BallAvailableTime { get; }
        public float CatchReach { get; }
        public bool IsLivePlay => Security != BallSecurity.None || BatterBases > 0;
        public bool HasThrow => ThrowTarget != ForceBase.None;
    }

    public readonly struct PlayOutcome
    {
        public PlayOutcome(PlateResult result, FieldZone zone, string headline, string detail)
            : this(result, zone, headline, detail, default)
        {
        }

        public PlayOutcome(
            PlateResult result,
            FieldZone zone,
            string headline,
            string detail,
            AutomaticPlayPlan automaticPlay)
        {
            Result = result;
            Zone = zone;
            Headline = headline;
            Detail = detail;
            AutomaticPlay = automaticPlay;
        }

        public PlateResult Result { get; }
        public FieldZone Zone { get; }
        public string Headline { get; }
        public string Detail { get; }
        public AutomaticPlayPlan AutomaticPlay { get; }
    }

    public readonly struct RulesTransition
    {
        public RulesTransition(bool plateAppearanceEnded, bool halfEnded, bool gameEnded, int runsScored, string detail)
        {
            PlateAppearanceEnded = plateAppearanceEnded;
            HalfEnded = halfEnded;
            GameEnded = gameEnded;
            RunsScored = runsScored;
            Detail = detail;
        }

        public bool PlateAppearanceEnded { get; }
        public bool HalfEnded { get; }
        public bool GameEnded { get; }
        public int RunsScored { get; }
        public string Detail { get; }
    }

    public sealed class BackyardGameState
    {
        public BattingSide BattingSide { get; internal set; }
        public int Balls { get; internal set; }
        public int Strikes { get; internal set; }
        public int Outs { get; internal set; }
        public int VisitorRuns { get; internal set; }
        public int HomeRuns { get; internal set; }
        public bool RunnerOnFirst { get; internal set; }
        public bool RunnerOnSecond { get; internal set; }
        public bool RunnerOnThird { get; internal set; }
        public int PlateAppearance { get; internal set; }
        public bool GameOver { get; internal set; }
        public int Inning { get; internal set; }

        public int RunsFor(BattingSide side)
        {
            return side == BattingSide.Visitors ? VisitorRuns : HomeRuns;
        }
    }
}

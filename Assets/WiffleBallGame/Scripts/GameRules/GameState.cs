namespace PlasticBallLab.GameRules
{
    public static class BackyardFieldGeometry
    {
        public static readonly UnityEngine.Vector3 FirstBase = new UnityEngine.Vector3(3.86f, 0.052f, -8.35f);
        public static readonly UnityEngine.Vector3 SecondBase = new UnityEngine.Vector3(0f, 0.052f, -16.55f);
        public static readonly UnityEngine.Vector3 ThirdBase = new UnityEngine.Vector3(-3.86f, 0.052f, -8.35f);
        public static readonly UnityEngine.Vector3 Pitcher = new UnityEngine.Vector3(0f, 0.13f, -12.55f);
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

    public readonly struct PlayOutcome
    {
        public PlayOutcome(PlateResult result, FieldZone zone, string headline, string detail)
        {
            Result = result;
            Zone = zone;
            Headline = headline;
            Detail = detail;
        }

        public PlateResult Result { get; }
        public FieldZone Zone { get; }
        public string Headline { get; }
        public string Detail { get; }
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

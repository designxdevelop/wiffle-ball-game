namespace PlasticBallLab.GameRules
{
    // Authoritative, presentation-free rules for the three-inning quick game.
    public sealed class BackyardGameRules
    {
        public const int RegulationInnings = 3;

        public BackyardGameRules()
        {
            State = new BackyardGameState();
            ResetGame();
        }

        public BackyardGameState State { get; }

        public void ResetGame()
        {
            State.BattingSide = BattingSide.Visitors;
            State.Balls = 0;
            State.Strikes = 0;
            State.Outs = 0;
            State.VisitorRuns = 0;
            State.HomeRuns = 0;
            State.RunnerOnFirst = false;
            State.RunnerOnSecond = false;
            State.RunnerOnThird = false;
            State.PlateAppearance = 1;
            State.GameOver = false;
            State.Inning = 1;
        }

        public RulesTransition Apply(PlayOutcome outcome)
        {
            if (State.GameOver)
                return new RulesTransition(false, false, true, 0, "Game complete");

            int runsBefore = State.RunsFor(State.BattingSide);
            bool plateAppearanceEnded = false;
            string detail = outcome.Detail;

            switch (outcome.Result)
            {
                case PlateResult.Ball:
                    State.Balls++;
                    if (State.Balls >= 4)
                    {
                        int walkRuns = ApplyWalk();
                        plateAppearanceEnded = true;
                        detail = walkRuns > 0 ? "Ball four — forced run scores" : "Ball four — take your base";
                    }
                    break;
                case PlateResult.CalledStrike:
                case PlateResult.SwingingStrike:
                    State.Strikes++;
                    if (State.Strikes >= 3)
                    {
                        AddOut();
                        plateAppearanceEnded = true;
                        detail = "Strike three — batter out";
                    }
                    break;
                case PlateResult.Foul:
                    if (State.Strikes < 2) State.Strikes++;
                    break;
                case PlateResult.Groundout:
                    ApplyGroundout(ref detail);
                    plateAppearanceEnded = true;
                    break;
                case PlateResult.Flyout:
                    AddOut();
                    plateAppearanceEnded = true;
                    detail = "Caught before it drops — runners hold";
                    break;
                case PlateResult.Single:
                    AdvanceRunners(1);
                    plateAppearanceEnded = true;
                    break;
                case PlateResult.Double:
                case PlateResult.PoolRuleDouble:
                    AdvanceRunners(2);
                    plateAppearanceEnded = true;
                    break;
                case PlateResult.Triple:
                    AdvanceRunners(3);
                    plateAppearanceEnded = true;
                    break;
                case PlateResult.HomeRun:
                    AdvanceRunners(4);
                    plateAppearanceEnded = true;
                    break;
            }

            int runsScored = State.RunsFor(State.BattingSide) - runsBefore;
            if (State.BattingSide == BattingSide.Home
                && State.Inning >= RegulationInnings
                && State.HomeRuns > State.VisitorRuns)
            {
                State.GameOver = true;
                return new RulesTransition(plateAppearanceEnded, false, true, runsScored, FinalScoreDetail());
            }

            bool halfEnded = State.Outs >= 3;
            bool gameEnded = false;
            if (halfEnded)
            {
                if (State.BattingSide == BattingSide.Visitors)
                {
                    if (State.Inning >= RegulationInnings && State.HomeRuns > State.VisitorRuns)
                    {
                        State.GameOver = true;
                        gameEnded = true;
                        detail = FinalScoreDetail();
                    }
                    else
                    {
                        BeginHomeHalf();
                        detail = "Side retired — CPU comes to bat";
                    }
                }
                else
                {
                    if (State.Inning >= RegulationInnings && State.VisitorRuns != State.HomeRuns)
                    {
                        State.GameOver = true;
                        gameEnded = true;
                        detail = FinalScoreDetail();
                    }
                    else
                    {
                        BeginNextInning();
                        detail = State.Inning > RegulationInnings
                            ? $"Still tied — extra inning {State.Inning}"
                            : $"Inning {State.Inning} — you lead off";
                    }
                }
            }
            else if (plateAppearanceEnded)
            {
                ResetCount();
                State.PlateAppearance++;
            }

            return new RulesTransition(plateAppearanceEnded, halfEnded, gameEnded, runsScored, detail);
        }

        private int ApplyWalk()
        {
            int runs = 0;
            if (State.RunnerOnFirst)
            {
                if (State.RunnerOnSecond)
                {
                    if (State.RunnerOnThird)
                    {
                        ScoreRun();
                        runs++;
                    }
                    State.RunnerOnThird = true;
                }
                State.RunnerOnSecond = true;
            }
            State.RunnerOnFirst = true;
            return runs;
        }

        private void ApplyGroundout(ref string detail)
        {
            AddOut();
            if (State.RunnerOnFirst)
            {
                // The defense takes the shortest force. The batter reaches first;
                // unforced lead runners hold in this quick automatic ruleset.
                State.RunnerOnFirst = true;
                detail = $"Force at second; batter reaches first · {detail}";
            }
            else
            {
                detail = $"Out at first · {detail}";
            }
        }

        private void AdvanceRunners(int bases)
        {
            bool first = State.RunnerOnFirst;
            bool second = State.RunnerOnSecond;
            bool third = State.RunnerOnThird;
            State.RunnerOnFirst = false;
            State.RunnerOnSecond = false;
            State.RunnerOnThird = false;

            AdvanceExistingRunner(3, third, bases);
            AdvanceExistingRunner(2, second, bases);
            AdvanceExistingRunner(1, first, bases);
            AdvanceExistingRunner(0, true, bases);
        }

        private void AdvanceExistingRunner(int startingBase, bool occupied, int bases)
        {
            if (!occupied) return;
            int destination = startingBase + bases;
            if (destination >= 4)
            {
                ScoreRun();
                return;
            }

            if (destination == 1) State.RunnerOnFirst = true;
            else if (destination == 2) State.RunnerOnSecond = true;
            else State.RunnerOnThird = true;
        }

        private void ScoreRun()
        {
            if (State.BattingSide == BattingSide.Visitors) State.VisitorRuns++;
            else State.HomeRuns++;
        }

        private void AddOut()
        {
            State.Outs++;
        }

        private void BeginHomeHalf()
        {
            State.BattingSide = BattingSide.Home;
            State.Outs = 0;
            State.RunnerOnFirst = false;
            State.RunnerOnSecond = false;
            State.RunnerOnThird = false;
            State.PlateAppearance = 1;
            ResetCount();
        }

        private void BeginNextInning()
        {
            State.Inning++;
            State.BattingSide = BattingSide.Visitors;
            State.Outs = 0;
            State.RunnerOnFirst = false;
            State.RunnerOnSecond = false;
            State.RunnerOnThird = false;
            State.PlateAppearance = 1;
            ResetCount();
        }

        private void ResetCount()
        {
            State.Balls = 0;
            State.Strikes = 0;
        }

        private string FinalScoreDetail()
        {
            if (State.VisitorRuns == State.HomeRuns) return $"Tied {State.VisitorRuns}–{State.HomeRuns}";
            return State.VisitorRuns > State.HomeRuns
                ? $"You win {State.VisitorRuns}–{State.HomeRuns}"
                : $"CPU wins {State.HomeRuns}–{State.VisitorRuns}";
        }
    }
}

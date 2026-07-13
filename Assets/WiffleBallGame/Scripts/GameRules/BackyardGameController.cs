using System.Collections;
using PlasticBallLab.BattingLab;
using PlasticBallLab.PitchLab;
using PlasticBallLab.Presentation;
using UnityEngine;

namespace PlasticBallLab.GameRules
{
    public sealed class BackyardGameController : MonoBehaviour
    {
        private PitchLabController pitchLab;
        private BattingLabController battingLab;
        private BattingLabMatchupController matchup;
        private readonly BackyardGameRules rules = new BackyardGameRules();
        private AutomaticRunnerVisual batterRunner;
        private AutomaticRunnerVisual firstRunner;
        private AutomaticRunnerVisual secondRunner;
        private AutomaticRunnerVisual thirdRunner;
        private bool showOnboarding = true;
        private bool paused;
        private bool resolvingPlay;
        private bool waitingForContactPresentation;
        private float contactPresentationDeadline;
        private PlayOutcome pendingContact;
        private string headline = "WELCOME TO THE YARD";
        private string detail = "Three innings. Three outs per side.";
        private float bannerUntil;
        private bool showLabTelemetry;
        private AutomaticFielderVisual leftFielder;
        private AutomaticFielderVisual rover;
        private AutomaticFielderVisual rightFielder;
        private AutomaticFielderVisual pitcherFielder;
        private RightFieldCoveVisual rightFieldCove;

        public void Initialize(
            PitchLabController pitchController,
            BattingLabController battingController,
            BattingLabMatchupController matchupController)
        {
            pitchLab = pitchController;
            battingLab = battingController;
            matchup = matchupController;
            battingLab.PitchCompleted += OnPitchCompleted;
            battingLab.ContactResolved += OnContactResolved;
            battingLab.ContactPresentationCompleted += OnContactPresentationCompleted;
            battingLab.ManualResetEnabled = false;
            SetLabTelemetry(false);
            CreateAutomaticDefense();
            CreateRunnerMarkers();
            rightFieldCove = FindAnyObjectByType<RightFieldCoveVisual>();
            RestartGame();
        }

        private void OnDestroy()
        {
            if (battingLab != null)
            {
                battingLab.PitchCompleted -= OnPitchCompleted;
                battingLab.ContactResolved -= OnContactResolved;
                battingLab.ContactPresentationCompleted -= OnContactPresentationCompleted;
            }
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (showOnboarding)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) StartGame();
                return;
            }

            if (Input.GetKeyDown(KeyCode.F2)) SetLabTelemetry(!showLabTelemetry);

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                SetPaused(!paused);
        }

        private void OnPitchCompleted(CompletedPitch pitch)
        {
            if (resolvingPlay || rules.State.GameOver) return;
            PlayOutcome outcome;
            if (pitch.SwingAttempted)
            {
                outcome = new PlayOutcome(
                    PlateResult.SwingingStrike,
                    FieldZone.Infield,
                    "SWING AND MISS",
                    $"Plate crossing: {pitch.PlatePosition.x:+0.00;-0.00;0.00}, {pitch.PlatePosition.y:0.00}");
            }
            else if (pitch.CrossedStrikeZone)
            {
                outcome = new PlayOutcome(
                    PlateResult.CalledStrike,
                    FieldZone.Infield,
                    "CALLED STRIKE",
                    "The pitch crossed the visible strike zone");
            }
            else
            {
                outcome = new PlayOutcome(
                    PlateResult.Ball,
                    FieldZone.Infield,
                    "BALL",
                    "Outside the visible strike zone");
            }

            ResolveOutcome(outcome, 1.15f);
        }

        private void OnContactResolved(BattingContactResult contact)
        {
            if (resolvingPlay || rules.State.GameOver) return;
            resolvingPlay = true;
            waitingForContactPresentation = true;
            contactPresentationDeadline = Time.unscaledTime + 6.2f;
            SetInputBlocked(true);
            pendingContact = AutomaticFieldResolver.Resolve(contact, rules.State.RunnerOnFirst, pitchLab.SteadyWind);
            if (pendingContact.Result != PlateResult.Foul)
                battingLab.SetBatterVisible(false);
            headline = "BALL IN PLAY";
            detail = OpeningPlayDetail(pendingContact);
            bannerUntil = Time.unscaledTime + 8f;
            StartCoroutine(PresentAutomaticPlay(pendingContact));
        }

        private void OnContactPresentationCompleted()
        {
            if (!waitingForContactPresentation) return;
            waitingForContactPresentation = false;
        }

        private IEnumerator PresentAutomaticPlay(PlayOutcome outcome)
        {
            AutomaticPlayPlan plan = outcome.AutomaticPlay;
            AutomaticFielderVisual fielder = FielderFor(plan.Fielder);
            PrepareRunnerMovement(outcome);
            if (outcome.Zone == FieldZone.Pool)
                rightFieldCove?.ScrambleTo(plan.InterceptPoint);

            float sequenceStart = Time.unscaledTime;
            if (fielder != null && plan.Security != BallSecurity.None)
            {
                fielder.BreakToward(plan.InterceptPoint, Mathf.Max(0.2f, plan.SecureTime));
                yield return WaitUntilPlayTime(sequenceStart, plan.SecureTime);
                bool airCatch = plan.Security == BallSecurity.AirCatch;
                fielder.SecureBall(airCatch);
                battingLab.SecureTrackedBattedBall();
                headline = airCatch ? "AIR CATCH" : "BALL SECURED";
                detail = airCatch
                    ? $"{FielderName(plan.Fielder)} closes on the landing point and makes the catch"
                    : $"{FielderName(plan.Fielder)} gets the ball into hand";
                bannerUntil = Time.unscaledTime + 3f;

                if (airCatch)
                {
                    batterRunner.RunPath(0.52f, BackyardFieldGeometry.HomePlate);
                }
                else if (plan.HasThrow)
                {
                    yield return WaitUntilPlayTime(sequenceStart, plan.ThrowReleaseTime);
                    Vector3 forcePosition = AutomaticFieldResolver.ForceBasePosition(plan.ThrowTarget);
                    fielder.FaceThrow(forcePosition);
                    headline = $"THROW TO {ForceBaseName(plan.ThrowTarget).ToUpperInvariant()}";
                    detail = plan.BallWinsRace ? "Ball and runner converge on the bag" : "Runner is already pressing the play";
                    bannerUntil = Time.unscaledTime + 3f;
                    StartCoroutine(AnimateThrow(fielder.transform.position, forcePosition, plan.BallArrivalTime - plan.ThrowReleaseTime));
                    yield return WaitUntilPlayTime(sequenceStart, Mathf.Max(plan.BallArrivalTime, plan.RunnerArrivalTime));
                    FinishForceRace(outcome);
                }
            }
            else if (plan.RunnerArrivalTime > 0f)
            {
                float revealTime = Mathf.Min(1.45f, plan.RunnerArrivalTime);
                yield return WaitUntilPlayTime(sequenceStart, revealTime);
                headline = outcome.Headline;
                detail = outcome.Detail;
                bannerUntil = Time.unscaledTime + Mathf.Max(2.5f, plan.RunnerArrivalTime - revealTime);
                yield return WaitUntilPlayTime(sequenceStart, plan.RunnerArrivalTime);
            }

            if (plan.Security == BallSecurity.AirCatch)
                yield return new WaitForSecondsRealtime(0.52f);

            while (waitingForContactPresentation && Time.unscaledTime < contactPresentationDeadline)
                yield return null;

            waitingForContactPresentation = false;
            resolvingPlay = false;
            ResolveOutcome(outcome, 1.65f);
        }

        private void ResolveOutcome(PlayOutcome outcome, float holdSeconds)
        {
            resolvingPlay = true;
            SetInputBlocked(true);
            RulesTransition transition = rules.Apply(outcome);
            headline = outcome.Headline;
            detail = transition.Detail;
            if (transition.RunsScored > 0)
                detail += transition.RunsScored == 1 ? " · 1 run scores" : $" · {transition.RunsScored} runs score";
            bannerUntil = Time.unscaledTime + holdSeconds;
            UpdateRunnerMarkers();
            StartCoroutine(AdvanceAfterResult(transition, holdSeconds));
        }

        private IEnumerator AdvanceAfterResult(RulesTransition transition, float holdSeconds)
        {
            yield return new WaitForSecondsRealtime(holdSeconds);
            resolvingPlay = false;
            waitingForContactPresentation = false;
            ReturnFieldersHome();
            if (transition.GameEnded)
            {
                battingLab.SetBatterVisible(true);
                headline = "FINAL";
                detail = transition.Detail;
                bannerUntil = float.PositiveInfinity;
                SetInputBlocked(true);
                yield break;
            }

            if (transition.HalfEnded)
            {
                resolvingPlay = true;
                bool playerPitches = rules.State.BattingSide == BattingSide.Home;
                headline = playerPitches ? $"BOTTOM {rules.State.Inning}" : $"TOP {rules.State.Inning}";
                detail = playerPitches
                    ? "Side retired. Take the mound and get three outs."
                    : "Side retired. Grab a bat and start the next inning.";
                bannerUntil = Time.unscaledTime + 2.8f;
                yield return new WaitForSecondsRealtime(2.8f);
                battingLab.SetBatterVisible(true);
                matchup.SetGameRole(rules.State.BattingSide == BattingSide.Visitors);
                resolvingPlay = false;
            }
            else
            {
                battingLab.SetBatterVisible(true);
                battingLab.ResetAtBat();
            }
            SetInputBlocked(false);
        }

        private void StartGame()
        {
            showOnboarding = false;
            headline = "TOP OF THE INNING";
            detail = "You bat first. Three fast innings; three outs per side.";
            bannerUntil = Time.unscaledTime + 3.5f;
            SetInputBlocked(false);
        }

        private void RestartGame()
        {
            StopAllCoroutines();
            Time.timeScale = 1f;
            paused = false;
            resolvingPlay = false;
            waitingForContactPresentation = false;
            battingLab.SetBatterVisible(true);
            rules.ResetGame();
            showOnboarding = true;
            headline = "WELCOME TO THE YARD";
            detail = "Three innings. Three outs per side.";
            bannerUntil = float.PositiveInfinity;
            UpdateRunnerMarkers();
            SetInputBlocked(true);
            matchup.SetGameRole(true);
        }

        private void SetPaused(bool shouldPause)
        {
            paused = shouldPause;
            Time.timeScale = paused ? 0f : 1f;
            SetInputBlocked(paused || resolvingPlay || rules.State.GameOver);
        }

        private void SetInputBlocked(bool blocked)
        {
            pitchLab.InputBlocked = blocked;
            battingLab.InputBlocked = blocked;
            matchup.InputBlocked = blocked;
        }

        private void SetLabTelemetry(bool visible)
        {
            showLabTelemetry = visible;
            pitchLab.HudVisible = visible;
            battingLab.HudVisible = visible;
        }

        private void CreateAutomaticDefense()
        {
            Transform defense = new GameObject("Four Player Automatic Defense").transform;
            GameObject pitcher = GameObject.Find("Backyard Pitcher");
            if (pitcher != null)
            {
                pitcherFielder = pitcher.AddComponent<AutomaticFielderVisual>();
                pitcherFielder.InitializeExisting(pitcher.transform.position);
            }
            leftFielder = CreateFielder(defense, "Left Fielder", BackyardFieldGeometry.LeftFielder);
            rover = CreateFielder(defense, "Center Rover", BackyardFieldGeometry.CenterRover);
            rightFielder = CreateFielder(defense, "Right Fielder", BackyardFieldGeometry.RightFielder);
        }

        private static AutomaticFielderVisual CreateFielder(Transform parent, string name, Vector3 position)
        {
            GameObject fielder = new GameObject(name);
            fielder.transform.SetParent(parent);
            AutomaticFielderVisual visual = fielder.AddComponent<AutomaticFielderVisual>();
            visual.Initialize(name, position);
            return visual;
        }

        private AutomaticFielderVisual FielderFor(DefensiveRole role)
        {
            switch (role)
            {
                case DefensiveRole.Pitcher: return pitcherFielder;
                case DefensiveRole.LeftFielder: return leftFielder;
                case DefensiveRole.RightFielder: return rightFielder;
                case DefensiveRole.CenterRover: return rover;
                default: return null;
            }
        }

        private void ReturnFieldersHome()
        {
            leftFielder?.ReturnHome();
            rover?.ReturnHome();
            rightFielder?.ReturnHome();
            pitcherFielder?.ReturnHome();
        }

        private void CreateRunnerMarkers()
        {
            Transform runners = new GameObject("Automatic Baserunners").transform;
            batterRunner = CreateRunner(runners, "Batter Runner", BackyardFieldGeometry.HomePlate, 155f);
            firstRunner = CreateRunner(runners, "Runner From First", BackyardFieldGeometry.FirstBase, 155f);
            secondRunner = CreateRunner(runners, "Runner From Second", BackyardFieldGeometry.SecondBase, -155f);
            thirdRunner = CreateRunner(runners, "Runner From Third", BackyardFieldGeometry.ThirdBase, -25f);
        }

        private static AutomaticRunnerVisual CreateRunner(Transform parent, string name, Vector3 position, float yaw)
        {
            GameObject runner = new GameObject(name);
            runner.name = name;
            runner.transform.SetParent(parent);
            runner.transform.position = position;
            runner.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            AutomaticRunnerVisual visual = runner.AddComponent<AutomaticRunnerVisual>();
            visual.Initialize(name);
            visual.Place(position, false);
            return visual;
        }

        private void UpdateRunnerMarkers()
        {
            batterRunner?.Place(BackyardFieldGeometry.HomePlate, false);
            firstRunner?.Place(BackyardFieldGeometry.FirstBase, rules.State.RunnerOnFirst);
            secondRunner?.Place(BackyardFieldGeometry.SecondBase, rules.State.RunnerOnSecond);
            thirdRunner?.Place(BackyardFieldGeometry.ThirdBase, rules.State.RunnerOnThird);
        }

        private void PrepareRunnerMovement(PlayOutcome outcome)
        {
            AutomaticPlayPlan plan = outcome.AutomaticPlay;
            bool firstOccupied = rules.State.RunnerOnFirst;
            bool secondOccupied = rules.State.RunnerOnSecond;
            bool thirdOccupied = rules.State.RunnerOnThird;

            batterRunner.Place(BackyardFieldGeometry.HomePlate, outcome.Result != PlateResult.Foul);
            firstRunner.Place(BackyardFieldGeometry.FirstBase, firstOccupied);
            secondRunner.Place(BackyardFieldGeometry.SecondBase, secondOccupied);
            thirdRunner.Place(BackyardFieldGeometry.ThirdBase, thirdOccupied);

            if (outcome.Result == PlateResult.Foul) return;

            if (outcome.Result == PlateResult.Flyout)
            {
                batterRunner.RunPath(
                    Mathf.Max(0.35f, plan.SecureTime * 0.82f),
                    Vector3.Lerp(BackyardFieldGeometry.HomePlate, BackyardFieldGeometry.FirstBase, 0.34f));
                return;
            }

            if (outcome.Result == PlateResult.Groundout)
            {
                batterRunner.RunPath(2.15f, BackyardFieldGeometry.FirstBase);
                if (firstOccupied && plan.ThrowTarget == ForceBase.Second)
                    firstRunner.RunPath(plan.RunnerArrivalTime, BackyardFieldGeometry.SecondBase);
                return;
            }

            // Runner animation follows the same result BackyardGameRules will
            // apply, rather than duplicating the resolver's presentation hint.
            // This keeps a single visibly ending at first even if a future
            // automatic-defense implementation changes its internal plan.
            int bases = BasesForOutcome(outcome.Result);
            if (bases <= 0) return;
            RunBases(batterRunner, 0, bases, plan.RunnerArrivalTime);
            if (firstOccupied) RunBases(firstRunner, 1, bases);
            if (secondOccupied) RunBases(secondRunner, 2, bases);
            if (thirdOccupied) RunBases(thirdRunner, 3, bases);
        }

        private static void RunBases(AutomaticRunnerVisual runner, int startingBase, int bases, float requestedDuration = 0f)
        {
            Vector3 start = BasePosition(startingBase);
            int steps = Mathf.Min(bases, 4 - startingBase);
            Vector3[] route = new Vector3[steps];
            float distance = 0f;
            Vector3 previous = start;
            for (int index = 0; index < steps; index++)
            {
                route[index] = BasePosition(startingBase + index + 1);
                distance += Vector3.Distance(previous, route[index]);
                previous = route[index];
            }
            float duration = requestedDuration > 0f ? requestedDuration : distance / 5.15f;
            runner.RunPath(duration, route);
        }

        private static Vector3 BasePosition(int baseIndex)
        {
            switch (baseIndex)
            {
                case 1: return BackyardFieldGeometry.FirstBase;
                case 2: return BackyardFieldGeometry.SecondBase;
                case 3: return BackyardFieldGeometry.ThirdBase;
                default: return BackyardFieldGeometry.HomePlate;
            }
        }

        public static int BasesForOutcome(PlateResult result)
        {
            switch (result)
            {
                case PlateResult.Single: return 1;
                case PlateResult.Double:
                case PlateResult.PoolRuleDouble: return 2;
                case PlateResult.Triple: return 3;
                case PlateResult.HomeRun: return 4;
                default: return 0;
            }
        }

        private static IEnumerator WaitUntilPlayTime(float sequenceStart, float targetTime)
        {
            while (Time.unscaledTime - sequenceStart < targetTime)
                yield return null;
        }

        private IEnumerator AnimateThrow(Vector3 origin, Vector3 destination, float duration)
        {
            GameObject throwBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            throwBall.name = "Automatic Fielding Throw";
            throwBall.transform.localScale = Vector3.one * 0.13f;
            Collider throwCollider = throwBall.GetComponent<Collider>();
            if (throwCollider != null) throwCollider.enabled = false;
            Renderer renderer = throwBall.GetComponent<Renderer>();
            renderer.sharedMaterial = PrototypeMaterial.Create(new Color(0.98f, 0.94f, 0.76f), 0.3f);
            TrailRenderer trail = throwBall.AddComponent<TrailRenderer>();
            trail.time = 0.28f;
            trail.startWidth = 0.045f;
            trail.endWidth = 0.006f;
            trail.material = PrototypeMaterial.CreateTrail();
            trail.startColor = new Color(1f, 0.78f, 0.2f, 0.95f);
            trail.endColor = new Color(1f, 0.5f, 0.08f, 0.05f);

            Vector3 start = origin + Vector3.up * 1.25f;
            Vector3 end = destination + Vector3.up * 0.72f;
            float elapsed = 0f;
            duration = Mathf.Max(0.16f, duration);
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);
                throwBall.transform.position = Vector3.Lerp(start, end, progress)
                    + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * 0.65f);
                yield return null;
            }
            Destroy(throwBall);
        }

        private void FinishForceRace(PlayOutcome outcome)
        {
            AutomaticPlayPlan plan = outcome.AutomaticPlay;
            if (plan.BallWinsRace)
            {
                headline = $"OUT AT {ForceBaseName(plan.ThrowTarget).ToUpperInvariant()}";
                detail = "The secured ball reaches the bag before the forced runner";
                if (plan.ThrowTarget == ForceBase.First) batterRunner.Place(BackyardFieldGeometry.FirstBase, false);
                else if (plan.ThrowTarget == ForceBase.Second) firstRunner.Place(BackyardFieldGeometry.SecondBase, false);
            }
            else
            {
                headline = "SAFE";
                detail = $"Runner reaches {ForceBaseName(plan.ThrowTarget)} before the throw";
            }
            bannerUntil = Time.unscaledTime + 2.5f;
        }

        private static string OpeningPlayDetail(PlayOutcome outcome)
        {
            AutomaticPlayPlan plan = outcome.AutomaticPlay;
            if (plan.Fielder == DefensiveRole.None)
                return outcome.Result == PlateResult.HomeRun ? "It is carrying beyond the wall" : "The house rule is in play";
            return $"{FielderName(plan.Fielder)} breaks toward {ZoneName(outcome.Zone)}";
        }

        private static string FielderName(DefensiveRole role)
        {
            switch (role)
            {
                case DefensiveRole.Pitcher: return "Pitcher";
                case DefensiveRole.LeftFielder: return "Left fielder";
                case DefensiveRole.RightFielder: return "Right fielder";
                default: return "Center rover";
            }
        }

        private static string ForceBaseName(ForceBase forceBase)
        {
            switch (forceBase)
            {
                case ForceBase.First: return "first";
                case ForceBase.Second: return "second";
                case ForceBase.Third: return "third";
                default: return "home";
            }
        }

        private void OnGUI()
        {
            DrawScoreboard();
            DrawContextControls();
            if (Time.unscaledTime < bannerUntil) DrawResultBanner();
            if (showOnboarding) DrawOnboarding();
            else if (paused) DrawPauseOverlay();
            else if (rules.State.GameOver) DrawFinalOverlay();
        }

        private void DrawScoreboard()
        {
            float width = 560f;
            float x = Screen.width * 0.5f - width * 0.5f;
            Rect panel = new Rect(x, 18f, width, 138f);
            string half = rules.State.BattingSide == BattingSide.Visitors ? "TOP" : "BOTTOM";
            string inning = rules.State.Inning > BackyardGameRules.RegulationInnings ? $"EXTRA {rules.State.Inning}" : $"{half} {rules.State.Inning}";
            BackyardHud.Panel(panel, $"{inning}  ·  PA {rules.State.PlateAppearance}", "BACKYARD QUICK GAME");
            BackyardHud.Metric(new Rect(x + 24f, 72f, 220f, 30f), $"YOU  {rules.State.VisitorRuns}");
            BackyardHud.Metric(new Rect(x + 282f, 72f, 220f, 30f), $"CPU  {rules.State.HomeRuns}");
            BackyardHud.Label(new Rect(x + 24f, 107f, 220f, 26f), $"COUNT  {rules.State.Balls}–{rules.State.Strikes}");
            BackyardHud.Label(new Rect(x + 282f, 107f, 160f, 26f), $"OUTS  {rules.State.Outs}/3");
            DrawBaseDiamond(new Vector2(x + 513f, 132f));
        }

        private void DrawContextControls()
        {
            if (showOnboarding || paused || rules.State.GameOver) return;
            float width = 760f;
            float x = Screen.width * 0.5f - width * 0.5f;
            float y = Screen.height - 56f;
            Rect panel = new Rect(x, y, width, 40f);
            GUI.color = new Color(0f, 0f, 0f, 0.66f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            string controls = rules.State.BattingSide == BattingSide.Visitors
                ? "WASD AIM   SPACE/F CONTACT   G POWER   B BUNT"
                : "MOUSE/WASD AIM   Q/E POWER   1–5 PITCH   SPACE THROW";
            BackyardHud.Label(new Rect(x + 18f, y + 7f, 610f, 26f), controls);
            BackyardHud.MutedLabel(new Rect(x + 636f, y + 9f, 110f, 24f), "F2 LAB DATA");
        }

        private void DrawBaseDiamond(Vector2 center)
        {
            DrawBase(center + new Vector2(13f, -13f), rules.State.RunnerOnFirst);
            DrawBase(center + new Vector2(0f, -26f), rules.State.RunnerOnSecond);
            DrawBase(center + new Vector2(-13f, -13f), rules.State.RunnerOnThird);
        }

        private static void DrawBase(Vector2 center, bool occupied)
        {
            Color previous = GUI.color;
            GUI.color = occupied ? BackyardHud.Accent : new Color(0.58f, 0.61f, 0.56f, 0.72f);
            GUI.DrawTexture(new Rect(center.x - 4f, center.y - 4f, 8f, 8f), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private void DrawResultBanner()
        {
            float x = Screen.width * 0.5f - 340f;
            Rect panel = new Rect(x, 170f, 680f, 118f);
            BackyardHud.ResultPanel(panel, headline, detail);
        }

        private void DrawOnboarding()
        {
            float x = Screen.width * 0.5f - 380f;
            float y = Screen.height * 0.5f - 235f;
            Rect panel = new Rect(x, y, 760f, 470f);
            BackyardHud.Panel(panel, "A complete three-inning backyard game", "FIRST TO THE PLATE");
            BackyardHud.Metric(new Rect(x + 32f, y + 76f, 696f, 34f), "YOU BAT TOP · YOU PITCH BOTTOM");
            BackyardHud.Label(new Rect(x + 32f, y + 122f, 696f, 58f), "Play three fast innings with three outs per side. Ties continue into extras; the home side can walk it off.");
            BackyardHud.Label(new Rect(x + 32f, y + 190f, 696f, 28f), "BATTING   Aim at the pitch · Space/F contact · G power · B bunt");
            BackyardHud.Label(new Rect(x + 32f, y + 226f, 696f, 28f), "PITCHING  Mouse/WASD aim · Q/E power · 1–5 pitch · Space throw");
            BackyardHud.Label(new Rect(x + 32f, y + 264f, 696f, 56f), "LIVE PLAY  Fielders break, catch or pick up, then throw. Runners move automatically along the base paths.");
            BackyardHud.MutedLabel(new Rect(x + 32f, y + 330f, 696f, 24f), "ESC / P pauses · F2 toggles optional lab telemetry");
            if (BackyardHud.Button(new Rect(x + 205f, y + 382f, 350f, 46f), "PLAY BALL  [ENTER / SPACE]", true)) StartGame();
        }

        private void DrawPauseOverlay()
        {
            float x = Screen.width * 0.5f - 210f;
            float y = Screen.height * 0.5f - 120f;
            Rect panel = new Rect(x, y, 420f, 240f);
            BackyardHud.Panel(panel, "The yard is waiting", "PAUSED");
            if (BackyardHud.Button(new Rect(x + 32f, y + 88f, 356f, 42f), "RESUME  [ESC / P]", true)) SetPaused(false);
            if (BackyardHud.Button(new Rect(x + 32f, y + 148f, 356f, 42f), "RESTART GAME", false)) RestartGame();
        }

        private void DrawFinalOverlay()
        {
            float x = Screen.width * 0.5f - 230f;
            float y = Screen.height * 0.5f - 125f;
            Rect panel = new Rect(x, y, 460f, 250f);
            BackyardHud.Panel(panel, detail, "GAME COMPLETE");
            BackyardHud.Metric(new Rect(x + 40f, y + 92f, 380f, 36f), $"YOU {rules.State.VisitorRuns}  ·  CPU {rules.State.HomeRuns}");
            if (BackyardHud.Button(new Rect(x + 52f, y + 160f, 356f, 44f), "PLAY ANOTHER GAME", true)) RestartGame();
        }

        private static string ZoneName(FieldZone zone)
        {
            switch (zone)
            {
                case FieldZone.LeftField: return "LEFT FIELD";
                case FieldZone.LeftGap: return "LEFT-CENTER GAP";
                case FieldZone.RightGap: return "RIGHT-CENTER GAP";
                case FieldZone.RightField: return "RIGHT FIELD";
                case FieldZone.Infield: return "INFIELD";
                case FieldZone.Pool: return "POOL";
                case FieldZone.OverFence: return "WALL";
                default: return "FOUL GROUND";
            }
        }
    }
}

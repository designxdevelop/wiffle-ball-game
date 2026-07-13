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
        private GameObject firstRunner;
        private GameObject secondRunner;
        private GameObject thirdRunner;
        private bool showOnboarding = true;
        private bool paused;
        private bool resolvingPlay;
        private bool waitingForContactPresentation;
        private PlayOutcome pendingContact;
        private string headline = "WELCOME TO THE YARD";
        private string detail = "Three innings. Three outs per side.";
        private float bannerUntil;
        private bool showLabTelemetry;
        private AutomaticFielderVisual leftFielder;
        private AutomaticFielderVisual rover;
        private AutomaticFielderVisual rightFielder;
        private AutomaticFielderVisual pitcherFielder;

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
            SetInputBlocked(true);
            pendingContact = AutomaticFieldResolver.Resolve(contact, rules.State.RunnerOnFirst);
            SendFielderToBall(pendingContact.Zone, AutomaticFieldResolver.ProjectedLandingPoint(contact.ExitVelocity));
            headline = "BALL IN PLAY";
            detail = $"Automatic defense reads {ZoneName(pendingContact.Zone)} · {contact.ExitVelocityMph:0} MPH · {contact.LaunchAngle:+0;-0;0}°";
            bannerUntil = Time.unscaledTime + 8f;
            StartCoroutine(ContactResolutionFallback());
        }

        private void OnContactPresentationCompleted()
        {
            if (!waitingForContactPresentation) return;
            waitingForContactPresentation = false;
            resolvingPlay = false;
            ResolveOutcome(pendingContact, 1.35f);
        }

        private IEnumerator ContactResolutionFallback()
        {
            yield return new WaitForSecondsRealtime(6.2f);
            if (!waitingForContactPresentation) yield break;
            waitingForContactPresentation = false;
            resolvingPlay = false;
            ResolveOutcome(pendingContact, 1.35f);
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
                headline = "FINAL";
                detail = transition.Detail;
                bannerUntil = float.PositiveInfinity;
                SetInputBlocked(true);
                yield break;
            }

            if (transition.HalfEnded)
            {
                matchup.SetGameRole(rules.State.BattingSide == BattingSide.Visitors);
            }
            else
            {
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
            leftFielder = CreateFielder(defense, "Left Fielder", new Vector3(-12.5f, 0.03f, -21f));
            rover = CreateFielder(defense, "Center Rover", new Vector3(0f, 0.03f, -25f));
            rightFielder = CreateFielder(defense, "Right Fielder", new Vector3(12.5f, 0.03f, -21f));
        }

        private static AutomaticFielderVisual CreateFielder(Transform parent, string name, Vector3 position)
        {
            GameObject fielder = new GameObject(name);
            fielder.transform.SetParent(parent);
            AutomaticFielderVisual visual = fielder.AddComponent<AutomaticFielderVisual>();
            visual.Initialize(name, position);
            return visual;
        }

        private void SendFielderToBall(FieldZone zone, Vector3 landingPoint)
        {
            if (zone == FieldZone.Infield) pitcherFielder?.BreakToward(landingPoint);
            else if (zone == FieldZone.LeftField || zone == FieldZone.LeftGap) leftFielder.BreakToward(landingPoint);
            else if (zone == FieldZone.RightField || zone == FieldZone.RightGap || zone == FieldZone.Pool) rightFielder.BreakToward(landingPoint);
            else rover.BreakToward(landingPoint);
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
            firstRunner = CreateRunner(runners, "Runner On First", BackyardFieldGeometry.FirstBase, 135f);
            secondRunner = CreateRunner(runners, "Runner On Second", BackyardFieldGeometry.SecondBase, 180f);
            thirdRunner = CreateRunner(runners, "Runner On Third", BackyardFieldGeometry.ThirdBase, -135f);
        }

        private static GameObject CreateRunner(Transform parent, string name, Vector3 position, float yaw)
        {
            GameObject runner = new GameObject(name);
            runner.name = name;
            runner.transform.SetParent(parent);
            runner.transform.position = position;
            runner.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            Transform model = PrototypePlayerVisual.CreateRunnerModel($"{name} Model");
            model.SetParent(runner.transform, false);
            model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            return runner;
        }

        private void UpdateRunnerMarkers()
        {
            if (firstRunner != null) firstRunner.SetActive(rules.State.RunnerOnFirst);
            if (secondRunner != null) secondRunner.SetActive(rules.State.RunnerOnSecond);
            if (thirdRunner != null) thirdRunner.SetActive(rules.State.RunnerOnThird);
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
            float width = 480f;
            float x = Screen.width * 0.5f - width * 0.5f;
            Rect panel = new Rect(x, 18f, width, 128f);
            string half = rules.State.BattingSide == BattingSide.Visitors ? "TOP" : "BOTTOM";
            string inning = rules.State.Inning > BackyardGameRules.RegulationInnings ? $"EXTRA {rules.State.Inning}" : $"{half} {rules.State.Inning}";
            BackyardHud.Panel(panel, $"{inning}  ·  PA {rules.State.PlateAppearance}", "BACKYARD QUICK GAME");
            BackyardHud.Metric(new Rect(x + 20f, 68f, 205f, 28f), $"YOU  {rules.State.VisitorRuns}");
            BackyardHud.Metric(new Rect(x + 245f, 68f, 205f, 28f), $"CPU  {rules.State.HomeRuns}");
            BackyardHud.Label(new Rect(x + 20f, 101f, 205f, 24f), $"COUNT  {rules.State.Balls}–{rules.State.Strikes}");
            BackyardHud.Label(new Rect(x + 245f, 101f, 145f, 24f), $"OUTS  {rules.State.Outs}/3");
            DrawBaseDiamond(new Vector2(x + 434f, 122f));
        }

        private void DrawContextControls()
        {
            if (showOnboarding || paused || rules.State.GameOver) return;
            float width = 620f;
            float x = Screen.width * 0.5f - width * 0.5f;
            float y = Screen.height - 56f;
            Rect panel = new Rect(x, y, width, 38f);
            GUI.color = new Color(0f, 0f, 0f, 0.66f);
            GUI.DrawTexture(panel, Texture2D.whiteTexture);
            GUI.color = Color.white;
            string controls = rules.State.BattingSide == BattingSide.Visitors
                ? "WASD AIM   SPACE/F CONTACT   G POWER   B BUNT"
                : "MOUSE/WASD AIM   Q/E POWER   1–5 PITCH   SPACE THROW";
            BackyardHud.Label(new Rect(x + 18f, y + 7f, 500f, 26f), controls);
            BackyardHud.MutedLabel(new Rect(x + 500f, y + 9f, 110f, 24f), "F2 LAB DATA");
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
            float x = Screen.width * 0.5f - 260f;
            Rect panel = new Rect(x, 158f, 520f, 82f);
            BackyardHud.Panel(panel, detail, headline);
        }

        private void DrawOnboarding()
        {
            float x = Screen.width * 0.5f - 310f;
            float y = Screen.height * 0.5f - 205f;
            Rect panel = new Rect(x, y, 620f, 410f);
            BackyardHud.Panel(panel, "A complete three-inning backyard game", "FIRST TO THE PLATE");
            BackyardHud.Metric(new Rect(x + 28f, y + 72f, 564f, 34f), "YOU BAT TOP · YOU PITCH BOTTOM");
            BackyardHud.Label(new Rect(x + 28f, y + 118f, 564f, 58f), "Play three fast innings with three outs per side. Ties continue into extras; the home side can walk it off.");
            BackyardHud.Label(new Rect(x + 28f, y + 184f, 564f, 28f), "BATTING   WASD aim · Space/F contact · G power · B bunt");
            BackyardHud.Label(new Rect(x + 28f, y + 219f, 564f, 28f), "PITCHING  Mouse/WASD aim · Q/E power · 1–5 pitch · Space throw");
            BackyardHud.Label(new Rect(x + 28f, y + 254f, 564f, 42f), "FIELDING  Automatic zone defense resolves fair/foul, outs, hits, the wall, and the right-field pool double.");
            BackyardHud.MutedLabel(new Rect(x + 28f, y + 304f, 564f, 24f), "ESC / P pauses · F2 toggles optional lab telemetry");
            if (BackyardHud.Button(new Rect(x + 155f, y + 345f, 310f, 42f), "PLAY BALL  [ENTER / SPACE]", true)) StartGame();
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
            if (BackyardHud.Button(new Rect(x + 52f, y + 160f, 356f, 44f), "PLAY ANOTHER INNING", true)) RestartGame();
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

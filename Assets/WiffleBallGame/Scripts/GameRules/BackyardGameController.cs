using System.Collections;
using PlasticBallLab.BattingLab;
using PlasticBallLab.PitchLab;
using PlasticBallLab.Presentation;
using PlasticBallLab.Presentation.Audio;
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
        private System.Random windRandom;
        private Vector3 windShiftStart;
        private Vector3 windShiftTarget;
        private float windShiftStartedAt;
        private bool windShifting;
        private const float WindShiftDuration = 2.35f;
        private const float SideTransitionDuration = 1.65f;
        private PitchKind[] cpuRepertoire;
        private GameFeedbackEventHub feedback;
        private BackyardAudioDirector audioDirector;
        private int feedbackSequence;
        private int pauseSettingRow;

        public void Initialize(
            PitchLabController pitchController,
            BattingLabController battingController,
            BattingLabMatchupController matchupController,
            GameFeedbackEventHub feedbackHub,
            BackyardAudioDirector audio)
        {
            pitchLab = pitchController;
            battingLab = battingController;
            matchup = matchupController;
            feedback = feedbackHub;
            audioDirector = audio;
            battingLab.PitchCompleted += OnPitchCompleted;
            battingLab.ContactResolved += OnContactResolved;
            battingLab.ContactPresentationCompleted += OnContactPresentationCompleted;
            battingLab.ManualResetEnabled = false;
            pitchLab.WindInputEnabled = false;
            pitchLab.PowerPulseEnabled = true;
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
            UpdateGameWind();
            if (showOnboarding)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)) StartGame();
                return;
            }

            if (Input.GetKeyDown(KeyCode.F2)) SetLabTelemetry(!showLabTelemetry);

            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
                SetPaused(!paused);

            if (paused) HandlePauseSettingsInput();
        }

        private void OnPitchCompleted(CompletedPitch pitch)
        {
            if (resolvingPlay || rules.State.GameOver) return;
            feedback.Publish(new GameFeedbackEvent(GameFeedbackCue.PitchCatch));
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
            {
                rightFieldCove?.ScrambleTo(plan.InterceptPoint);
                feedback.Publish(new GameFeedbackEvent(GameFeedbackCue.CoveSplash));
            }

            float sequenceStart = Time.unscaledTime;
            if (fielder != null && plan.Security != BallSecurity.None)
            {
                float pursuitTime = plan.FielderArrivalTime > 0f
                    ? plan.FielderArrivalTime
                    : plan.SecureTime;
                fielder.BreakToward(plan.InterceptPoint, Mathf.Max(0.2f, pursuitTime));
                yield return WaitUntilPlayTime(sequenceStart, plan.SecureTime);
                bool airCatch = plan.Security == BallSecurity.AirCatch;
                fielder.SecureBall(airCatch);
                feedback.Publish(GameFeedbackEvent.FromSecurity(plan.Security));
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
                    feedback.Publish(new GameFeedbackEvent(GameFeedbackCue.Throw));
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
                feedback.Publish(new GameFeedbackEvent(GameFeedbackCue.BaseArrival));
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
            PublishOfficialResult(outcome, transition);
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
                feedback.Publish(new GameFeedbackEvent(
                    rules.State.VisitorRuns > rules.State.HomeRuns
                        ? GameFeedbackCue.FinalWin
                        : GameFeedbackCue.FinalLoss,
                    1f,
                    ++feedbackSequence));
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
                bannerUntil = Time.unscaledTime + SideTransitionDuration;
                feedback.Publish(new GameFeedbackEvent(GameFeedbackCue.SideTransition, 1f, ++feedbackSequence));
                BeginWindShift();
                yield return new WaitForSecondsRealtime(SideTransitionDuration);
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
            audioDirector?.SetPaused(false);
            resolvingPlay = false;
            waitingForContactPresentation = false;
            battingLab.SetBatterVisible(true);
            rules.ResetGame();
            int windSeed = unchecked(System.Environment.TickCount ^ (int)System.DateTime.UtcNow.Ticks);
            windRandom = new System.Random(windSeed);
            PitchKind[] playerRepertoire = GeneratePitchRepertoire(windSeed ^ 0x51f2a9);
            cpuRepertoire = GeneratePitchRepertoire(windSeed ^ 0x2ba7d3);
            if (RepertoiresMatch(playerRepertoire, cpuRepertoire))
            {
                PitchKind temporary = cpuRepertoire[0];
                cpuRepertoire[0] = cpuRepertoire[1];
                cpuRepertoire[1] = temporary;
            }
            pitchLab.SetQuickRepertoire(playerRepertoire);
            matchup.SetComputerPitchRepertoire(cpuRepertoire);
            windShifting = false;
            pitchLab.SetSteadyWind(new Vector3(NextCrosswind(), 0f, 0f));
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
            audioDirector?.SetPaused(paused);
            SetInputBlocked(paused || resolvingPlay || rules.State.GameOver);
        }

        private void SetInputBlocked(bool blocked)
        {
            pitchLab.InputBlocked = blocked;
            battingLab.InputBlocked = blocked;
            matchup.InputBlocked = blocked;
        }

        private void HandlePauseSettingsInput()
        {
            if (Input.GetKeyDown(KeyCode.UpArrow)) pauseSettingRow = 0;
            if (Input.GetKeyDown(KeyCode.DownArrow)) pauseSettingRow = 1;
            float direction = Input.GetKeyDown(KeyCode.LeftArrow) ? -1f
                : Input.GetKeyDown(KeyCode.RightArrow) ? 1f : 0f;
            if (Mathf.Approximately(direction, 0f)) return;
            if (pauseSettingRow == 0)
                audioDirector.SetMaster(audioDirector.Settings.MasterVolume + direction * 0.05f);
            else
                audioDirector.SetSfx(audioDirector.Settings.SfxVolume + direction * 0.05f);
        }

        private void SetLabTelemetry(bool visible)
        {
            showLabTelemetry = visible;
            pitchLab.HudVisible = visible;
            battingLab.HudVisible = visible;
            if (audioDirector != null) audioDirector.HudVisible = visible;
        }

        private void PublishOfficialResult(PlayOutcome outcome, RulesTransition transition)
        {
            switch (outcome.Result)
            {
                case PlateResult.Foul:
                    feedback.Publish(new GameFeedbackEvent(GameFeedbackCue.Foul));
                    break;
                case PlateResult.CalledStrike:
                case PlateResult.SwingingStrike:
                    feedback.Publish(new GameFeedbackEvent(
                        transition.PlateAppearanceEnded ? GameFeedbackCue.Out : GameFeedbackCue.Strike));
                    break;
                case PlateResult.Groundout:
                case PlateResult.Flyout:
                    feedback.Publish(new GameFeedbackEvent(GameFeedbackCue.Out));
                    break;
            }
        }

        private void BeginWindShift()
        {
            windShiftStart = pitchLab.SteadyWind;
            float next = NextCrosswind();
            for (int attempt = 0; attempt < 4 && Mathf.Abs(next - windShiftStart.x) < 0.65f; attempt++)
                next = NextCrosswind();
            windShiftTarget = new Vector3(next, 0f, 0f);
            windShiftStartedAt = Time.unscaledTime;
            windShifting = true;
        }

        private void UpdateGameWind()
        {
            if (!windShifting || pitchLab == null) return;
            float progress = Mathf.Clamp01((Time.unscaledTime - windShiftStartedAt) / WindShiftDuration);
            float eased = progress * progress * (3f - 2f * progress);
            pitchLab.SetSteadyWind(Vector3.Lerp(windShiftStart, windShiftTarget, eased));
            if (progress >= 1f) windShifting = false;
        }

        private float NextCrosswind()
        {
            if (windRandom == null) windRandom = new System.Random(1);
            return CrosswindFromUnit(windRandom.NextDouble());
        }

        public static float CrosswindFromUnit(double unit)
        {
            float wind = Mathf.Lerp(-2.4f, 2.4f, Mathf.Clamp01((float)unit));
            if (Mathf.Abs(wind) < 0.35f) wind = wind < 0f ? -0.35f : 0.35f;
            return wind;
        }

        public static PitchKind[] GeneratePitchRepertoire(int seed)
        {
            PitchKind[] catalog = (PitchKind[])PitchDefinition.Catalog.Clone();
            System.Random random = new System.Random(seed);
            for (int index = catalog.Length - 1; index > 0; index--)
            {
                int swap = random.Next(index + 1);
                PitchKind temporary = catalog[index];
                catalog[index] = catalog[swap];
                catalog[swap] = temporary;
            }
            PitchKind[] repertoire = new PitchKind[6];
            System.Array.Copy(catalog, repertoire, repertoire.Length);
            bool hasFastball = false;
            for (int index = 0; index < repertoire.Length; index++)
                hasFastball |= IsFastball(repertoire[index]);
            if (!hasFastball)
            {
                PitchKind[] fastballs =
                {
                    PitchKind.FourSeamFastball,
                    PitchKind.TwoSeamFastball,
                    PitchKind.Sinker,
                    PitchKind.Cutter
                };
                repertoire[repertoire.Length - 1] = fastballs[random.Next(fastballs.Length)];
            }
            return repertoire;
        }

        public static bool IsFastball(PitchKind kind)
        {
            return kind == PitchKind.FourSeamFastball
                || kind == PitchKind.TwoSeamFastball
                || kind == PitchKind.Sinker
                || kind == PitchKind.Cutter;
        }

        public static bool RepertoiresMatch(PitchKind[] first, PitchKind[] second)
        {
            if (first == null || second == null || first.Length != second.Length) return false;
            for (int index = 0; index < first.Length; index++)
                if (first[index] != second[index]) return false;
            return true;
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
            feedback.Publish(new GameFeedbackEvent(GameFeedbackCue.BaseArrival));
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
                feedback.Publish(new GameFeedbackEvent(GameFeedbackCue.Safe));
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
            using (BackyardHud.BeginFrame(out Vector2 canvas))
            {
                if (showOnboarding)
                {
                    DrawOnboarding(canvas);
                    return;
                }

                DrawScoreboard();
                DrawContextControls(canvas);
                if (Time.unscaledTime < bannerUntil) DrawResultBanner(canvas);
                if (showLabTelemetry)
                    BackyardHud.Pill(new Rect(canvas.x * 0.5f - 82f, 28f, 164f, 28f), "LAB VIEW · F2 HIDE", true);
                if (paused) DrawPauseOverlay(canvas);
                else if (rules.State.GameOver) DrawFinalOverlay(canvas);
            }
        }

        private void DrawScoreboard()
        {
            Rect panel = new Rect(28f, 28f, 554f, 112f);
            BackyardHud.SurfacePanel(panel, true);
            string half = rules.State.BattingSide == BattingSide.Visitors ? "TOP" : "BOTTOM";
            string inning = rules.State.Inning > BackyardGameRules.RegulationInnings
                ? $"EXTRA {rules.State.Inning}"
                : $"{half} {rules.State.Inning}";

            BackyardHud.Eyebrow(new Rect(48f, 40f, 250f, 18f), $"{inning}  ·  PA {rules.State.PlateAppearance}");
            BackyardHud.Compact(new Rect(48f, 65f, 62f, 28f), "YOU");
            BackyardHud.Display(new Rect(112f, 51f, 64f, 52f), rules.State.VisitorRuns.ToString());
            BackyardHud.Compact(new Rect(190f, 65f, 62f, 28f), "CPU");
            BackyardHud.Display(new Rect(254f, 51f, 64f, 52f), rules.State.HomeRuns.ToString());
            BackyardHud.Hairline(new Rect(334f, 45f, 1f, 78f));
            BackyardHud.Compact(new Rect(354f, 48f, 98f, 20f), "BALLS / STRIKES");
            BackyardHud.Title(new Rect(354f, 68f, 92f, 34f), $"{rules.State.Balls}–{rules.State.Strikes}");
            BackyardHud.Compact(new Rect(454f, 48f, 74f, 20f), "OUTS");
            BackyardHud.Title(new Rect(454f, 68f, 50f, 34f), rules.State.Outs.ToString());
            DrawBaseDiamond(new Vector2(519f, 91f));
        }

        private void DrawContextControls(Vector2 canvas)
        {
            if (showOnboarding || paused || rules.State.GameOver) return;
            bool playerBats = rules.State.BattingSide == BattingSide.Visitors;
            float y = canvas.y - 138f;
            Rect panel = new Rect(28f, y, 1420f, 110f);
            BackyardHud.SurfacePanel(panel);
            if (playerBats)
            {
                BackyardHud.Eyebrow(new Rect(48f, y + 13f, 152f, 18f), "You are batting");
                BackyardHud.Title(new Rect(48f, y + 32f, 190f, 34f), SwingLabel(battingLab.SelectedSwingType));
                BackyardHud.Pill(new Rect(250f, y + 18f, 112f, 38f), "1 Contact", battingLab.SelectedSwingType == SwingType.Contact);
                BackyardHud.Pill(new Rect(372f, y + 18f, 106f, 38f), "2 Power", battingLab.SelectedSwingType == SwingType.Power);
                BackyardHud.Pill(new Rect(488f, y + 18f, 96f, 38f), "3 Bunt", battingLab.SelectedSwingType == SwingType.Bunt);
                BackyardHud.Compact(new Rect(602f, y + 18f, 122f, 38f), "SPACE / F\nSWING", TextAnchor.MiddleRight);
                BackyardHud.Eyebrow(new Rect(760f, y + 13f, 240f, 18f), "CPU pitcher's repertoire");
                for (int slot = 0; cpuRepertoire != null && slot < cpuRepertoire.Length; slot++)
                {
                    Rect pitchRect = new Rect(170f + slot * 202f, y + 70f, 190f, 28f);
                    BackyardHud.Pill(pitchRect, PitchDefinition.For(cpuRepertoire[slot]).Name);
                }
            }
            else
            {
                BackyardHud.Eyebrow(new Rect(48f, y + 13f, 250f, 18f), "You are pitching · six-pitch repertoire");
                BackyardHud.Title(new Rect(48f, y + 34f, 270f, 34f), $"{pitchLab.CurrentRepertoireSlot} · {pitchLab.CurrentPitchName}");
                BackyardHud.Compact(new Rect(1020f, y + 13f, 112f, 22f), "PULSE POWER");
                float pulse = Mathf.InverseLerp(0.65f, 1.15f, pitchLab.CurrentPower);
                BackyardHud.Bar(new Rect(1020f, y + 39f, 94f, 10f), pulse, BackyardHud.Accent);
                BackyardHud.Compact(new Rect(1020f, y + 48f, 94f, 16f), $"{pitchLab.CurrentPower * 100f:0}%", TextAnchor.MiddleRight);
                BackyardHud.Compact(new Rect(1140f, y + 13f, 116f, 22f), "YARD WIND");
                BackyardHud.Metric(new Rect(1140f, y + 31f, 116f, 30f), pitchLab.SteadyWind.x.ToString("+0.0;-0.0;0.0"));
                BackyardHud.Compact(new Rect(1290f, y + 18f, 122f, 38f), "SPACE\nTHROW", TextAnchor.MiddleRight);
                for (int slot = 0; slot < pitchLab.RepertoireCount; slot++)
                {
                    Rect pitchRect = new Rect(340f + slot * 168f, y + 70f, 158f, 28f);
                    BackyardHud.Pill(pitchRect, $"{slot + 1} {pitchLab.RepertoireName(slot)}", pitchLab.CurrentRepertoireSlot == slot + 1);
                }
            }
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

        private void DrawResultBanner(Vector2 canvas)
        {
            float x = canvas.x - 628f;
            Rect panel = new Rect(x, 28f, 600f, 112f);
            BackyardHud.ResultPanel(panel, headline, detail);
        }

        private void DrawOnboarding(Vector2 canvas)
        {
            DrawScrim(canvas, 0.35f);
            float width = 720f;
            float height = 510f;
            float x = Mathf.Max(48f, canvas.x * 0.075f);
            float y = Mathf.Max(28f, canvas.y * 0.5f - height * 0.5f);
            Rect panel = new Rect(x, y, width, height);
            BackyardHud.SurfacePanel(panel, true);
            BackyardHud.Eyebrow(new Rect(x + 40f, y + 34f, 620f, 20f), "Plastic Ball Lab · Backyard quick game");
            BackyardHud.Display(new Rect(x + 40f, y + 67f, 640f, 104f), "THREE INNINGS.\nONE YARD.");
            BackyardHud.Label(new Rect(x + 42f, y + 190f, 620f, 55f), "You bat the top half and pitch the bottom. Ties go to extras; the home side can walk it off.");
            BackyardHud.Hairline(new Rect(x + 42f, y + 264f, 636f, 1f));
            BackyardHud.Eyebrow(new Rect(x + 42f, y + 284f, 160f, 20f), "At the plate");
            BackyardHud.Compact(new Rect(x + 42f, y + 307f, 620f, 24f), "WASD aim   ·   SPACE / F contact   ·   G power   ·   B bunt");
            BackyardHud.Eyebrow(new Rect(x + 42f, y + 349f, 160f, 20f), "On the mound");
            BackyardHud.Compact(new Rect(x + 42f, y + 372f, 620f, 24f), "MOUSE / WASD aim   ·   1–6 repertoire   ·   SPACE locks pulse + throws");
            if (BackyardHud.Button(new Rect(x + 42f, y + 426f, 310f, 48f), "PLAY BALL", true)) StartGame();
            BackyardHud.MutedLabel(new Rect(x + 374f, y + 436f, 286f, 24f), "ENTER / SPACE  ·  ESC pauses");
        }

        private void DrawPauseOverlay(Vector2 canvas)
        {
            DrawScrim(canvas, 0.58f);
            float x = canvas.x * 0.5f - 240f;
            float y = canvas.y * 0.5f - 250f;
            Rect panel = new Rect(x, y, 480f, 500f);
            BackyardHud.SurfacePanel(panel, true);
            BackyardHud.Eyebrow(new Rect(x + 36f, y + 30f, 400f, 20f), "The yard is waiting");
            BackyardHud.Display(new Rect(x + 36f, y + 58f, 400f, 58f), "PAUSED");
            BackyardHud.MutedLabel(new Rect(x + 36f, y + 125f, 400f, 42f), "Take a breath. The count and runners will be here when you return.");
            BackyardHud.Hairline(new Rect(x + 36f, y + 180f, 408f, 1f));
            if (pauseSettingRow == 0) BackyardHud.Eyebrow(new Rect(x + 36f, y + 205f, 100f, 24f), "MASTER");
            else BackyardHud.Compact(new Rect(x + 36f, y + 202f, 100f, 28f), "MASTER");
            float master = BackyardHud.LevelControl(new Rect(x + 142f, y + 200f, 302f, 30f), audioDirector.Settings.MasterVolume);
            if (!Mathf.Approximately(master, audioDirector.Settings.MasterVolume)) audioDirector.SetMaster(master);
            if (pauseSettingRow == 1) BackyardHud.Eyebrow(new Rect(x + 36f, y + 251f, 100f, 24f), "SFX");
            else BackyardHud.Compact(new Rect(x + 36f, y + 248f, 100f, 28f), "SFX");
            float sfx = BackyardHud.LevelControl(new Rect(x + 142f, y + 246f, 302f, 30f), audioDirector.Settings.SfxVolume);
            if (!Mathf.Approximately(sfx, audioDirector.Settings.SfxVolume)) audioDirector.SetSfx(sfx);
            BackyardHud.MutedLabel(new Rect(x + 36f, y + 286f, 408f, 24f), "↑ / ↓ select   ·   ← / → adjust");
            if (BackyardHud.Button(new Rect(x + 36f, y + 332f, 408f, 44f), "RESUME  [ESC / P]", true)) SetPaused(false);
            if (BackyardHud.Button(new Rect(x + 36f, y + 398f, 408f, 44f), "RESTART GAME", false)) RestartGame();
        }

        private void DrawFinalOverlay(Vector2 canvas)
        {
            DrawScrim(canvas, 0.58f);
            float x = canvas.x * 0.5f - 290f;
            float y = canvas.y * 0.5f - 195f;
            Rect panel = new Rect(x, y, 580f, 390f);
            BackyardHud.SurfacePanel(panel, true);
            BackyardHud.Eyebrow(new Rect(x + 42f, y + 34f, 490f, 20f), detail);
            BackyardHud.Display(new Rect(x + 42f, y + 66f, 490f, 58f), "FINAL");
            BackyardHud.Hairline(new Rect(x + 42f, y + 142f, 496f, 1f));
            BackyardHud.Compact(new Rect(x + 42f, y + 166f, 120f, 30f), "YOU");
            BackyardHud.Display(new Rect(x + 170f, y + 151f, 90f, 58f), rules.State.VisitorRuns.ToString());
            BackyardHud.Compact(new Rect(x + 306f, y + 166f, 120f, 30f), "CPU");
            BackyardHud.Display(new Rect(x + 434f, y + 151f, 90f, 58f), rules.State.HomeRuns.ToString());
            if (BackyardHud.Button(new Rect(x + 42f, y + 266f, 496f, 48f), "PLAY ANOTHER GAME", true)) RestartGame();
            BackyardHud.MutedLabel(new Rect(x + 42f, y + 330f, 496f, 24f), "Three innings down. The yard is ready for one more.");
        }

        private static void DrawScrim(Vector2 canvas, float alpha)
        {
            Color previous = GUI.color;
            GUI.color = new Color(0.025f, 0.03f, 0.026f, alpha);
            GUI.DrawTexture(new Rect(0f, 0f, canvas.x, canvas.y), Texture2D.whiteTexture);
            GUI.color = previous;
        }

        private static string SwingLabel(SwingType swingType)
        {
            switch (swingType)
            {
                case SwingType.Power: return "POWER SWING";
                case SwingType.Bunt: return "BUNT";
                default: return "CONTACT SWING";
            }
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

using PlasticBallLab.Physics;
using PlasticBallLab.PitchLab;
using PlasticBallLab.Presentation;
using UnityEngine;
using PlasticBallLab.Presentation.Audio;

namespace PlasticBallLab.BattingLab
{
    public enum SwingType
    {
        Contact,
        Power,
        Bunt
    }

    public readonly struct CompletedPitch
    {
        public CompletedPitch(bool swingAttempted, bool crossedStrikeZone, Vector2 platePosition)
        {
            SwingAttempted = swingAttempted;
            CrossedStrikeZone = crossedStrikeZone;
            PlatePosition = platePosition;
        }

        public bool SwingAttempted { get; }
        public bool CrossedStrikeZone { get; }
        public Vector2 PlatePosition { get; }
    }

    public sealed class BattingLabController : MonoBehaviour
    {
        private const float BatLength = 0.94f;
        private const float BatRadius = 0.055f;
        private const float BallRadius = 0.0365f;
        private const float ContactSwingDuration = 0.29f;
        private const float PowerSwingDuration = 0.33f;
        private const float BuntDuration = 0.42f;
        private static readonly Vector3 LoadedBatPivot = new Vector3(1.16f, 1.39f, 0.5f);
        private static readonly Vector3 ContactBatPivot = new Vector3(0.58f, 0.91f, 0.12f);

        private PitchLabController pitchLab;
        private Camera labCamera;
        private Transform batVisual;
        private Transform batTargetReticle;
        private PrototypeBatterRig batterRig;
        private GameObject trackedBall;
        private Vector3 previousBallPosition;
        private Vector3 previousBatBase;
        private Vector3 previousBatTip;
        private Vector3 currentBatBase;
        private Vector3 currentBatTip;
        private bool swinging;
        private bool contacted;
        private bool pitchComplete;
        private float swingProgress;
        private string timingFeedback = "READY";
        private string contactFeedback = "TIME THE PITCH";
        private BattingContactResult lastResult;
        private bool hasResult;
        private Vector2 batAimOffset;
        private Vector2 committedAimOffset;
        private bool leftHanded;
        private SwingType currentSwingType = SwingType.Contact;
        private SwingType selectedSwingType = SwingType.Contact;
        private Vector3 previousMousePosition;
        private BattingLabCameraController cameraController;
        private float contactFlashAlpha;
        private bool missResolved;
        private float missFinishHold;
        private bool recoveringSwing;
        private float swingRecoveryProgress;
        private bool swingAttemptedThisPitch;
        private BackyardAudioDirector audioDirector;

        public event System.Action<SwingType> SwingStarted;
        public event System.Action<BattingContactResult> ContactResolved;
        public event System.Action<CompletedPitch> PitchCompleted;
        public event System.Action ContactPresentationCompleted;

        public event System.Action AtBatReset;
        public bool PlayerInputEnabled { get; set; } = true;
        public bool InputBlocked { get; set; }
        public bool ManualResetEnabled { get; set; } = true;
        public bool HudVisible { get; set; } = true;
        public SwingType SelectedSwingType => selectedSwingType;

        public void Initialize(PitchLabController controller)
        {
            pitchLab = controller;
            labCamera = FindAnyObjectByType<Camera>();
            cameraController = FindAnyObjectByType<BattingLabCameraController>();
            if (cameraController != null) cameraController.HitFollowCompleted += OnHitFollowCompleted;
            previousMousePosition = Input.mousePosition;
            pitchLab.PitchThrown += TrackPitch;
            CreateBat();
            ResetSwing();
        }

        private void OnDestroy()
        {
            if (pitchLab != null) pitchLab.PitchThrown -= TrackPitch;
            if (cameraController != null) cameraController.HitFollowCompleted -= OnHitFollowCompleted;
        }

        private void Update()
        {
            contactFlashAlpha = Mathf.MoveTowards(contactFlashAlpha, 0f, Time.unscaledDeltaTime * 0.85f);
            if (swinging && recoveringSwing)
            {
                AdvanceSwingRecovery();
            }
            else if (swinging && !contacted && !missResolved)
            {
                AdvanceActiveSwing();
            }
            else if (swinging && contacted)
            {
                AdvancePostContactSwing();
            }
            else if (swinging && missResolved && currentSwingType != SwingType.Bunt)
            {
                AdvanceMissFinish();
            }
            if (!InputBlocked && PlayerInputEnabled && !swinging)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) selectedSwingType = SwingType.Contact;
                if (Input.GetKeyDown(KeyCode.Alpha2)) selectedSwingType = SwingType.Power;
                if (Input.GetKeyDown(KeyCode.Alpha3)) selectedSwingType = SwingType.Bunt;

                bool mouseOverHud = Input.mousePosition.x >= Screen.width - 355f
                    && Input.mousePosition.y >= Screen.height - 346f;
                if (audioDirector == null) audioDirector = FindAnyObjectByType<BackyardAudioDirector>();
                mouseOverHud |= audioDirector != null && audioDirector.PointerOverTelemetry();
                if (Input.GetKeyDown(KeyCode.Space)
                    || Input.GetKeyDown(KeyCode.F)
                    || (Input.GetMouseButtonDown(0) && !mouseOverHud))
                    Swing(selectedSwingType);
                else if (Input.GetKeyDown(KeyCode.G) || Input.GetMouseButtonDown(1))
                    Swing(SwingType.Power);
                else if (Input.GetKeyDown(KeyCode.B))
                    Swing(SwingType.Bunt);
            }

            if (!InputBlocked && PlayerInputEnabled)
            {
                if (!swinging)
                {
                    HandleBatAimInput();
                    HandleMouseAimInput();
                    if (Input.GetKeyDown(KeyCode.H)) leftHanded = !leftHanded;
                    UpdateBatPose();
                }
            }

            if (!InputBlocked && ManualResetEnabled && Input.GetKeyDown(KeyCode.Return))
            {
                ResetAtBat();
            }
        }

        private void FixedUpdate()
        {
            if (trackedBall != null && !contacted && !pitchComplete)
            {
                Rigidbody body = trackedBall.GetComponent<Rigidbody>();
                Vector3 currentBallPosition = body.position;
                if (swinging && !recoveringSwing && BattingContactSolver.TryFindSweptContact(
                        previousBallPosition,
                        currentBallPosition,
                        previousBatBase,
                        previousBatTip,
                        currentBatBase,
                        currentBatTip,
                        BallRadius + BatRadius + CurrentContactAssist(),
                        out SweptContact contact,
                        CurrentPitchDepthScale()))
                {
                    ResolveContact(body, contact);
                }
                if (!contacted && body.position.z > 0.85f)
                {
                    CatchPassedPitch(body, previousBallPosition, currentBallPosition);
                }
                previousBallPosition = body.position;
            }

            previousBatBase = currentBatBase;
            previousBatTip = currentBatTip;

            if (swinging && !recoveringSwing && !contacted && swingProgress >= 1f)
            {
                if (!missResolved)
                {
                    missResolved = true;
                    ResolveMiss();
                }

                if (currentSwingType == SwingType.Bunt)
                {
                    recoveringSwing = true;
                    swingRecoveryProgress = 0f;
                }
            }
        }

        private void AdvanceActiveSwing()
        {
            swingProgress = Mathf.Min(1f, swingProgress + Time.unscaledDeltaTime / CurrentSwingDuration());
            UpdateBatPose();
        }

        private void AdvanceMissFinish()
        {
            missFinishHold -= Time.unscaledDeltaTime;
            UpdateBatPose();
            if (missFinishHold <= 0f)
            {
                recoveringSwing = true;
                swingRecoveryProgress = 0f;
            }
        }

        private void AdvanceSwingRecovery()
        {
            swingRecoveryProgress = Mathf.Min(1f, swingRecoveryProgress + Time.unscaledDeltaTime / 0.34f);
            swingProgress = 1f - Mathf.SmoothStep(0f, 1f, swingRecoveryProgress);
            UpdateBatPose();
            if (swingRecoveryProgress >= 1f)
            {
                recoveringSwing = false;
                swinging = false;
                swingProgress = 0f;
                UpdateBatPose();
            }
        }

        private void AdvancePostContactSwing()
        {
            if (swingProgress < 1f)
            {
                swingProgress = Mathf.Min(1f, swingProgress + Time.unscaledDeltaTime / CurrentSwingDuration());
            }
            // Hold the completed finish until reset or the next tracked pitch.
            // Contact ends the at-bat, so snapping back to idle only makes the hit
            // read like a rigid pinball flipper.
            UpdateBatPose();
        }

        private void CreateBat()
        {
            GameObject bat = new GameObject("Sun-Faded Plastic Bat");
            batVisual = bat.transform;
            Material barrelMaterial = PrototypeMaterial.Create(new Color(0.95f, 0.55f, 0.09f), 0.28f);
            Material gripMaterial = PrototypeMaterial.Create(new Color(0.16f, 0.19f, 0.18f), 0.32f);
            CreateBatPart("Bat Barrel", PrimitiveType.Cylinder, batVisual, new Vector3(0f, 0.2f, 0f), new Vector3(0.07f, 0.27f, 0.07f), barrelMaterial);
            CreateBatPart("Bat Handle", PrimitiveType.Cylinder, batVisual, new Vector3(0f, -0.28f, 0f), new Vector3(0.035f, 0.21f, 0.035f), gripMaterial);
            CreateBatPart("Bat Knob", PrimitiveType.Sphere, batVisual, new Vector3(0f, -0.485f, 0f), new Vector3(0.065f, 0.045f, 0.065f), barrelMaterial);
            CreateBatPart("Barrel Cap", PrimitiveType.Sphere, batVisual, new Vector3(0f, 0.475f, 0f), new Vector3(0.071f, 0.055f, 0.071f), barrelMaterial);
            batterRig = new PrototypeBatterRig();

            GameObject target = new GameObject("Bat Aim Target");
            batTargetReticle = target.transform;
            CreateTargetPiece(target.transform, Vector3.zero, new Vector3(0.2f, 0.018f, 0.018f));
            CreateTargetPiece(target.transform, Vector3.zero, new Vector3(0.018f, 0.2f, 0.018f));
        }

        private static void CreateBatPart(string name, PrimitiveType primitive, Transform parent, Vector3 localPosition, Vector3 localScale, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = localScale;
            part.GetComponent<Collider>().enabled = false;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static void CreateTargetPiece(Transform parent, Vector3 localPosition, Vector3 scale)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "Bat Target Piece";
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = localPosition;
            piece.transform.localScale = scale;
            piece.GetComponent<Collider>().enabled = false;
            piece.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.Create(new Color(1f, 0.32f, 0.18f));
        }

        public void Swing()
        {
            Swing(SwingType.Contact);
        }

        public void Swing(SwingType swingType)
        {
            if (swinging || InputBlocked) return;

            currentSwingType = swingType;
            committedAimOffset = batAimOffset;
            swinging = true;
            contacted = false;
            swingProgress = 0f;
            missResolved = false;
            missFinishHold = 0.24f;
            recoveringSwing = false;
            swingRecoveryProgress = 0f;
            hasResult = false;
            timingFeedback = $"{FormatSwingType(swingType)} SWING";
            contactFeedback = "...";
            if (trackedBall != null) swingAttemptedThisPitch = true;
            SwingStarted?.Invoke(swingType);
        }

        public void SetComputerAim(Vector2 aim)
        {
            batAimOffset = new Vector2(
                Mathf.Clamp(aim.x, -0.48f, 0.48f),
                Mathf.Clamp(aim.y, -0.5f, 0.5f));
            if (!swinging) UpdateBatPose();
        }

        public void SetBatterVisible(bool visible)
        {
            batterRig?.SetVisible(visible);
            if (batVisual != null) batVisual.gameObject.SetActive(visible);
        }

        public void SecureTrackedBattedBall()
        {
            if (trackedBall == null || !contacted) return;

            Rigidbody body = trackedBall.GetComponent<Rigidbody>();
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.isKinematic = true;
            }

            TrailRenderer trail = trackedBall.GetComponent<TrailRenderer>();
            if (trail != null)
            {
                trail.Clear();
                trail.enabled = false;
            }

            foreach (Renderer ballRenderer in trackedBall.GetComponentsInChildren<Renderer>())
                ballRenderer.enabled = false;

            if (cameraController == null) cameraController = FindAnyObjectByType<BattingLabCameraController>();
            cameraController?.CancelHitFollow();
        }

        private void HandleBatAimInput()
        {
            Vector2 input = new Vector2(
                (Input.GetKey(KeyCode.A) ? 1f : 0f) - (Input.GetKey(KeyCode.D) ? 1f : 0f),
                (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));
            batAimOffset += input * (0.72f * Time.unscaledDeltaTime);
            batAimOffset.x = Mathf.Clamp(batAimOffset.x, -0.48f, 0.48f);
            batAimOffset.y = Mathf.Clamp(batAimOffset.y, -0.5f, 0.5f);
        }

        private void HandleMouseAimInput()
        {
            Vector3 mousePosition = Input.mousePosition;
            bool moved = (mousePosition - previousMousePosition).sqrMagnitude > 0.25f;
            previousMousePosition = mousePosition;
            if (!moved || labCamera == null) return;

            Ray ray = labCamera.ScreenPointToRay(mousePosition);
            Plane platePlane = new Plane(Vector3.forward, new Vector3(0f, 0f, 0.12f));
            if (!platePlane.Raycast(ray, out float distance)) return;

            Vector3 target = ray.GetPoint(distance);
            if (Mathf.Abs(target.x) > 0.65f || target.y < 0.42f || target.y > 1.68f) return;

            float contactYaw = leftHanded ? 0f : -180f;
            Vector3 contactDirection = Quaternion.AngleAxis(contactYaw, Vector3.up)
                * (Quaternion.AngleAxis(11f, Vector3.forward) * Vector3.right);
            Vector3 zeroAimPivot = ContactBatPivot;
            if (leftHanded) zeroAimPivot.x *= -1f;
            Vector3 zeroAimTarget = zeroAimPivot + contactDirection.normalized * (BatLength * 0.72f);
            batAimOffset = new Vector2(
                Mathf.Clamp(target.x - zeroAimTarget.x, -0.48f, 0.48f),
                Mathf.Clamp(target.y - zeroAimTarget.y, -0.5f, 0.5f));
        }

        private void UpdateBatPose()
        {
            const float contactPhase = 0.56f;
            float yaw;
            if (!swinging)
            {
                yaw = leftHanded ? -125f : -55f;
            }
            else if (currentSwingType == SwingType.Bunt)
            {
                float buntProgress = Mathf.Clamp01(swingProgress / 0.32f);
                yaw = leftHanded
                    ? Mathf.SmoothStep(-125f, 0f, buntProgress)
                    : Mathf.SmoothStep(-55f, -180f, buntProgress);
            }
            else
            {
                float startYaw = leftHanded
                    ? (currentSwingType == SwingType.Power ? -138f : -125f)
                    : (currentSwingType == SwingType.Power ? -42f : -55f);
                float finishYaw = leftHanded
                    ? (currentSwingType == SwingType.Power ? 96f : 88f)
                    : (currentSwingType == SwingType.Power ? -276f : -267f);
                // Keep one continuous angular curve through the nominal contact
                // phase. Two separate eased curves visibly stopped and restarted
                // there whenever the bat missed the ball.
                yaw = Mathf.SmoothStep(startYaw, finishYaw, swingProgress);
            }
            float contactLoft = currentSwingType == SwingType.Bunt ? 2f : currentSwingType == SwingType.Power ? 12f : 8f;
            float finishLoft = currentSwingType == SwingType.Power ? 34f : 25f;
            float loft;
            if (!swinging) loft = 52f;
            else if (currentSwingType == SwingType.Bunt) loft = Mathf.Lerp(5f, 2f, Mathf.Clamp01(swingProgress / 0.32f));
            else if (swingProgress < 0.2f) loft = Mathf.Lerp(52f, contactLoft, Mathf.SmoothStep(0f, 1f, swingProgress / 0.2f));
            else if (swingProgress <= contactPhase) loft = contactLoft;
            else loft = Mathf.SmoothStep(contactLoft, finishLoft, (swingProgress - contactPhase) / (1f - contactPhase));
            Vector3 direction = Quaternion.AngleAxis(yaw, Vector3.up)
                * (Quaternion.AngleAxis(loft, Vector3.forward) * Vector3.right);

            Vector3 loadPivot = LoadedBatPivot;
            Vector3 contactPivot = ContactBatPivot;
            if (leftHanded)
            {
                loadPivot.x *= -1f;
                contactPivot.x *= -1f;
            }
            contactPivot += new Vector3(committedAimOffset.x, committedAimOffset.y, 0f);
            float alignment = swinging ? Mathf.Clamp01(swingProgress / contactPhase) : 0f;
            Vector3 aimedPivot = Vector3.Lerp(loadPivot, contactPivot, alignment);
            if (swinging && swingProgress > contactPhase && currentSwingType != SwingType.Bunt)
            {
                Vector3 followPivot = new Vector3(
                    (currentSwingType == SwingType.Power ? 0.96f : 0.88f) * (leftHanded ? -1f : 1f),
                    currentSwingType == SwingType.Power ? 1.38f : 1.27f,
                    currentSwingType == SwingType.Power ? 0.68f : 0.57f);
                float followProgress = (swingProgress - contactPhase) / (1f - contactPhase);
                aimedPivot = Vector3.Lerp(contactPivot, followPivot, followProgress);
            }
            currentBatBase = aimedPivot;
            currentBatTip = aimedPivot + direction.normalized * BatLength;
            if (batVisual != null)
            {
                batVisual.position = (currentBatBase + currentBatTip) * 0.5f;
                batVisual.rotation = Quaternion.FromToRotation(Vector3.up, direction);
            }
            batterRig?.UpdatePose(leftHanded, currentBatBase, swingProgress, swinging);

            if (batTargetReticle != null)
            {
                float contactYaw = leftHanded ? 0f : -180f;
                Vector3 contactDirection = Quaternion.AngleAxis(contactYaw, Vector3.up)
                    * (Quaternion.AngleAxis(11f, Vector3.forward) * Vector3.right);
                Vector3 targetPivot = ContactBatPivot;
                if (leftHanded) targetPivot.x *= -1f;
                targetPivot += new Vector3(batAimOffset.x, batAimOffset.y, 0f);
                batTargetReticle.position = targetPivot + contactDirection.normalized * (BatLength * 0.72f);
                batTargetReticle.gameObject.SetActive(PlayerInputEnabled);
            }
        }

        private void ResolveContact(Rigidbody body, SweptContact contact)
        {
            contacted = true;
            Vector3 previousContactPoint = Vector3.Lerp(previousBatBase, previousBatTip, contact.BatSegmentTime);
            Vector3 currentContactPoint = Vector3.Lerp(currentBatBase, currentBatTip, contact.BatSegmentTime);
            Vector3 batVelocity = (currentContactPoint - previousContactPoint) / Time.fixedDeltaTime;
            lastResult = BattingContactSolver.CalculateHit(
                body.linearVelocity,
                batVelocity,
                contact.BallCenter,
                contact.BatPoint,
                contact.BatSegmentTime,
                swingProgress,
                CurrentExitSpeedMultiplier(),
                currentSwingType == SwingType.Bunt ? -10f : currentSwingType == SwingType.Power ? 2.5f : 0f,
                leftHanded ? -1f : 1f);
            hasResult = true;
            timingFeedback = FormatTiming(lastResult.Timing);
            contactFeedback = FormatQuality(lastResult.Quality);

            body.position = contact.BallCenter;
            body.linearVelocity = lastResult.ExitVelocity;
            body.angularVelocity = lastResult.AngularVelocity;
            AerodynamicBall aerodynamicBall = body.GetComponent<AerodynamicBall>();
            if (aerodynamicBall != null) aerodynamicBall.ConfigureForBattedBall();

            TrailRenderer trail = body.GetComponent<TrailRenderer>();
            if (trail != null)
            {
                trail.time = 4.5f;
                trail.startWidth = lastResult.Excellent ? 0.065f : 0.048f;
                trail.endWidth = 0.006f;
                trail.startColor = lastResult.Excellent
                    ? new Color(1f, 0.72f, 0.2f, 0.94f)
                    : new Color(1f, 0.88f, 0.55f, 0.76f);
                trail.endColor = new Color(1f, 0.45f, 0.12f, 0.03f);
            }

            contactFlashAlpha = lastResult.Excellent ? 0.18f : 0.1f;
            if (cameraController == null) cameraController = FindAnyObjectByType<BattingLabCameraController>();
            cameraController?.PlayContactImpact(trackedBall.transform, lastResult.Excellent);
            ContactResolved?.Invoke(lastResult);
        }

        private void ResolveMiss()
        {
            if (trackedBall == null)
            {
                timingFeedback = "NO PITCH";
            }
            else
            {
                float ballZ = trackedBall.transform.position.z;
                timingFeedback = ballZ < -0.25f ? "EARLY" : ballZ > 0.3f ? "LATE" : "ON TIME";
            }
            contactFeedback = "WHIFF";
        }

        private void CatchPassedPitch(Rigidbody body, Vector3 previousPosition, Vector3 currentPosition)
        {
            pitchComplete = true;
            const float plateZ = 0.15f;
            float denominator = currentPosition.z - previousPosition.z;
            float crossingTime = Mathf.Abs(denominator) > 0.0001f
                ? Mathf.Clamp01((plateZ - previousPosition.z) / denominator)
                : 1f;
            Vector3 crossing = Vector3.Lerp(previousPosition, currentPosition, crossingTime);
            bool crossedStrikeZone = Mathf.Abs(crossing.x) <= 0.43f
                && crossing.y >= 0.6f
                && crossing.y <= 1.5f;
            body.isKinematic = true;
            foreach (Renderer ballRenderer in trackedBall.GetComponentsInChildren<Renderer>())
            {
                ballRenderer.enabled = false;
            }

            if (!swinging)
            {
                timingFeedback = "NO SWING";
                contactFeedback = "TAKE";
            }
            PitchCompleted?.Invoke(new CompletedPitch(
                swingAttemptedThisPitch,
                crossedStrikeZone,
                new Vector2(crossing.x, crossing.y)));
        }

        private void TrackPitch(GameObject ball)
        {
            trackedBall = ball;
            previousBallPosition = ball.transform.position;
            ResetSwing();
            swingAttemptedThisPitch = false;
            contactFeedback = "TRACKING PITCH";
        }

        public void ResetAtBat()
        {
            if (cameraController == null) cameraController = FindAnyObjectByType<BattingLabCameraController>();
            cameraController?.CancelHitFollow(true);
            pitchLab.ResetActivePitch();
            trackedBall = null;
            ResetSwing();
            AtBatReset?.Invoke();
        }

        private void OnHitFollowCompleted()
        {
            if (contacted) ContactPresentationCompleted?.Invoke();
        }

        private void ResetSwing()
        {
            swinging = false;
            contacted = false;
            pitchComplete = false;
            swingProgress = 0f;
            missResolved = false;
            missFinishHold = 0f;
            recoveringSwing = false;
            swingRecoveryProgress = 0f;
            hasResult = false;
            timingFeedback = "READY";
            contactFeedback = "THROW A PITCH";
            swingAttemptedThisPitch = false;
            UpdateBatPose();
            previousBatBase = currentBatBase;
            previousBatTip = currentBatTip;
        }

        private void OnGUI()
        {
            if (!HudVisible) return;
            if (contactFlashAlpha > 0f)
            {
                Color previous = GUI.color;
                GUI.color = new Color(1f, 0.72f, 0.3f, contactFlashAlpha);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
                GUI.color = previous;
            }

            using (BackyardHud.BeginFrame(out Vector2 canvas))
            {
                float panelX = canvas.x - 506f;
                Rect panel = new Rect(panelX, 130f, 478f, 252f);
                BackyardHud.Panel(panel, "F2 · Batting lab telemetry", "CONTACT READOUT");
                BackyardHud.MutedLabel(new Rect(panelX + 22f, 186f, 430f, 22f),
                    PlayerInputEnabled
                        ? $"AIM  X {batAimOffset.x:+0.00;-0.00;0.00}  Y {batAimOffset.y:+0.00;-0.00;0.00}  ·  {(leftHanded ? "LEFT" : "RIGHT")}-HANDED"
                        : "CPU OWNS SWING + AIM");
                BackyardHud.Hairline(new Rect(panelX + 22f, 218f, 434f, 1f));
                BackyardHud.Compact(new Rect(panelX + 22f, 230f, 94f, 24f), "TIMING");
                BackyardHud.Metric(new Rect(panelX + 120f, 225f, 320f, 32f), timingFeedback);
                BackyardHud.Compact(new Rect(panelX + 22f, 266f, 94f, 24f), "CONTACT");
                BackyardHud.Metric(new Rect(panelX + 120f, 261f, 320f, 32f), contactFeedback);
                if (hasResult)
                {
                    BackyardHud.Label(new Rect(panelX + 22f, 306f, 205f, 28f), $"EXIT  {lastResult.ExitVelocityMph:0.0} MPH");
                    BackyardHud.Label(new Rect(panelX + 240f, 306f, 210f, 28f), $"LAUNCH  {lastResult.LaunchAngle:+0.0;-0.0;0.0}°");
                    if (lastResult.Excellent)
                        BackyardHud.Eyebrow(new Rect(panelX + 22f, 344f, 390f, 22f), "Barreled · watch it fly");
                }

                if (ManualResetEnabled
                    && BackyardHud.Button(new Rect(panelX + 278f, 338f, 178f, 30f), "RESET  [ENTER]", false))
                    ResetAtBat();
            }
        }

        private static string FormatTiming(SwingTiming timing)
        {
            switch (timing)
            {
                case SwingTiming.Early: return "EARLY";
                case SwingTiming.Late: return "LATE";
                default: return "PERFECT";
            }
        }

        private static string FormatQuality(ContactQuality quality)
        {
            switch (quality)
            {
                case ContactQuality.LineDrive: return "LINE DRIVE";
                case ContactQuality.DeepFly: return "DEEP FLY";
                case ContactQuality.Topped: return "TOPPED";
                case ContactQuality.Under: return "UNDER";
                default: return "FOUL";
            }
        }

        private float CurrentSwingDuration()
        {
            switch (currentSwingType)
            {
                // Power still has a readable load, but its impact arrives only
                // slightly after contact. The old 0.40 second cycle delayed the
                // nominal contact point by roughly 60 ms, which made the input
                // feel disconnected from the same pitch cadence.
                case SwingType.Power: return PowerSwingDuration;
                case SwingType.Bunt: return BuntDuration;
                default: return ContactSwingDuration;
            }
        }

        private float CurrentContactAssist()
        {
            return ContactAssistFor(currentSwingType);
        }

        public static float ContactAssistFor(SwingType swingType)
        {
            switch (swingType)
            {
                // Swept collision remains deterministic, but the playable
                // volume needs to match the readable target marker and the
                // command variance of a three-inning game, not lab precision.
                case SwingType.Power: return 0.145f;
                case SwingType.Bunt: return 0.105f;
                default: return 0.125f;
            }
        }

        private float CurrentPitchDepthScale()
        {
            switch (currentSwingType)
            {
                case SwingType.Power: return 0.3f;
                case SwingType.Bunt: return 0.24f;
                default: return 0.27f;
            }
        }

        private float CurrentExitSpeedMultiplier()
        {
            switch (currentSwingType)
            {
                case SwingType.Power: return 1.52f;
                case SwingType.Bunt: return 0.42f;
                default: return 0.88f;
            }
        }

        private static string FormatSwingType(SwingType swingType)
        {
            switch (swingType)
            {
                case SwingType.Power: return "POWER";
                case SwingType.Bunt: return "BUNT";
                default: return "CONTACT";
            }
        }

        private void DrawSwingTypeButtons(float panelX)
        {
            SwingType[] types = { SwingType.Contact, SwingType.Power, SwingType.Bunt };
            for (int index = 0; index < types.Length; index++)
            {
                SwingType type = types[index];
                if (BackyardHud.Button(
                    new Rect(panelX + 22f + index * 137f, 134f, 126f, 30f),
                    $"{index + 1}  {FormatSwingType(type)}",
                    selectedSwingType == type,
                    PlayerInputEnabled && selectedSwingType != type))
                    selectedSwingType = type;
            }
        }
    }
}

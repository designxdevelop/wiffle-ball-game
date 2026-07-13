using System.Collections;
using BackyardWiffle.Physics;
using BackyardWiffle.PitchLab;
using BackyardWiffle.Presentation;
using UnityEngine;

namespace BackyardWiffle.BattingLab
{
    public enum SwingType
    {
        Contact,
        Power,
        Bunt
    }

    public sealed class BattingLabController : MonoBehaviour
    {
        private const float BatLength = 0.94f;
        private const float BatRadius = 0.055f;
        private const float BallRadius = 0.0365f;
        private static readonly Vector3 LoadedBatPivot = new Vector3(0.76f, 1.36f, 0.34f);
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
        private Coroutine excellentContactRoutine;
        private Vector2 batAimOffset;
        private Vector2 committedAimOffset;
        private bool leftHanded;
        private SwingType currentSwingType = SwingType.Contact;
        private SwingType selectedSwingType = SwingType.Contact;
        private Vector3 previousMousePosition;

        public event System.Action AtBatReset;
        public bool PlayerInputEnabled { get; set; } = true;

        public void Initialize(PitchLabController controller)
        {
            pitchLab = controller;
            labCamera = FindAnyObjectByType<Camera>();
            previousMousePosition = Input.mousePosition;
            pitchLab.PitchThrown += TrackPitch;
            CreateBat();
            ResetSwing();
        }

        private void OnDestroy()
        {
            if (pitchLab != null) pitchLab.PitchThrown -= TrackPitch;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            if (PlayerInputEnabled && !swinging)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1)) selectedSwingType = SwingType.Contact;
                if (Input.GetKeyDown(KeyCode.Alpha2)) selectedSwingType = SwingType.Power;
                if (Input.GetKeyDown(KeyCode.Alpha3)) selectedSwingType = SwingType.Bunt;

                bool mouseOverHud = Input.mousePosition.x >= Screen.width - 355f
                    && Input.mousePosition.y >= Screen.height - 346f;
                if (Input.GetKeyDown(KeyCode.Space)
                    || Input.GetKeyDown(KeyCode.F)
                    || (Input.GetMouseButtonDown(0) && !mouseOverHud))
                    Swing(selectedSwingType);
                else if (Input.GetKeyDown(KeyCode.G) || Input.GetMouseButtonDown(1))
                    Swing(SwingType.Power);
                else if (Input.GetKeyDown(KeyCode.B))
                    Swing(SwingType.Bunt);
            }

            if (PlayerInputEnabled)
            {
                HandleBatAimInput();
                HandleMouseAimInput();
                if (Input.GetKeyDown(KeyCode.H)) leftHanded = !leftHanded;
            }

            if (Input.GetKeyDown(KeyCode.Return))
            {
                ResetAtBat();
            }
        }

        private void FixedUpdate()
        {
            previousBatBase = currentBatBase;
            previousBatTip = currentBatTip;

            if (swinging)
            {
                swingProgress = Mathf.Min(1f, swingProgress + Time.fixedDeltaTime / CurrentSwingDuration());
            }
            UpdateBatPose();

            if (trackedBall != null && !contacted && !pitchComplete)
            {
                Rigidbody body = trackedBall.GetComponent<Rigidbody>();
                Vector3 currentBallPosition = body.position;
                if (swinging && BattingContactSolver.TryFindSweptContact(
                        previousBallPosition,
                        currentBallPosition,
                        previousBatBase,
                        previousBatTip,
                        currentBatBase,
                        currentBatTip,
                        BallRadius + BatRadius + CurrentContactAssist(),
                        out SweptContact contact))
                {
                    ResolveContact(body, contact);
                }
                previousBallPosition = body.position;

                if (!contacted && body.position.z > 0.85f)
                {
                    CatchPassedPitch(body);
                }
            }

            if (swinging && swingProgress >= 1f)
            {
                swinging = false;
                if (!contacted) ResolveMiss();
            }
        }

        private void CreateBat()
        {
            GameObject bat = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bat.name = "Prototype Bat";
            bat.GetComponent<Collider>().enabled = false;
            bat.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.Create(new Color(0.95f, 0.62f, 0.16f));
            bat.transform.localScale = new Vector3(BatRadius, BatLength * 0.5f, BatRadius);
            batVisual = bat.transform;
            batterRig = new PrototypeBatterRig();

            GameObject target = new GameObject("Bat Aim Target");
            batTargetReticle = target.transform;
            CreateTargetPiece(target.transform, Vector3.zero, new Vector3(0.2f, 0.018f, 0.018f));
            CreateTargetPiece(target.transform, Vector3.zero, new Vector3(0.018f, 0.2f, 0.018f));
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
            if (swinging) return;

            currentSwingType = swingType;
            committedAimOffset = batAimOffset;
            swinging = true;
            contacted = false;
            swingProgress = 0f;
            hasResult = false;
            timingFeedback = $"{FormatSwingType(swingType)} SWING";
            contactFeedback = "...";
        }

        public void SetComputerAim(Vector2 aim)
        {
            batAimOffset = new Vector2(
                Mathf.Clamp(aim.x, -0.48f, 0.48f),
                Mathf.Clamp(aim.y, -0.5f, 0.5f));
            if (!swinging) UpdateBatPose();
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
            else if (swingProgress <= 0.56f)
            {
                yaw = leftHanded
                    ? Mathf.SmoothStep(-125f, 0f, swingProgress / 0.56f)
                    : Mathf.SmoothStep(-55f, -180f, swingProgress / 0.56f);
            }
            else
            {
                yaw = leftHanded
                    ? Mathf.SmoothStep(0f, 55f, (swingProgress - 0.56f) / 0.44f)
                    : Mathf.SmoothStep(-180f, -235f, (swingProgress - 0.56f) / 0.44f);
            }
            float loft = currentSwingType == SwingType.Bunt
                ? Mathf.Lerp(5f, 2f, Mathf.Clamp01(swingProgress / 0.32f))
                : Mathf.Lerp(5f, 11f, Mathf.Sin(swingProgress * Mathf.PI));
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
            float alignment = swinging ? Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(swingProgress / 0.48f)) : 0f;
            Vector3 aimedPivot = Vector3.Lerp(loadPivot, contactPivot, alignment);
            currentBatBase = aimedPivot;
            currentBatTip = aimedPivot + direction.normalized * BatLength;
            if (batVisual != null)
            {
                batVisual.position = (currentBatBase + currentBatTip) * 0.5f;
                batVisual.rotation = Quaternion.FromToRotation(Vector3.up, direction);
            }
            batterRig?.UpdatePose(leftHanded, currentBatBase);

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
                currentSwingType == SwingType.Bunt ? -10f : currentSwingType == SwingType.Power ? 5f : 0f);
            hasResult = true;
            timingFeedback = FormatTiming(lastResult.Timing);
            contactFeedback = FormatQuality(lastResult.Quality);

            body.position = contact.BallCenter;
            body.linearVelocity = lastResult.ExitVelocity;
            body.angularVelocity = Vector3.Cross(Vector3.up, lastResult.ExitVelocity.normalized) * 75f;
            AerodynamicBall aerodynamicBall = body.GetComponent<AerodynamicBall>();
            if (aerodynamicBall != null) aerodynamicBall.ConfigureForBattedBall();

            if (lastResult.Excellent)
            {
                if (excellentContactRoutine != null) StopCoroutine(excellentContactRoutine);
                excellentContactRoutine = StartCoroutine(ExcellentContactBeat());
            }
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

        private void CatchPassedPitch(Rigidbody body)
        {
            pitchComplete = true;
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
        }

        private IEnumerator ExcellentContactBeat()
        {
            Time.timeScale = 0.06f;
            yield return new WaitForSecondsRealtime(0.1f);
            Time.timeScale = 0.32f;
            yield return new WaitForSecondsRealtime(0.42f);
            Time.timeScale = 1f;
            excellentContactRoutine = null;
        }

        private void TrackPitch(GameObject ball)
        {
            CancelExcellentContactBeat();
            trackedBall = ball;
            previousBallPosition = ball.transform.position;
            ResetSwing();
            contactFeedback = "TRACKING PITCH";
        }

        public void ResetAtBat()
        {
            CancelExcellentContactBeat();
            pitchLab.ResetActivePitch();
            trackedBall = null;
            ResetSwing();
            AtBatReset?.Invoke();
        }

        private void CancelExcellentContactBeat()
        {
            if (excellentContactRoutine != null)
            {
                StopCoroutine(excellentContactRoutine);
                excellentContactRoutine = null;
            }
            Time.timeScale = 1f;
        }

        private void ResetSwing()
        {
            swinging = false;
            contacted = false;
            pitchComplete = false;
            swingProgress = 0f;
            hasResult = false;
            timingFeedback = "READY";
            contactFeedback = "THROW A PITCH";
            UpdateBatPose();
            previousBatBase = currentBatBase;
            previousBatTip = currentBatTip;
        }

        private void OnGUI()
        {
            float panelX = Screen.width - 355f;
            GUI.Box(new Rect(panelX, 20f, 335f, 326f), "BATTING LAB");
            GUI.Label(new Rect(panelX + 20f, 50f, 300f, 24f), "1 CONTACT   2 POWER   3 BUNT   SPACE SWING");
            GUI.Label(new Rect(panelX + 20f, 70f, 290f, 24f),
                PlayerInputEnabled
                    ? $"WASD AIM  X {batAimOffset.x:+0.00;-0.00;0.00}  Y {batAimOffset.y:+0.00;-0.00;0.00}"
                    : "CPU OWNS SWING + AIM");
            GUI.Label(new Rect(panelX + 20f, 90f, 290f, 22f),
                $"STANCE {(leftHanded ? "LEFT" : "RIGHT")} [H]   SELECTED {FormatSwingType(selectedSwingType)}");

            DrawSwingTypeButtons(panelX);
            GUI.Label(new Rect(panelX + 20f, 152f, 290f, 28f), $"TIMING   {timingFeedback}");
            GUI.Label(new Rect(panelX + 20f, 178f, 290f, 28f), $"CONTACT  {contactFeedback}");
            if (hasResult)
            {
                GUI.Label(new Rect(panelX + 20f, 204f, 290f, 24f), $"EXIT VELO  {lastResult.ExitVelocityMph:0.0} MPH");
                GUI.Label(new Rect(panelX + 20f, 228f, 290f, 24f), $"LAUNCH     {lastResult.LaunchAngle:+0.0;-0.0;0.0} DEG");
                if (lastResult.Excellent)
                    GUI.Label(new Rect(panelX + 20f, 252f, 290f, 24f), "BARRELED — WATCH IT FLY");
            }

            if (GUI.Button(new Rect(panelX + 172f, 280f, 140f, 34f), "RESET  [ENTER]"))
            {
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
                case SwingType.Power: return 0.36f;
                case SwingType.Bunt: return 0.42f;
                default: return 0.29f;
            }
        }

        private float CurrentContactAssist()
        {
            switch (currentSwingType)
            {
                case SwingType.Power: return 0.022f;
                case SwingType.Bunt: return 0.065f;
                default: return 0.048f;
            }
        }

        private float CurrentExitSpeedMultiplier()
        {
            switch (currentSwingType)
            {
                case SwingType.Power: return 1.48f;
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
                bool wasEnabled = GUI.enabled;
                GUI.enabled = PlayerInputEnabled && selectedSwingType != type;
                if (GUI.Button(new Rect(panelX + 18f + index * 101f, 116f, 94f, 28f), FormatSwingType(type)))
                    selectedSwingType = type;
                GUI.enabled = wasEnabled;
            }
        }
    }
}

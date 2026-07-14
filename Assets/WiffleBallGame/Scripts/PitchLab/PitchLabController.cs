using System.Collections;
using System.Collections.Generic;
using PlasticBallLab.Physics;
using PlasticBallLab.Presentation;
using UnityEngine;

namespace PlasticBallLab.PitchLab
{
    public sealed class PitchLabController : MonoBehaviour
    {
        private static readonly Vector3 TargetPoint = new Vector3(0f, 1.05f, 0f);
        public const float MinimumAimX = -1.25f;
        public const float MaximumAimX = 1.25f;
        public const float MinimumAimY = -0.65f;
        public const float MaximumAimY = 1.1f;

        private WindField windField;
        private Transform aimReticle;
        private GameObject activeBall;
        private readonly Queue<GameObject> pitchHistory = new Queue<GameObject>();
        private int selectedPitchIndex;
        private PitchDefinition currentDefinition;
        private Vector2 aimOffset;
        private float power = 1f;
        private PrototypePitcherRig pitcherRig;
        private Coroutine deliveryRoutine;
        private bool isDelivering;
        private bool leftHanded;
        private Camera labCamera;
        private Vector3 previousMousePosition;
        private PitchKind[] quickRepertoire;

        private const float VisualReleaseDelay = 0.36f;
        public const float PowerPulseRate = 1.15f;

        public event System.Action<GameObject> PitchThrown;

        public GameObject ActiveBall => activeBall;
        public bool LeftHanded => leftHanded;
        public Vector3 SteadyWind => windField != null ? windField.SteadyWind : Vector3.zero;
        public string CurrentPitchName => string.IsNullOrEmpty(currentDefinition.Name) ? "PITCH" : currentDefinition.Name;
        public float CurrentPower => power;
        public int RepertoireCount => quickRepertoire?.Length ?? 0;
        public int CurrentRepertoireSlot
        {
            get
            {
                if (quickRepertoire == null) return 0;
                PitchKind selected = PitchDefinition.Catalog[selectedPitchIndex];
                int slot = System.Array.IndexOf(quickRepertoire, selected);
                return slot >= 0 ? slot + 1 : 0;
            }
        }
        public Vector2 CurrentAim => aimOffset;
        public bool PlayerInputEnabled { get; set; } = true;
        public bool InputBlocked { get; set; }
        public bool HudVisible { get; set; } = true;
        public bool WindInputEnabled { get; set; } = true;
        public bool PowerPulseEnabled { get; set; }

        public void SetSteadyWind(Vector3 wind)
        {
            if (windField != null) windField.SteadyWind = wind;
        }

        public void SetQuickRepertoire(PitchKind[] repertoire)
        {
            if (repertoire == null || repertoire.Length != 6)
                throw new System.ArgumentException("Quick-game repertoire must contain six pitches.", nameof(repertoire));
            quickRepertoire = (PitchKind[])repertoire.Clone();
            SelectPitch(quickRepertoire[0]);
            RefreshCurrentDefinition();
        }

        public string RepertoireName(int slot)
        {
            if (quickRepertoire == null || slot < 0 || slot >= quickRepertoire.Length) return string.Empty;
            return PitchDefinition.For(quickRepertoire[slot]).Name;
        }

        public void Initialize(WindField field, Transform reticle)
        {
            windField = field;
            aimReticle = reticle;
            pitcherRig = FindAnyObjectByType<PrototypePitcherRig>();
            labCamera = FindAnyObjectByType<Camera>();
            previousMousePosition = Input.mousePosition;
            RefreshCurrentDefinition();
            pitcherRig?.SetLeftHanded(leftHanded);
            UpdateAimReticle();
        }

        private void Update()
        {
            if (!InputBlocked && PlayerInputEnabled)
            {
                HandlePitchSelection();
                HandleAimAndPowerInput();
                HandleMouseAimInput();
                if (WindInputEnabled) HandleWindInput();

                if (Input.GetKeyDown(KeyCode.H) && !isDelivering)
                {
                    SetPitcherHandedness(!leftHanded);
                }

                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ThrowPitch();
                }
            }

            if (!InputBlocked && Input.GetKeyDown(KeyCode.C))
            {
                ClearPitchHistory();
            }
        }

        private void HandleAimAndPowerInput()
        {
            Vector2 aimInput = new Vector2(
                (Input.GetKey(KeyCode.D) ? 1f : 0f) - (Input.GetKey(KeyCode.A) ? 1f : 0f),
                (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f));

            aimOffset += aimInput * (1.1f * Time.deltaTime);
            aimOffset = ClampAim(aimOffset);

            if (PowerPulseEnabled)
            {
                if (!isDelivering) power = PulsePowerAtTime(Time.unscaledTime);
            }
            else
            {
                float powerInput = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
                power = Mathf.Clamp(power + powerInput * (0.35f * Time.deltaTime), 0.65f, 1.15f);
            }
            UpdateAimReticle();
        }

        public static float PulsePowerAtTime(float time)
        {
            float phase = Mathf.PingPong(Mathf.Max(0f, time) * PowerPulseRate, 1f);
            float eased = phase * phase * (3f - 2f * phase);
            return Mathf.Lerp(0.65f, 1.15f, eased);
        }

        private void HandleMouseAimInput()
        {
            Vector3 mousePosition = Input.mousePosition;
            bool moved = (mousePosition - previousMousePosition).sqrMagnitude > 0.25f;
            previousMousePosition = mousePosition;
            if (!moved || labCamera == null) return;

            if (!TryAimFromScreenPoint(labCamera, mousePosition, out Vector2 projectedAim)) return;
            aimOffset = projectedAim;
            UpdateAimReticle();
        }

        public static bool TryAimFromScreenPoint(Camera camera, Vector2 screenPoint, out Vector2 projectedAim)
        {
            projectedAim = Vector2.zero;
            if (camera == null) return false;
            Ray ray = camera.ScreenPointToRay(screenPoint);
            Plane platePlane = new Plane(Vector3.forward, new Vector3(0f, 0f, 0.08f));
            if (!platePlane.Raycast(ray, out float distance)) return false;
            Vector3 target = ray.GetPoint(distance);
            projectedAim = ClampAim(new Vector2(target.x - TargetPoint.x, target.y - TargetPoint.y));
            return true;
        }

        public static Vector2 ClampAim(Vector2 aim)
        {
            return new Vector2(
                Mathf.Clamp(aim.x, MinimumAimX, MaximumAimX),
                Mathf.Clamp(aim.y, MinimumAimY, MaximumAimY));
        }

        private void UpdateAimReticle()
        {
            if (aimReticle != null)
            {
                aimReticle.position = TargetPoint + new Vector3(aimOffset.x, aimOffset.y, 0.08f);
            }
        }

        private void HandlePitchSelection()
        {
            if (quickRepertoire != null)
            {
                int slot = Mathf.Max(0, CurrentRepertoireSlot - 1);
                if (Input.GetKeyDown(KeyCode.LeftBracket)) slot = (slot - 1 + quickRepertoire.Length) % quickRepertoire.Length;
                if (Input.GetKeyDown(KeyCode.RightBracket)) slot = (slot + 1) % quickRepertoire.Length;
                KeyCode[] keys = { KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4, KeyCode.Alpha5, KeyCode.Alpha6 };
                for (int index = 0; index < keys.Length; index++)
                    if (Input.GetKeyDown(keys[index])) slot = index;
                SelectPitch(quickRepertoire[slot]);
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.LeftBracket))
                    selectedPitchIndex = (selectedPitchIndex - 1 + PitchDefinition.Catalog.Length) % PitchDefinition.Catalog.Length;
                if (Input.GetKeyDown(KeyCode.RightBracket))
                    selectedPitchIndex = (selectedPitchIndex + 1) % PitchDefinition.Catalog.Length;
                if (Input.GetKeyDown(KeyCode.Alpha1)) SelectPitch(PitchKind.FourSeamFastball);
                if (Input.GetKeyDown(KeyCode.Alpha2)) SelectPitch(PitchKind.Sweeper);
                if (Input.GetKeyDown(KeyCode.Alpha3)) SelectPitch(PitchKind.TwelveSixCurve);
                if (Input.GetKeyDown(KeyCode.Alpha4)) SelectPitch(PitchKind.PlasticRiser);
                if (Input.GetKeyDown(KeyCode.Alpha5)) SelectPitch(PitchKind.SubmarineSlider);
            }
            RefreshCurrentDefinition();
        }

        private void SelectPitch(PitchKind kind)
        {
            selectedPitchIndex = System.Array.IndexOf(PitchDefinition.Catalog, kind);
        }

        public void SetPitcherHandedness(bool useLeftHand)
        {
            if (isDelivering) return;

            leftHanded = useLeftHand;
            RefreshCurrentDefinition();
            pitcherRig?.SetLeftHanded(leftHanded);
        }

        private void RefreshCurrentDefinition()
        {
            currentDefinition = PitchDefinition
                .For(PitchDefinition.Catalog[selectedPitchIndex])
                .WithPitcherHandedness(leftHanded);
        }

        private void HandleWindInput()
        {
            if (windField == null) return;

            Vector3 wind = windField.SteadyWind;
            if (Input.GetKeyDown(KeyCode.LeftArrow)) wind.x -= 0.5f;
            if (Input.GetKeyDown(KeyCode.RightArrow)) wind.x += 0.5f;
            if (Input.GetKeyDown(KeyCode.R)) wind = Vector3.zero;
            windField.SteadyWind = wind;
        }

        public void ThrowPitch()
        {
            if (InputBlocked || isDelivering) return;

            if (activeBall != null)
            {
                Rigidbody previousBody = activeBall.GetComponent<Rigidbody>();
                previousBody.isKinematic = true;
                activeBall.GetComponent<Collider>().enabled = false;
                foreach (MeshRenderer renderer in activeBall.GetComponentsInChildren<MeshRenderer>())
                    renderer.enabled = false;
            }

            PitchDefinition definition = currentDefinition;
            Vector2 committedAim = aimOffset;
            float committedPower = power;
            isDelivering = true;
            pitcherRig?.PlayDelivery(definition.ReleasePoint);
            deliveryRoutine = StartCoroutine(ReleasePitchAfterWindup(definition, committedAim, committedPower));
        }

        private IEnumerator ReleasePitchAfterWindup(PitchDefinition definition, Vector2 committedAim, float committedPower)
        {
            yield return new WaitForSeconds(VisualReleaseDelay);
            ReleasePitch(definition, committedAim, committedPower);
            isDelivering = false;
            deliveryRoutine = null;
        }

        private void ReleasePitch(PitchDefinition definition, Vector2 committedAim, float committedPower)
        {
            activeBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            activeBall.name = $"{definition.Name} Ball";
            Vector3 releasePoint = definition.ReleasePoint;
            activeBall.transform.position = releasePoint;
            activeBall.transform.localScale = Vector3.one * 0.073f;
            activeBall.transform.rotation = Quaternion.FromToRotation(
                Vector3.up,
                definition.InitialPerforationAxis);

            Renderer renderer = activeBall.GetComponent<Renderer>();
            renderer.sharedMaterial = PrototypeMaterial.Create(new Color(0.96f, 0.95f, 0.86f));
            PrototypeBallVisual.AddDetails(activeBall.transform);

            Rigidbody body = activeBall.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.maxAngularVelocity = 160f;

            AerodynamicBall aerodynamicBall = activeBall.AddComponent<AerodynamicBall>();
            aerodynamicBall.Configure(windField, definition.Aerodynamics);

            TrailRenderer trail = activeBall.AddComponent<TrailRenderer>();
            trail.time = 20f;
            trail.startWidth = 0.025f;
            trail.endWidth = 0.002f;
            trail.material = PrototypeMaterial.CreateTrail();
            trail.startColor = new Color(
                definition.TrailColor.r,
                definition.TrailColor.g,
                definition.TrailColor.b,
                0.95f);
            trail.endColor = new Color(
                definition.TrailColor.r,
                definition.TrailColor.g,
                definition.TrailColor.b,
                0.08f);

            Vector3 playerAim = new Vector3(committedAim.x, committedAim.y, 0f);
            Vector3 aimPoint = TargetPoint + playerAim;
            Vector3 steadyWind = windField != null ? windField.SteadyWind : Vector3.zero;
            body.linearVelocity = PitchTrajectorySolver.SolveInitialVelocity(
                definition,
                releasePoint,
                aimPoint,
                steadyWind,
                committedPower);
            body.angularVelocity = definition.Spin;

            pitchHistory.Enqueue(activeBall);
            while (pitchHistory.Count > 4)
            {
                Destroy(pitchHistory.Dequeue());
            }

            PitchThrown?.Invoke(activeBall);
        }

        public void ThrowComputerPitch(PitchKind kind, Vector2 computerAim, float computerPower)
        {
            SelectPitch(kind);
            RefreshCurrentDefinition();
            aimOffset = ClampAim(computerAim);
            power = Mathf.Clamp(computerPower, 0.65f, 1.15f);
            UpdateAimReticle();
            ThrowPitch();
        }

        public void ResetActivePitch()
        {
            if (deliveryRoutine != null)
            {
                StopCoroutine(deliveryRoutine);
                deliveryRoutine = null;
                isDelivering = false;
            }
            if (activeBall == null) return;

            Destroy(activeBall);
            activeBall = null;
        }

        private void ClearPitchHistory()
        {
            if (deliveryRoutine != null)
            {
                StopCoroutine(deliveryRoutine);
                deliveryRoutine = null;
                isDelivering = false;
            }
            while (pitchHistory.Count > 0)
            {
                Destroy(pitchHistory.Dequeue());
            }

            activeBall = null;
        }

        private void OnGUI()
        {
            if (!HudVisible) return;
            using (BackyardHud.BeginFrame(out Vector2 canvas))
            {
                Rect panel = new Rect(28f, 130f, 478f, 252f);
                BackyardHud.Panel(panel, "F2 · Pitch lab telemetry", currentDefinition.Name);
                BackyardHud.MutedLabel(new Rect(50f, 186f, 434f, 22f),
                    $"{currentDefinition.CategoryLabel.ToUpperInvariant()}  ·  {(leftHanded ? "LEFTY" : "RIGHTY")}  ·  {currentDefinition.DeliveryLabel.ToUpperInvariant()}  ·  {selectedPitchIndex + 1}/{PitchDefinition.Catalog.Length}");
                BackyardHud.Label(new Rect(50f, 215f, 434f, 26f), currentDefinition.Description);
                BackyardHud.Hairline(new Rect(50f, 254f, 412f, 1f));
                BackyardHud.Compact(new Rect(50f, 267f, 410f, 22f),
                    $"TARGET  X {aimOffset.x:+0.00;-0.00;0.00}   Y {aimOffset.y:+0.00;-0.00;0.00}");
                BackyardHud.Compact(new Rect(50f, 298f, 180f, 22f), $"POWER  {power * 100f:0}%");
                BackyardHud.Bar(new Rect(212f, 305f, 250f, 8f), (power - 0.65f) / 0.5f, BackyardHud.Accent);
                string wind = windField != null ? windField.SteadyWind.x.ToString("+0.0;-0.0;0.0") : "0.0";
                BackyardHud.Metric(new Rect(50f, 333f, 160f, 30f), $"{currentDefinition.Speed * 2.23694f:0} MPH");
                BackyardHud.Compact(new Rect(225f, 337f, 235f, 22f), $"WIND {wind} M/S  ·  YARD SET");
            }
        }
    }
}

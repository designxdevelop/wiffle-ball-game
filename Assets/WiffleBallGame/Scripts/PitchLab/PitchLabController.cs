using System.Collections.Generic;
using BackyardWiffle.Physics;
using BackyardWiffle.Presentation;
using UnityEngine;

namespace BackyardWiffle.PitchLab
{
    public sealed class PitchLabController : MonoBehaviour
    {
        private static readonly Vector3 TargetPoint = new Vector3(0f, 1.05f, 0f);

        private WindField windField;
        private Transform aimReticle;
        private GameObject activeBall;
        private readonly Queue<GameObject> pitchHistory = new Queue<GameObject>();
        private int selectedPitchIndex;
        private PitchDefinition currentDefinition;
        private Vector2 aimOffset;
        private float power = 1f;

        public event System.Action<GameObject> PitchThrown;

        public GameObject ActiveBall => activeBall;
        public bool PlayerInputEnabled { get; set; } = true;

        public void Initialize(WindField field, Transform reticle)
        {
            windField = field;
            aimReticle = reticle;
            currentDefinition = PitchDefinition.For(PitchDefinition.Catalog[selectedPitchIndex]);
            UpdateAimReticle();
        }

        private void Update()
        {
            if (PlayerInputEnabled)
            {
                HandlePitchSelection();
                HandleAimAndPowerInput();
                HandleWindInput();

                if (Input.GetKeyDown(KeyCode.Space))
                {
                    ThrowPitch();
                }
            }

            if (Input.GetKeyDown(KeyCode.C))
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
            aimOffset.x = Mathf.Clamp(aimOffset.x, -1.25f, 1.25f);
            aimOffset.y = Mathf.Clamp(aimOffset.y, -0.65f, 1.1f);

            float powerInput = (Input.GetKey(KeyCode.E) ? 1f : 0f) - (Input.GetKey(KeyCode.Q) ? 1f : 0f);
            power = Mathf.Clamp(power + powerInput * (0.35f * Time.deltaTime), 0.65f, 1.15f);
            UpdateAimReticle();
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
            if (Input.GetKeyDown(KeyCode.LeftBracket))
            {
                selectedPitchIndex = (selectedPitchIndex - 1 + PitchDefinition.Catalog.Length)
                    % PitchDefinition.Catalog.Length;
            }
            if (Input.GetKeyDown(KeyCode.RightBracket))
            {
                selectedPitchIndex = (selectedPitchIndex + 1) % PitchDefinition.Catalog.Length;
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) SelectPitch(PitchKind.FourSeamFastball);
            if (Input.GetKeyDown(KeyCode.Alpha2)) SelectPitch(PitchKind.Sweeper);
            if (Input.GetKeyDown(KeyCode.Alpha3)) SelectPitch(PitchKind.TwelveSixCurve);
            if (Input.GetKeyDown(KeyCode.Alpha4)) SelectPitch(PitchKind.WiffleRiser);
            if (Input.GetKeyDown(KeyCode.Alpha5)) SelectPitch(PitchKind.SubmarineSlider);
            currentDefinition = PitchDefinition.For(PitchDefinition.Catalog[selectedPitchIndex]);
        }

        private void SelectPitch(PitchKind kind)
        {
            selectedPitchIndex = System.Array.IndexOf(PitchDefinition.Catalog, kind);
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
            if (activeBall != null)
            {
                Rigidbody previousBody = activeBall.GetComponent<Rigidbody>();
                previousBody.isKinematic = true;
                activeBall.GetComponent<Collider>().enabled = false;
                activeBall.GetComponent<MeshRenderer>().enabled = false;
            }

            activeBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            activeBall.name = $"{currentDefinition.Name} Ball";
            Vector3 releasePoint = currentDefinition.ReleasePoint;
            activeBall.transform.position = releasePoint;
            activeBall.transform.localScale = Vector3.one * 0.073f;
            activeBall.transform.rotation = Quaternion.FromToRotation(
                Vector3.up,
                currentDefinition.InitialPerforationAxis);

            Renderer renderer = activeBall.GetComponent<Renderer>();
            renderer.sharedMaterial = PrototypeMaterial.Create(new Color(0.96f, 0.95f, 0.86f));
            PrototypeBallVisual.AddDetails(activeBall.transform);

            Rigidbody body = activeBall.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.maxAngularVelocity = 160f;

            AerodynamicBall aerodynamicBall = activeBall.AddComponent<AerodynamicBall>();
            aerodynamicBall.Configure(windField, currentDefinition.Aerodynamics);

            TrailRenderer trail = activeBall.AddComponent<TrailRenderer>();
            trail.time = 20f;
            trail.startWidth = 0.025f;
            trail.endWidth = 0.002f;
            trail.material = PrototypeMaterial.CreateTrail();
            trail.startColor = new Color(
                currentDefinition.TrailColor.r,
                currentDefinition.TrailColor.g,
                currentDefinition.TrailColor.b,
                0.95f);
            trail.endColor = new Color(
                currentDefinition.TrailColor.r,
                currentDefinition.TrailColor.g,
                currentDefinition.TrailColor.b,
                0.08f);

            Vector3 playerAim = new Vector3(aimOffset.x, aimOffset.y, 0f);
            Vector3 aimPoint = TargetPoint + playerAim;
            Vector3 steadyWind = windField != null ? windField.SteadyWind : Vector3.zero;
            body.linearVelocity = PitchTrajectorySolver.SolveInitialVelocity(
                currentDefinition,
                releasePoint,
                aimPoint,
                steadyWind,
                power);
            body.angularVelocity = currentDefinition.Spin;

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
            currentDefinition = PitchDefinition.For(kind);
            aimOffset = new Vector2(
                Mathf.Clamp(computerAim.x, -1.25f, 1.25f),
                Mathf.Clamp(computerAim.y, -0.65f, 1.1f));
            power = Mathf.Clamp(computerPower, 0.65f, 1.15f);
            UpdateAimReticle();
            ThrowPitch();
        }

        public void ResetActivePitch()
        {
            if (activeBall == null) return;

            Destroy(activeBall);
            activeBall = null;
        }

        private void ClearPitchHistory()
        {
            while (pitchHistory.Count > 0)
            {
                Destroy(pitchHistory.Dequeue());
            }

            activeBall = null;
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(20f, 20f, 450f, 278f), PlayerInputEnabled ? "PITCH LAB — PLAYER" : "PITCH LAB — COMPUTER");
            GUI.Label(new Rect(40f, 50f, 390f, 22f),
                $"{currentDefinition.CategoryLabel}  {selectedPitchIndex + 1}/{PitchDefinition.Catalog.Length}");
            GUI.Label(new Rect(40f, 72f, 390f, 22f),
                $"Selected: {currentDefinition.Name}   {currentDefinition.DeliveryLabel}   [ / ] browse");
            GUI.Label(new Rect(40f, 94f, 390f, 22f), currentDefinition.Description);
            GUI.Label(new Rect(40f, 116f, 410f, 22f), "Quick: 1 Four-Seam  2 Sweeper  3 12-6  4 Riser  5 Sub Slider");
            GUI.Label(new Rect(40f, 138f, 380f, 22f), $"Aim: X {aimOffset.x:+0.00;-0.00;0.00}   Y {aimOffset.y:+0.00;-0.00;0.00}   (WASD)");
            GUI.Label(new Rect(40f, 160f, 380f, 22f), $"Power: {power * 100f:0}%   (Q / E)");
            GUI.Label(new Rect(40f, 182f, 380f, 22f), "Space: throw   C: clear comparison trails");
            GUI.Label(new Rect(40f, 204f, 390f, 22f), "Left / Right: crosswind   R: reset wind");
            string wind = windField != null ? windField.SteadyWind.x.ToString("+0.0;-0.0;0.0") : "0.0";
            GUI.Label(new Rect(40f, 226f, 330f, 22f),
                $"Base speed: {currentDefinition.Speed * 2.23694f:0} mph   Crosswind: {wind} m/s");
            GUI.Label(new Rect(40f, 248f, 390f, 22f), "Reticle is predicted plate crossing; flutter and gusts can miss.");
        }
    }
}

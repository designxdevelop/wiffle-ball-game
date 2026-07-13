using BackyardWiffle.Physics;
using BackyardWiffle.Presentation;
using UnityEngine;

namespace BackyardWiffle.PitchLab
{
    public sealed class PitchLabController : MonoBehaviour
    {
        private static readonly Vector3 ReleasePoint = new Vector3(0f, 1.65f, -13.1f);
        private static readonly Vector3 TargetPoint = new Vector3(0f, 1.05f, 0f);

        private WindField windField;
        private GameObject activeBall;
        private PitchKind selectedPitch = PitchKind.Curve;
        private PitchDefinition currentDefinition;

        public void Initialize(WindField field)
        {
            windField = field;
            currentDefinition = PitchDefinition.For(selectedPitch);
        }

        private void Update()
        {
            HandlePitchSelection();
            HandleWindInput();

            if (Input.GetKeyDown(KeyCode.Space))
            {
                ThrowPitch();
            }
        }

        private void HandlePitchSelection()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) selectedPitch = PitchKind.Curve;
            if (Input.GetKeyDown(KeyCode.Alpha2)) selectedPitch = PitchKind.Riser;
            if (Input.GetKeyDown(KeyCode.Alpha3)) selectedPitch = PitchKind.Drop;
            if (Input.GetKeyDown(KeyCode.Alpha4)) selectedPitch = PitchKind.Knuckle;
            currentDefinition = PitchDefinition.For(selectedPitch);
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

        private void ThrowPitch()
        {
            if (activeBall != null)
            {
                Destroy(activeBall);
            }

            activeBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            activeBall.name = $"{currentDefinition.Name} Ball";
            activeBall.transform.position = ReleasePoint;
            activeBall.transform.localScale = Vector3.one * 0.073f;
            activeBall.transform.rotation = Quaternion.Euler(22f, 0f, 31f);

            Renderer renderer = activeBall.GetComponent<Renderer>();
            renderer.sharedMaterial = PrototypeMaterial.Create(new Color(0.96f, 0.95f, 0.86f));

            Rigidbody body = activeBall.AddComponent<Rigidbody>();
            body.mass = 0.02f;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.maxAngularVelocity = 160f;

            AerodynamicBall aerodynamicBall = activeBall.AddComponent<AerodynamicBall>();
            aerodynamicBall.Configure(windField, AerodynamicsConfig.PrototypeDefault);

            TrailRenderer trail = activeBall.AddComponent<TrailRenderer>();
            trail.time = 2.5f;
            trail.startWidth = 0.025f;
            trail.endWidth = 0.002f;
            trail.material = new Material(Shader.Find("Sprites/Default"));
            trail.startColor = new Color(1f, 0.78f, 0.12f, 0.9f);
            trail.endColor = new Color(1f, 0.35f, 0.05f, 0f);

            Vector3 aimPoint = TargetPoint + currentDefinition.AimOffset;
            body.linearVelocity = (aimPoint - ReleasePoint).normalized * currentDefinition.Speed;
            body.angularVelocity = currentDefinition.Spin;
        }

        private void OnGUI()
        {
            GUI.Box(new Rect(20f, 20f, 330f, 145f), "PITCH LAB");
            GUI.Label(new Rect(40f, 50f, 280f, 22f), $"Selected: {currentDefinition.Name}");
            GUI.Label(new Rect(40f, 72f, 280f, 22f), "1 Curve   2 Riser   3 Drop   4 Knuckle");
            GUI.Label(new Rect(40f, 94f, 280f, 22f), "Space: throw");
            GUI.Label(new Rect(40f, 116f, 300f, 22f), "Left / Right: crosswind   R: reset");
            string wind = windField != null ? windField.SteadyWind.x.ToString("+0.0;-0.0;0.0") : "0.0";
            GUI.Label(new Rect(40f, 138f, 280f, 22f), $"Crosswind: {wind} m/s");
        }
    }
}

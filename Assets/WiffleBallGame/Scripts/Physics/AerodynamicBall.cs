using UnityEngine;

namespace BackyardWiffle.Physics
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class AerodynamicBall : MonoBehaviour
    {
        [SerializeField] private AerodynamicsConfig aerodynamics = default;
        [SerializeField, Min(0f)] private float angularDamping = 0.08f;
        [SerializeField] private WindField windField;

        private Rigidbody body;
        private Vector3 lastAerodynamicForce;
        private Vector3 turbulencePhase;
        private Vector3 turbulenceFrequency;

        public Vector3 LastAerodynamicForce => lastAerodynamicForce;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (aerodynamics.BallRadius <= 0f)
            {
                aerodynamics = AerodynamicsConfig.PrototypeDefault;
            }

            turbulencePhase = new Vector3(
                Random.Range(0f, 100f),
                Random.Range(0f, 100f),
                Random.Range(0f, 100f));
            turbulenceFrequency = new Vector3(
                Random.Range(4.8f, 9.5f),
                Random.Range(3.8f, 8.4f),
                Random.Range(5.2f, 10.2f));
        }

        public void Configure(WindField field, AerodynamicsConfig config)
        {
            windField = field;
            aerodynamics = config;
        }

        private void FixedUpdate()
        {
            Vector3 wind = windField != null
                ? windField.Sample(transform.position, Time.fixedTime)
                : Vector3.zero;

            Vector3 turbulence = SampleTurbulence(transform.position, Time.fixedTime);
            lastAerodynamicForce = AerodynamicsModel.CalculateForce(
                body.linearVelocity,
                body.angularVelocity,
                transform.up,
                wind,
                turbulence,
                aerodynamics);

            body.AddForce(lastAerodynamicForce, ForceMode.Force);
            body.AddTorque(-body.angularVelocity * angularDamping, ForceMode.Force);
        }

        private Vector3 SampleTurbulence(Vector3 position, float time)
        {
            float x = Mathf.Sin(time * turbulenceFrequency.x + position.z * 1.7f + turbulencePhase.x);
            float y = Mathf.Sin(time * turbulenceFrequency.y + position.z * 1.1f + turbulencePhase.y);
            float z = Mathf.Sin(time * turbulenceFrequency.z + position.y * 2.3f + turbulencePhase.z) * 0.25f;

            float slowX = Mathf.Sin(time * 2.1f + turbulencePhase.z) * 0.45f;
            float slowY = Mathf.Sin(time * 1.7f + turbulencePhase.x) * 0.45f;
            return Vector3.ClampMagnitude(new Vector3(x + slowX, y + slowY, z), 1f);
        }
    }
}

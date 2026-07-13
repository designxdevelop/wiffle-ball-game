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

        public Vector3 LastAerodynamicForce => lastAerodynamicForce;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            if (aerodynamics.BallRadius <= 0f)
            {
                aerodynamics = AerodynamicsConfig.PrototypeDefault;
            }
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

        private static Vector3 SampleTurbulence(Vector3 position, float time)
        {
            float x = Mathf.Sin(time * 8.7f + position.z * 1.9f);
            float y = Mathf.Sin(time * 6.1f + position.x * 2.3f + 1.7f) * 0.35f;
            float z = Mathf.Sin(time * 7.3f + position.y * 2.9f + 3.1f);
            return new Vector3(x, y, z);
        }
    }
}


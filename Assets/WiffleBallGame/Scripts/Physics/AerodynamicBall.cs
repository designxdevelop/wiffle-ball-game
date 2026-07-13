using UnityEngine;

namespace PlasticBallLab.Physics
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class AerodynamicBall : MonoBehaviour
    {
        [SerializeField] private AerodynamicsConfig aerodynamics = default;
        [SerializeField, Min(0f)] private float spinDecayPerSecond = 0.08f;
        [SerializeField] private WindField windField;

        private Rigidbody body;
        private Vector3 lastAerodynamicForce;
        private Vector3 turbulencePhase;
        private Vector3 turbulenceFrequency;
        private bool usesBattedBallModel;

        public Vector3 LastAerodynamicForce => lastAerodynamicForce;
        public static AerodynamicsConfig BattedBallConfig
        {
            get
            {
                AerodynamicsConfig config = AerodynamicsConfig.PrototypeDefault;
                config.DragCoefficient = 0.27f;
                config.MagnusCoefficient = 0.2f;
                config.MaximumLiftCoefficient = 0.12f;
                config.PerforationCoefficient = 0f;
                config.TurbulenceCoefficient = 0f;
                config.OrientationDragVariation = 0f;
                config.WakeCoefficient = 0f;
                config.WakeDirection = Vector3.zero;
                return config;
            }
        }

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
            usesBattedBallModel = false;
        }

        public void ConfigureForBattedBall()
        {
            // Once contact occurs, every pitch family enters the same batted-
            // ball flight model. This prevents the incoming pitch preset and a
            // random turbulence phase from changing identical human contact.
            aerodynamics = BattedBallConfig;
            usesBattedBallModel = true;
        }

        private void FixedUpdate()
        {
            if (body == null || body.isKinematic)
            {
                lastAerodynamicForce = Vector3.zero;
                return;
            }

            Vector3 wind = windField == null
                ? Vector3.zero
                : usesBattedBallModel
                    ? windField.SteadyWind
                    : windField.Sample(transform.position, Time.fixedTime);

            Vector3 turbulence = usesBattedBallModel
                ? Vector3.zero
                : SampleTurbulence(transform.position, Time.fixedTime);
            lastAerodynamicForce = AerodynamicsModel.CalculateForce(
                body.linearVelocity,
                body.angularVelocity,
                transform.up,
                wind,
                turbulence,
                aerodynamics);

            body.AddForce(lastAerodynamicForce, ForceMode.Force);
            body.angularVelocity *= Mathf.Exp(-spinDecayPerSecond * Time.fixedDeltaTime);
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

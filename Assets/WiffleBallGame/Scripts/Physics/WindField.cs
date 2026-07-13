using UnityEngine;

namespace PlasticBallLab.Physics
{
    public sealed class WindField : MonoBehaviour
    {
        [SerializeField] private Vector3 steadyWind = new Vector3(1.5f, 0f, 0f);
        [SerializeField, Min(0f)] private float gustStrength = 0.8f;
        [SerializeField, Min(0.01f)] private float gustFrequency = 0.2f;

        public Vector3 SteadyWind
        {
            get => steadyWind;
            set => steadyWind = value;
        }

        public Vector3 Sample(Vector3 worldPosition, float time)
        {
            float phase = time * gustFrequency;
            float x = SignedNoise(worldPosition.z * 0.05f + phase, 11.7f);
            float y = SignedNoise(worldPosition.x * 0.04f + phase, 29.3f) * 0.2f;
            float z = SignedNoise(worldPosition.y * 0.06f + phase, 47.1f);
            return steadyWind + new Vector3(x, y, z) * gustStrength;
        }

        private static float SignedNoise(float x, float y)
        {
            return Mathf.PerlinNoise(x, y) * 2f - 1f;
        }
    }
}


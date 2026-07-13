using System.Collections;
using PlasticBallLab.GameRules;
using UnityEngine;

namespace PlasticBallLab.Presentation
{
    public sealed class RightFieldCoveVisual : MonoBehaviour
    {
        private Transform[] kayaks;
        private Vector3[] homes;
        private Coroutine scrambleRoutine;

        public void Initialize()
        {
            homes = new[]
            {
                new Vector3(-10.1f, 0.24f, -43.9f),
                new Vector3(-15.2f, 0.24f, -41.2f),
                new Vector3(-19.8f, 0.24f, -44.6f)
            };
            kayaks = new Transform[homes.Length];
            Color[] colors =
            {
                new Color(0.92f, 0.24f, 0.08f),
                new Color(0.96f, 0.7f, 0.08f),
                new Color(0.08f, 0.58f, 0.78f)
            };
            for (int index = 0; index < homes.Length; index++)
                kayaks[index] = CreateKayaker($"Cove Kayaker {index + 1}", homes[index], colors[index]);
        }

        public void ScrambleTo(Vector3 splashPoint)
        {
            if (kayaks == null || kayaks.Length == 0) return;
            splashPoint.x = Mathf.Clamp(splashPoint.x, BackyardFieldGeometry.PoolMinimumX + 0.7f, BackyardFieldGeometry.PoolMaximumX - 0.7f);
            splashPoint.z = Mathf.Clamp(splashPoint.z, BackyardFieldGeometry.PoolMinimumZ + 0.7f, BackyardFieldGeometry.PoolMaximumZ - 0.7f);
            splashPoint.y = 0.24f;
            if (scrambleRoutine != null) StopCoroutine(scrambleRoutine);
            scrambleRoutine = StartCoroutine(Scramble(splashPoint));
        }

        private IEnumerator Scramble(Vector3 splashPoint)
        {
            Vector3[] starts = new Vector3[kayaks.Length];
            for (int index = 0; index < kayaks.Length; index++) starts[index] = kayaks[index].position;
            float elapsed = 0f;
            const float duration = 1.55f;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                for (int index = 0; index < kayaks.Length; index++)
                {
                    Vector3 offset = new Vector3((index - 1) * 0.72f, 0f, (index % 2 == 0 ? 0.45f : -0.35f));
                    Vector3 destination = splashPoint + offset;
                    Vector3 direction = destination - kayaks[index].position;
                    direction.y = 0f;
                    if (direction.sqrMagnitude > 0.001f)
                        kayaks[index].rotation = Quaternion.Slerp(kayaks[index].rotation, Quaternion.LookRotation(direction, Vector3.up), 0.18f);
                    kayaks[index].position = Vector3.Lerp(starts[index], destination, progress)
                        + Vector3.up * (Mathf.Sin(progress * Mathf.PI * 6f + index) * 0.025f);
                }
                yield return null;
            }
            scrambleRoutine = null;
        }

        private Transform CreateKayaker(string displayName, Vector3 position, Color hullColor)
        {
            Transform root = new GameObject(displayName).transform;
            root.SetParent(transform);
            root.position = position;
            root.rotation = Quaternion.Euler(0f, 20f, 0f);

            GameObject hull = Part("Kayak Hull", PrimitiveType.Capsule, root, Vector3.zero, new Vector3(0.34f, 0.11f, 1.2f), hullColor);
            hull.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            Part("Kayaker", PrimitiveType.Capsule, root, new Vector3(0f, 0.38f, 0f), new Vector3(0.22f, 0.38f, 0.22f), new Color(0.18f, 0.22f, 0.18f));
            GameObject paddle = Part("Paddle", PrimitiveType.Cylinder, root, new Vector3(0f, 0.48f, 0f), new Vector3(0.035f, 0.92f, 0.035f), new Color(0.7f, 0.47f, 0.18f));
            paddle.transform.rotation = Quaternion.Euler(0f, 0f, 67f);
            return root;
        }

        private static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = scale;
            Collider collider = part.GetComponent<Collider>();
            if (collider != null) collider.enabled = false;
            part.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.Create(color, 0.2f);
            return part;
        }
    }
}

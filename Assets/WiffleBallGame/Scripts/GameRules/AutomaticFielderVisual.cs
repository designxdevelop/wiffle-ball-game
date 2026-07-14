using System.Collections;
using PlasticBallLab.Presentation;
using UnityEngine;

namespace PlasticBallLab.GameRules
{
    public sealed class AutomaticFielderVisual : MonoBehaviour
    {
        private Transform model;
        private Vector3 home;
        private Vector3 target;
        private Vector3 pursuitStart;
        private bool running;
        private float runAge;
        private float arrivalTime;

        public void Initialize(string displayName, Vector3 homePosition)
        {
            name = displayName;
            home = homePosition;
            target = home;
            transform.position = home;
            model = PrototypePlayerVisual.CreateFielderModel($"{displayName} Model");
            model.SetParent(transform, false);
            model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        public void InitializeExisting(Vector3 homePosition)
        {
            home = homePosition;
            target = home;
        }

        public void BreakToward(Vector3 landingPoint, float arrivalTime)
        {
            target = landingPoint;
            target.y = home.y;
            pursuitStart = transform.position;
            this.arrivalTime = Mathf.Max(AutomaticFieldResolver.FielderReactionSeconds + 0.18f, arrivalTime);
            running = true;
            runAge = 0f;
        }

        public void SecureBall(bool airCatch)
        {
            running = false;
            if (model != null)
                model.localPosition = Vector3.up * (airCatch ? 0.12f : -0.04f);
        }

        public void FaceThrow(Vector3 destination)
        {
            Vector3 direction = destination - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            if (model != null) model.localPosition = Vector3.up * 0.06f;
        }

        public void ReturnHome()
        {
            transform.position = home;
            transform.rotation = Quaternion.identity;
            if (model != null) model.localPosition = Vector3.zero;
            running = false;
        }

        private void Update()
        {
            if (!running) return;
            runAge += Time.deltaTime;
            Vector3 facing = target - pursuitStart;
            facing.y = 0f;
            if (facing.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    Quaternion.LookRotation(facing.normalized, Vector3.up),
                    1f - Mathf.Exp(-10f * Time.deltaTime));

            if (runAge < AutomaticFieldResolver.FielderReactionSeconds) return;
            Vector3 delta = target - transform.position;
            if (delta.sqrMagnitude < 0.04f)
            {
                running = false;
                if (model != null) model.localPosition = Vector3.zero;
                return;
            }

            float movementDuration = Mathf.Max(0.18f, arrivalTime - AutomaticFieldResolver.FielderReactionSeconds);
            float progress = Mathf.Clamp01((runAge - AutomaticFieldResolver.FielderReactionSeconds) / movementDuration);
            float eased = progress * progress * (3f - 2f * progress);
            transform.position = Vector3.Lerp(pursuitStart, target, eased);
            if (model != null)
                model.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(runAge * 10f)) * 0.055f);
            if (progress >= 1f) running = false;
        }
    }

    public sealed class AutomaticRunnerVisual : MonoBehaviour
    {
        private Transform model;
        private Coroutine runRoutine;

        public void Initialize(string displayName)
        {
            name = displayName;
            model = PrototypePlayerVisual.CreateRunnerModel($"{displayName} Model");
            model.SetParent(transform, false);
            model.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }

        public void Place(Vector3 position, bool visible)
        {
            if (runRoutine != null)
            {
                StopCoroutine(runRoutine);
                runRoutine = null;
            }
            transform.position = position;
            gameObject.SetActive(visible);
            if (model != null) model.localPosition = Vector3.zero;
        }

        public float RunPath(float duration, params Vector3[] points)
        {
            gameObject.SetActive(true);
            if (runRoutine != null) StopCoroutine(runRoutine);
            runRoutine = StartCoroutine(FollowPath(Mathf.Max(0.2f, duration), points));
            return duration;
        }

        private IEnumerator FollowPath(float duration, Vector3[] points)
        {
            if (points == null || points.Length == 0) yield break;
            Vector3 start = transform.position;
            float totalDistance = 0f;
            Vector3 previous = start;
            for (int index = 0; index < points.Length; index++)
            {
                totalDistance += Vector3.Distance(previous, points[index]);
                previous = points[index];
            }

            float travelled = 0f;
            previous = start;
            for (int index = 0; index < points.Length; index++)
            {
                Vector3 destination = points[index];
                float segmentDistance = Vector3.Distance(previous, destination);
                float segmentDuration = duration * segmentDistance / Mathf.Max(0.01f, totalDistance);
                float elapsed = 0f;
                while (elapsed < segmentDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float progress = Mathf.Clamp01(elapsed / segmentDuration);
                    Vector3 next = Vector3.Lerp(previous, destination, progress);
                    Vector3 direction = next - transform.position;
                    direction.y = 0f;
                    if (direction.sqrMagnitude > 0.0001f)
                        transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
                    transform.position = next;
                    travelled += Time.unscaledDeltaTime;
                    if (model != null)
                        model.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(travelled * 11f)) * 0.055f);
                    yield return null;
                }
                transform.position = destination;
                previous = destination;
            }

            if (model != null) model.localPosition = Vector3.zero;
            runRoutine = null;
        }
    }
}

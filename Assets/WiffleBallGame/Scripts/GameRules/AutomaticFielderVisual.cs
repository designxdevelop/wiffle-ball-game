using PlasticBallLab.Presentation;
using UnityEngine;

namespace PlasticBallLab.GameRules
{
    public sealed class AutomaticFielderVisual : MonoBehaviour
    {
        private Transform model;
        private Vector3 home;
        private Vector3 target;
        private bool running;
        private float runAge;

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

        public void BreakToward(Vector3 landingPoint)
        {
            Vector3 fromHome = landingPoint - home;
            target = home + Vector3.ClampMagnitude(fromHome, 9.5f);
            target.y = home.y;
            running = true;
            runAge = 0f;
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
            Vector3 delta = target - transform.position;
            if (delta.sqrMagnitude < 0.04f)
            {
                running = false;
                if (model != null) model.localPosition = Vector3.zero;
                return;
            }

            Vector3 direction = delta.normalized;
            transform.position = Vector3.MoveTowards(transform.position, target, 5.8f * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direction, Vector3.up),
                1f - Mathf.Exp(-10f * Time.deltaTime));
            if (model != null)
                model.localPosition = Vector3.up * (Mathf.Abs(Mathf.Sin(runAge * 10f)) * 0.055f);
        }
    }
}

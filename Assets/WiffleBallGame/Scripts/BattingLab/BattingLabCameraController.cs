using PlasticBallLab.PitchLab;
using UnityEngine;

namespace PlasticBallLab.BattingLab
{
    public sealed class BattingLabCameraController : MonoBehaviour
    {
        private enum LabView
        {
            Pitcher,
            Batter
        }

        private static readonly Vector3 PitcherPosition = new Vector3(3.35f, 2.06f, -17.75f);
        private static readonly Vector3 PitcherLookAt = new Vector3(0f, 1.02f, -0.4f);
        private static readonly Vector3 BatterPosition = new Vector3(0f, 1.72f, 3.85f);
        private static readonly Vector3 BatterLookAt = new Vector3(0f, 1.18f, -8.8f);

        private Camera labCamera;
        private Renderer[] pitcherRenderers;
        private LabView currentView;
        private Vector3 basePosition;
        private Quaternion baseRotation;
        private float baseFieldOfView;
        private float impactTimer;
        private float impactStrength;
        private Transform pitchTarget;

        public void Initialize(Camera camera)
        {
            labCamera = camera;
            GameObject pitcher = GameObject.Find("Backyard Pitcher");
            pitcherRenderers = pitcher != null ? pitcher.GetComponentsInChildren<Renderer>() : new Renderer[0];
            GameObject target = GameObject.Find("Aim Reticle");
            pitchTarget = target != null ? target.transform : null;
            SetView(LabView.Pitcher);
        }

        public void ShowPitcherView()
        {
            SetView(LabView.Pitcher);
        }

        public void ShowBatterView()
        {
            SetView(LabView.Batter);
        }

        private void SetView(LabView view)
        {
            currentView = view;
            Vector3 position = view == LabView.Pitcher ? PitcherPosition : BatterPosition;
            Vector3 target = view == LabView.Pitcher ? PitcherLookAt : BatterLookAt;
            basePosition = position;
            labCamera.transform.position = basePosition;
            labCamera.transform.LookAt(target);
            baseRotation = labCamera.transform.rotation;
            baseFieldOfView = view == LabView.Pitcher ? 41f : 49f;
            labCamera.fieldOfView = baseFieldOfView;
            foreach (Renderer pitcherRenderer in pitcherRenderers)
            {
                pitcherRenderer.enabled = true;
            }

        }

        public void PlayContactImpact(bool excellent)
        {
            impactTimer = excellent ? 0.36f : 0.2f;
            impactStrength = excellent ? 1f : 0.48f;
        }

        private void LateUpdate()
        {
            if (labCamera == null) return;
            if (impactTimer <= 0f)
            {
                labCamera.transform.position = basePosition;
                labCamera.transform.rotation = baseRotation;
                labCamera.fieldOfView = Mathf.Lerp(labCamera.fieldOfView, baseFieldOfView, Time.unscaledDeltaTime * 12f);
                return;
            }

            impactTimer -= Time.unscaledDeltaTime;
            float fade = Mathf.Clamp01(impactTimer / 0.36f) * impactStrength;
            float jitterX = (Mathf.PerlinNoise(Time.unscaledTime * 34f, 0.17f) - 0.5f) * 0.055f * fade;
            float jitterY = (Mathf.PerlinNoise(0.61f, Time.unscaledTime * 31f) - 0.5f) * 0.04f * fade;
            labCamera.transform.position = basePosition + labCamera.transform.right * jitterX + Vector3.up * jitterY;
            labCamera.transform.rotation = baseRotation;
            labCamera.fieldOfView = baseFieldOfView - 2.2f * fade;
        }

        private void OnGUI()
        {
            if (currentView != LabView.Batter || labCamera == null) return;

            Vector3 lowerLeft = labCamera.WorldToScreenPoint(new Vector3(-0.43f, 0.6f, 0.15f));
            Vector3 upperRight = labCamera.WorldToScreenPoint(new Vector3(0.43f, 1.5f, 0.15f));
            if (lowerLeft.z <= 0f || upperRight.z <= 0f) return;

            Rect zone = new Rect(
                lowerLeft.x,
                Screen.height - upperRight.y,
                upperRight.x - lowerLeft.x,
                upperRight.y - lowerLeft.y);
            Color previousColor = GUI.color;
            GUI.color = new Color(0.35f, 0.96f, 0.78f, 0.58f);
            DrawBorder(zone, 2f);
            GUI.color = previousColor;

            if (pitchTarget == null) return;
            Vector3 targetPoint = labCamera.WorldToScreenPoint(pitchTarget.position);
            if (targetPoint.z <= 0f) return;
            Vector2 screenTarget = new Vector2(targetPoint.x, Screen.height - targetPoint.y);
            GUI.color = new Color(0.28f, 1f, 0.82f, 0.96f);
            DrawTargetMarker(screenTarget, 16f, 3f);
            GUI.color = previousColor;
        }

        private static void DrawTargetMarker(Vector2 center, float radius, float thickness)
        {
            DrawBorder(new Rect(center.x - radius, center.y - radius, radius * 2f, radius * 2f), thickness);
            GUI.DrawTexture(new Rect(center.x - 4f, center.y - thickness * 0.5f, 8f, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(center.x - thickness * 0.5f, center.y - 4f, thickness, 8f), Texture2D.whiteTexture);
        }

        private static void DrawBorder(Rect rect, float thickness)
        {
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y, thickness, rect.height), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), Texture2D.whiteTexture);
        }
    }
}

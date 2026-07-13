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
        private static readonly Vector3 BatterPosition = new Vector3(0f, 1.66f, 4.65f);
        private static readonly Vector3 BatterLookAt = new Vector3(0f, 1.13f, -9.6f);

        private Camera labCamera;
        private Renderer[] pitcherRenderers;
        private Renderer[] strikeZoneRenderers;
        private Renderer[] pitchTargetRenderers;
        private LabView currentView;
        private Vector3 basePosition;
        private Quaternion baseRotation;
        private float baseFieldOfView;
        private float impactTimer;
        private float impactStrength;
        private Transform pitchTarget;
        private Transform followedBall;
        private Rigidbody followedBody;
        private float hitFollowAge;
        private float hitFollowRemaining;
        private bool returningFromHit;
        private float contactCompleteCountdown;

        public event System.Action HitFollowCompleted;

        public void Initialize(Camera camera)
        {
            labCamera = camera;
            GameObject pitcher = GameObject.Find("Backyard Pitcher");
            pitcherRenderers = pitcher != null ? pitcher.GetComponentsInChildren<Renderer>() : new Renderer[0];
            GameObject target = GameObject.Find("Aim Reticle");
            pitchTarget = target != null ? target.transform : null;
            pitchTargetRenderers = target != null ? target.GetComponentsInChildren<Renderer>() : new Renderer[0];
            GameObject strikeZone = GameObject.Find("Strike Zone");
            strikeZoneRenderers = strikeZone != null ? strikeZone.GetComponentsInChildren<Renderer>() : new Renderer[0];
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
            CancelHitFollow(true);
            currentView = view;
            Vector3 position = view == LabView.Pitcher ? PitcherPosition : BatterPosition;
            Vector3 target = view == LabView.Pitcher ? PitcherLookAt : BatterLookAt;
            basePosition = position;
            labCamera.transform.position = basePosition;
            labCamera.transform.LookAt(target);
            baseRotation = labCamera.transform.rotation;
            baseFieldOfView = view == LabView.Pitcher ? 41f : 52f;
            labCamera.fieldOfView = baseFieldOfView;
            foreach (Renderer pitcherRenderer in pitcherRenderers)
            {
                pitcherRenderer.enabled = true;
            }
            bool showWorldPitchGuides = view == LabView.Pitcher;
            foreach (Renderer zoneRenderer in strikeZoneRenderers)
            {
                zoneRenderer.enabled = showWorldPitchGuides;
            }
            foreach (Renderer targetRenderer in pitchTargetRenderers)
            {
                targetRenderer.enabled = showWorldPitchGuides;
            }

        }

        public void PlayContactImpact(Transform ball, bool excellent)
        {
            impactTimer = excellent ? 0.36f : 0.2f;
            impactStrength = excellent ? 1f : 0.48f;
            Rigidbody body = ball != null ? ball.GetComponent<Rigidbody>() : null;
            if (body == null || body.linearVelocity.z > -2f || body.linearVelocity.magnitude < 8f)
            {
                contactCompleteCountdown = 1.6f;
                return;
            }

            followedBall = ball;
            followedBody = body;
            hitFollowAge = 0f;
            hitFollowRemaining = excellent ? 5.2f : 4.5f;
            returningFromHit = false;
            contactCompleteCountdown = 0f;
        }

        public void CancelHitFollow(bool immediate = false)
        {
            followedBall = null;
            followedBody = null;
            hitFollowAge = 0f;
            hitFollowRemaining = 0f;
            impactTimer = 0f;
            contactCompleteCountdown = 0f;
            returningFromHit = !immediate;
            if (immediate && labCamera != null)
            {
                labCamera.transform.position = basePosition;
                labCamera.transform.rotation = baseRotation;
                labCamera.fieldOfView = baseFieldOfView;
            }
        }

        private void LateUpdate()
        {
            if (labCamera == null) return;
            if (followedBall != null && followedBody != null)
            {
                hitFollowAge += Time.unscaledDeltaTime;
                hitFollowRemaining -= Time.unscaledDeltaTime;
                if (hitFollowAge < 0.14f)
                {
                    ApplyImpactBeat();
                    return;
                }

                Vector3 ballPosition = followedBall.position;
                float fieldProgress = Mathf.Clamp01(-ballPosition.z / 37f);
                float trailDistance = Mathf.Lerp(7.2f, 10.5f, fieldProgress);
                Vector3 desiredPosition = new Vector3(
                    Mathf.Clamp(ballPosition.x * 0.58f, -24f, 24f),
                    Mathf.Max(3.15f, ballPosition.y + 2.7f),
                    ballPosition.z + trailDistance);
                Vector3 lookPoint = ballPosition
                    + Vector3.ClampMagnitude(followedBody.linearVelocity * 0.11f, 3.2f)
                    + Vector3.up * 0.24f;
                Quaternion desiredRotation = Quaternion.LookRotation(
                    (lookPoint - desiredPosition).normalized,
                    Vector3.up);

                float positionBlend = 1f - Mathf.Exp(-3.6f * Time.unscaledDeltaTime);
                float rotationBlend = 1f - Mathf.Exp(-5.4f * Time.unscaledDeltaTime);
                labCamera.transform.position = Vector3.Lerp(labCamera.transform.position, desiredPosition, positionBlend);
                labCamera.transform.rotation = Quaternion.Slerp(labCamera.transform.rotation, desiredRotation, rotationBlend);
                labCamera.fieldOfView = Mathf.Lerp(labCamera.fieldOfView, 48f, positionBlend);

                bool settled = hitFollowAge > 1.2f
                    && ballPosition.y < 0.18f
                    && followedBody.linearVelocity.magnitude < 1.6f;
                if (hitFollowRemaining <= 0f || settled)
                {
                    followedBall = null;
                    followedBody = null;
                    returningFromHit = true;
                }
                return;
            }

            if (returningFromHit)
            {
                float returnBlend = 1f - Mathf.Exp(-4.2f * Time.unscaledDeltaTime);
                labCamera.transform.position = Vector3.Lerp(labCamera.transform.position, basePosition, returnBlend);
                labCamera.transform.rotation = Quaternion.Slerp(labCamera.transform.rotation, baseRotation, returnBlend);
                labCamera.fieldOfView = Mathf.Lerp(labCamera.fieldOfView, baseFieldOfView, returnBlend);
                if ((labCamera.transform.position - basePosition).sqrMagnitude < 0.0025f)
                {
                    labCamera.transform.position = basePosition;
                    labCamera.transform.rotation = baseRotation;
                    labCamera.fieldOfView = baseFieldOfView;
                    returningFromHit = false;
                    HitFollowCompleted?.Invoke();
                }
                return;
            }

            if (contactCompleteCountdown > 0f)
            {
                contactCompleteCountdown -= Time.unscaledDeltaTime;
                if (contactCompleteCountdown <= 0f)
                {
                    HitFollowCompleted?.Invoke();
                    return;
                }
            }

            if (impactTimer <= 0f)
            {
                labCamera.transform.position = basePosition;
                labCamera.transform.rotation = baseRotation;
                labCamera.fieldOfView = Mathf.Lerp(labCamera.fieldOfView, baseFieldOfView, Time.unscaledDeltaTime * 12f);
                return;
            }

            ApplyImpactBeat();
        }

        private void ApplyImpactBeat()
        {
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
            if (labCamera == null || followedBall != null || returningFromHit) return;

            Vector3 lowerLeft = labCamera.WorldToScreenPoint(new Vector3(-0.43f, 0.6f, 0.15f));
            Vector3 upperRight = labCamera.WorldToScreenPoint(new Vector3(0.43f, 1.5f, 0.15f));
            if (lowerLeft.z <= 0f || upperRight.z <= 0f) return;

            Rect zone = new Rect(
                lowerLeft.x,
                Screen.height - upperRight.y,
                upperRight.x - lowerLeft.x,
                upperRight.y - lowerLeft.y);
            Color previousColor = GUI.color;
            GUI.color = currentView == LabView.Batter
                ? new Color(0.35f, 0.96f, 0.78f, 0.58f)
                : new Color(0.95f, 0.72f, 0.2f, 0.82f);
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

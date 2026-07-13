using BackyardWiffle.PitchLab;
using UnityEngine;

namespace BackyardWiffle.BattingLab
{
    public sealed class BattingLabCameraController : MonoBehaviour
    {
        private enum LabView
        {
            Pitcher,
            Batter
        }

        private static readonly Vector3 PitcherPosition = new Vector3(0f, 1.72f, -13.55f);
        private static readonly Vector3 PitcherLookAt = new Vector3(0f, 1.05f, 0f);
        private static readonly Vector3 BatterPosition = new Vector3(0f, 1.92f, 3.35f);
        private static readonly Vector3 BatterLookAt = new Vector3(0f, 1.22f, -10.5f);

        private Camera labCamera;
        private Renderer[] pitcherRenderers;
        private LabView currentView;

        public void Initialize(Camera camera)
        {
            labCamera = camera;
            GameObject pitcher = GameObject.Find("Prototype Pitcher");
            pitcherRenderers = pitcher != null ? pitcher.GetComponentsInChildren<Renderer>() : new Renderer[0];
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
            labCamera.transform.position = position;
            labCamera.transform.LookAt(target);
            labCamera.fieldOfView = view == LabView.Pitcher ? 52f : 54f;
            foreach (Renderer pitcherRenderer in pitcherRenderers)
            {
                pitcherRenderer.enabled = view == LabView.Batter;
            }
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
            GUI.color = new Color(0.2f, 1f, 0.9f, 0.92f);
            DrawBorder(zone, 3f);
            GUI.Label(new Rect(zone.x, zone.y - 24f, zone.width, 22f), "YOUR ZONE");
            GUI.color = previousColor;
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

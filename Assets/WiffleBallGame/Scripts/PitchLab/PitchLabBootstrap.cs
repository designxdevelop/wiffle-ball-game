using BackyardWiffle.Physics;
using BackyardWiffle.Presentation;
using BackyardWiffle.BattingLab;
using UnityEngine;

namespace BackyardWiffle.PitchLab
{
    public sealed class PitchLabBootstrap : MonoBehaviour
    {
        private bool initialized;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureBootstrapExists()
        {
            if (FindAnyObjectByType<PitchLabBootstrap>() == null)
            {
                new GameObject("Pitch Lab Bootstrap").AddComponent<PitchLabBootstrap>();
            }
        }

        private void Start()
        {
            if (initialized) return;
            initialized = true;

            Transform aimReticle = CreateEnvironment();
            WindField wind = new GameObject("Wind Field").AddComponent<WindField>();
            PitchLabController controller = gameObject.AddComponent<PitchLabController>();
            controller.Initialize(wind, aimReticle);
            BattingLabController batting = gameObject.AddComponent<BattingLabController>();
            batting.Initialize(controller);
            BattingLabCameraController cameras = gameObject.AddComponent<BattingLabCameraController>();
            cameras.Initialize(FindAnyObjectByType<Camera>());
            BattingLabMatchupController matchup = gameObject.AddComponent<BattingLabMatchupController>();
            matchup.Initialize(controller, batting, cameras);
        }

        private static Transform CreateEnvironment()
        {
            RenderSettings.ambientLight = new Color(0.48f, 0.54f, 0.62f);

            GameObject sun = new GameObject("Late Afternoon Sun");
            Light light = sun.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.84f, 0.66f);
            light.intensity = 1.25f;
            sun.transform.rotation = Quaternion.Euler(42f, -28f, 0f);

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Backyard Grass";
            ground.transform.localScale = new Vector3(6f, 1f, 9f);
            ground.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.Create(new Color(0.18f, 0.42f, 0.17f));

            PrototypePlayerVisual.CreatePitcher();

            CreateStrikeZone();
            CreateCamera();
            return CreateAimReticle();
        }

        private static Transform CreateAimReticle()
        {
            GameObject reticle = new GameObject("Aim Reticle");
            reticle.transform.position = new Vector3(0f, 1.05f, 0.08f);

            CreateReticlePiece(reticle.transform, new Vector3(0f, 0f, 0f), new Vector3(0.24f, 0.025f, 0.025f));
            CreateReticlePiece(reticle.transform, new Vector3(0f, 0f, 0f), new Vector3(0.025f, 0.24f, 0.025f));
            return reticle.transform;
        }

        private static void CreateReticlePiece(Transform parent, Vector3 localPosition, Vector3 scale)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "Aim Reticle Piece";
            piece.transform.SetParent(parent, false);
            piece.transform.localPosition = localPosition;
            piece.transform.localScale = scale;
            piece.GetComponent<Collider>().enabled = false;
            piece.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.Create(new Color(0.2f, 1f, 0.9f));
        }

        private static void CreateStrikeZone()
        {
            CreateFramePiece("Strike Zone Left", new Vector3(-0.43f, 1.05f, 0.15f), new Vector3(0.05f, 0.95f, 0.05f));
            CreateFramePiece("Strike Zone Right", new Vector3(0.43f, 1.05f, 0.15f), new Vector3(0.05f, 0.95f, 0.05f));
            CreateFramePiece("Strike Zone Top", new Vector3(0f, 1.5f, 0.15f), new Vector3(0.9f, 0.05f, 0.05f));
            CreateFramePiece("Strike Zone Bottom", new Vector3(0f, 0.6f, 0.15f), new Vector3(0.9f, 0.05f, 0.05f));

            GameObject backstop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backstop.name = "Backstop";
            backstop.transform.position = new Vector3(0f, 1.3f, 4.2f);
            backstop.transform.localScale = new Vector3(2.4f, 2.6f, 0.08f);
            backstop.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.Create(new Color(0.25f, 0.23f, 0.2f));
        }

        private static void CreateFramePiece(string name, Vector3 position, Vector3 scale)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = name;
            piece.transform.position = position;
            piece.transform.localScale = scale;
            piece.GetComponent<Renderer>().sharedMaterial = PrototypeMaterial.Create(new Color(0.95f, 0.78f, 0.14f));
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Pitch Lab Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 52f;
            camera.allowHDR = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.32f, 0.65f, 0.86f);
            cameraObject.transform.position = new Vector3(0f, 1.72f, -13.55f);
            cameraObject.transform.LookAt(new Vector3(0f, 1.05f, 0f));
            cameraObject.AddComponent<AudioListener>();
        }
    }
}

using PlasticBallLab.Physics;
using PlasticBallLab.Presentation;
using PlasticBallLab.BattingLab;
using PlasticBallLab.GameRules;
using PlasticBallLab.Presentation.Audio;
using UnityEngine;

namespace PlasticBallLab.PitchLab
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
            BattingLabCameraController cameras = gameObject.AddComponent<BattingLabCameraController>();
            cameras.Initialize(FindAnyObjectByType<Camera>());
            BattingLabController batting = gameObject.AddComponent<BattingLabController>();
            batting.Initialize(controller);
            BattingLabMatchupController matchup = gameObject.AddComponent<BattingLabMatchupController>();
            matchup.Initialize(controller, batting, cameras);
            GameFeedbackEventHub feedback = new GameFeedbackEventHub();
            controller.PitchThrown += _ => feedback.Publish(new GameFeedbackEvent(GameFeedbackCue.PitchRelease));
            batting.ContactResolved += contact => feedback.Publish(GameFeedbackEvent.FromContact(contact));
            BackyardAudioDirector audio = gameObject.AddComponent<BackyardAudioDirector>();
            audio.Initialize(feedback, new GameAudioSettings(new PlayerPrefsAudioSettingsStore()));
            BackyardGameController game = gameObject.AddComponent<BackyardGameController>();
            game.Initialize(controller, batting, matchup, feedback, audio);
        }

        private static Transform CreateEnvironment()
        {
            Transform aimReticle = BackyardEnvironment.Create();
            PrototypePlayerVisual.CreatePitcher();
            CreateCamera();
            return aimReticle;
        }

        private static void CreateCamera()
        {
            GameObject cameraObject = new GameObject("Pitch Lab Camera");
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 49f;
            camera.allowHDR = true;
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.backgroundColor = new Color(0.46f, 0.69f, 0.82f);
            camera.nearClipPlane = 0.08f;
            camera.farClipPlane = 120f;
            cameraObject.transform.position = new Vector3(2.15f, 1.74f, -14.85f);
            cameraObject.transform.LookAt(new Vector3(0f, 1.05f, 0f));
            cameraObject.AddComponent<AudioListener>();
        }
    }
}

using System.Collections;
using BackyardWiffle.PitchLab;
using UnityEngine;

namespace BackyardWiffle.BattingLab
{
    public sealed class BattingLabMatchupController : MonoBehaviour
    {
        private enum ControlledSide
        {
            Batter,
            Pitcher
        }

        private static readonly PitchKind[] ComputerPitchMix =
        {
            PitchKind.FourSeamFastball,
            PitchKind.Sweeper,
            PitchKind.TwelveSixCurve,
            PitchKind.WiffleRiser,
            PitchKind.SubmarineSlider
        };

        private const float ComputerSwingLeadTime = 0.174f;

        private PitchLabController pitchLab;
        private BattingLabController battingLab;
        private BattingLabCameraController cameras;
        private ControlledSide controlledSide;
        private Coroutine computerPitchRoutine;
        private bool computerSwingArmed;
        private float computerSwingError;
        private bool computerDecisionMade;
        private bool computerWillSwing;
        private float computerSwingCountdown;
        private string computerStatus = "SETTING UP";

        public void Initialize(
            PitchLabController pitchController,
            BattingLabController battingController,
            BattingLabCameraController cameraController)
        {
            pitchLab = pitchController;
            battingLab = battingController;
            cameras = cameraController;
            pitchLab.PitchThrown += OnPitchThrown;
            battingLab.AtBatReset += OnAtBatReset;
            SetControlledSide(ControlledSide.Batter);
        }

        private void OnDestroy()
        {
            if (pitchLab != null) pitchLab.PitchThrown -= OnPitchThrown;
            if (battingLab != null) battingLab.AtBatReset -= OnAtBatReset;
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                SetControlledSide(controlledSide == ControlledSide.Batter
                    ? ControlledSide.Pitcher
                    : ControlledSide.Batter);
            }

            if (controlledSide == ControlledSide.Pitcher && computerSwingArmed)
            {
                TryComputerSwing();
            }
        }

        private void SetControlledSide(ControlledSide side)
        {
            controlledSide = side;
            computerSwingArmed = false;
            computerDecisionMade = false;
            CancelComputerPitch();

            bool playerBats = side == ControlledSide.Batter;
            pitchLab.PlayerInputEnabled = !playerBats;
            battingLab.PlayerInputEnabled = playerBats;
            battingLab.SetComputerAim(Vector2.zero);
            if (playerBats) cameras.ShowBatterView();
            else cameras.ShowPitcherView();

            battingLab.ResetAtBat();
        }

        private void OnPitchThrown(GameObject ball)
        {
            if (controlledSide != ControlledSide.Pitcher) return;

            computerSwingError = SampleTriangular(-0.085f, 0.085f);
            if (Random.value < 0.14f)
                computerSwingError += Random.Range(-0.11f, 0.11f);
            computerDecisionMade = false;
            computerWillSwing = false;
            computerSwingArmed = true;
            computerStatus = "READING PITCH";
        }

        private void TryComputerSwing()
        {
            GameObject ball = pitchLab.ActiveBall;
            if (ball == null) return;

            Rigidbody body = ball.GetComponent<Rigidbody>();
            if (body.linearVelocity.z <= 0.01f) return;

            if (!computerDecisionMade)
            {
                if (body.position.z < -4.5f) return;

                float observedTimeToPlate = (0.12f - body.position.z) / body.linearVelocity.z;
                float perceivedX = body.position.x + body.linearVelocity.x * observedTimeToPlate
                    + SampleTriangular(-0.08f, 0.08f);
                float perceivedY = body.position.y + body.linearVelocity.y * observedTimeToPlate
                    - 4.905f * observedTimeToPlate * observedTimeToPlate
                    + SampleTriangular(-0.09f, 0.09f);
                bool looksLikeStrike = Mathf.Abs(perceivedX) <= 0.49f
                    && perceivedY >= 0.52f
                    && perceivedY <= 1.58f;
                float swingChance = looksLikeStrike ? 0.82f : 0.24f;
                battingLab.SetComputerAim(new Vector2(
                    perceivedX * 0.72f + SampleTriangular(-0.11f, 0.11f),
                    (perceivedY - 1.05f) * 0.78f + SampleTriangular(-0.12f, 0.12f)));
                computerWillSwing = Random.value < swingChance;
                computerDecisionMade = true;
                computerStatus = computerWillSwing ? "SWING COMMITTED" : "TAKE";
                if (!computerWillSwing)
                {
                    computerSwingArmed = false;
                    return;
                }

                computerSwingCountdown = Mathf.Max(
                    0f,
                    observedTimeToPlate - ComputerSwingLeadTime + computerSwingError);
            }

            computerSwingCountdown -= Time.deltaTime;
            if (computerSwingCountdown <= 0f)
            {
                computerSwingArmed = false;
                float swingRoll = Random.value;
                battingLab.Swing(swingRoll < 0.72f
                    ? SwingType.Contact
                    : swingRoll < 0.94f
                        ? SwingType.Power
                        : SwingType.Bunt);
            }
        }

        private void OnAtBatReset()
        {
            computerSwingArmed = false;
            if (controlledSide == ControlledSide.Batter)
            {
                ScheduleComputerPitch();
            }
        }

        private void ScheduleComputerPitch()
        {
            CancelComputerPitch();
            computerPitchRoutine = StartCoroutine(ComputerPitchAfterSet());
        }

        private IEnumerator ComputerPitchAfterSet()
        {
            yield return new WaitForSecondsRealtime(0.85f);
            PitchKind pitch = ComputerPitchMix[Random.Range(0, ComputerPitchMix.Length)];
            bool intendsStrike = Random.value < 0.68f;
            Vector2 intendedAim = intendsStrike
                ? new Vector2(Random.Range(-0.38f, 0.38f), Random.Range(-0.38f, 0.38f))
                : new Vector2(Random.Range(-0.78f, 0.78f), Random.Range(-0.65f, 0.8f));
            Vector2 commandError = new Vector2(
                SampleTriangular(-0.19f, 0.19f),
                SampleTriangular(-0.19f, 0.19f));
            Vector2 aim = intendedAim + commandError;
            float power = Mathf.Clamp(Random.Range(0.64f, 0.84f) + SampleTriangular(-0.035f, 0.035f), 0.62f, 0.88f);
            computerStatus = intendsStrike ? "ATTACKING ZONE" : "TEMPTING CHASE";
            pitchLab.ThrowComputerPitch(pitch, aim, power);
            computerPitchRoutine = null;
        }

        private void CancelComputerPitch()
        {
            if (computerPitchRoutine == null) return;
            StopCoroutine(computerPitchRoutine);
            computerPitchRoutine = null;
        }

        private static float SampleTriangular(float minimum, float maximum)
        {
            float unit = (Random.value + Random.value) * 0.5f;
            return Mathf.Lerp(minimum, maximum, unit);
        }

        private void OnGUI()
        {
            float panelX = Screen.width * 0.5f - 155f;
            GUI.Box(new Rect(panelX, 18f, 310f, 104f), "CONTROL A SIDE  [TAB TO SWITCH]");

            bool batting = controlledSide == ControlledSide.Batter;
            GUI.enabled = !batting;
            if (GUI.Button(new Rect(panelX + 12f, 48f, 136f, 30f), "BATTER"))
                SetControlledSide(ControlledSide.Batter);
            GUI.enabled = batting;
            if (GUI.Button(new Rect(panelX + 162f, 48f, 136f, 30f), "PITCHER"))
                SetControlledSide(ControlledSide.Pitcher);
            GUI.enabled = true;

            if (controlledSide == ControlledSide.Pitcher)
                GUI.Label(new Rect(panelX + 74f, 92f, 220f, 22f), $"CPU BATTER: {computerStatus}");
            else
                GUI.Label(new Rect(panelX + 74f, 92f, 220f, 22f), $"CPU PITCHER: {computerStatus}");
        }
    }
}

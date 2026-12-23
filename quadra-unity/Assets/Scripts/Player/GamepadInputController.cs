using UnityEngine;

namespace Quadra
{
    /// <summary>
    /// FIFA-style gamepad layout using Unity's legacy Input Manager.
    /// Axis names are configurable because trigger/right-stick mappings vary by device.
    /// </summary>
    public class GamepadInputController : MonoBehaviour
    {
        [SerializeField] private PlayerTeamController teamController;
        [SerializeField] private GameFlowController gameFlow;
        [Header("Analógicos")]
        [SerializeField] private string horizontalAxis = "Horizontal";
        [SerializeField] private string verticalAxis = "Vertical";
        [SerializeField] private string rightHorizontalAxis = "Joy1 Axis 3";
        [SerializeField] private string rightVerticalAxis = "Joy1 Axis 4";
        [Header("Gatilhos")]
        [SerializeField] private string leftTriggerAxis = "Joy1 Axis 8";
        [SerializeField] private string rightTriggerAxis = "Joy1 Axis 9";
        [SerializeField, Range(0f, 0.5f)] private float stickDeadzone = 0.16f;
        [SerializeField, Range(0.1f, 0.9f)] private float triggerThreshold = 0.25f;
        [SerializeField, Range(0.2f, 0.95f)] private float skillMoveThreshold = 0.62f;

        private bool sprintHeld;
        private bool shieldHeld;
        private bool skillWasActive;

        private void Update()
        {
            if (!teamController) return;

            Vector2 move = ReadStick(horizontalAxis, verticalAxis);
            teamController.SetGamepadMovement(move);

            // LB is the classic player-switch modifier; Y remains a quick switch.
            if (Input.GetKeyDown(KeyCode.JoystickButton4)) teamController.SelectNearestToBall();
            if (Input.GetKeyDown(KeyCode.JoystickButton3)) teamController.CyclePlayer();

            PlayerActions actions = teamController.ActiveActions;
            if (!actions) return;

            // Face buttons: A pass, B tackle, X shot, Y quick player switch.
            if (Input.GetKeyDown(KeyCode.JoystickButton0)) actions.Pass();
            if (Input.GetKeyDown(KeyCode.JoystickButton1)) actions.Tackle();
            if (Input.GetKeyDown(KeyCode.JoystickButton2)) actions.Shoot();
            if (Input.GetKeyDown(KeyCode.JoystickButton5)) actions.BodyChallenge(); // RB

            // LT protects the ball; RT is the sustained sprint trigger.
            bool nextShield = ReadTrigger(leftTriggerAxis) >= triggerThreshold;
            if (nextShield) actions.BeginShield();
            else if (shieldHeld) actions.EndShield();
            shieldHeld = nextShield;

            bool nextSprint = ReadTrigger(rightTriggerAxis) >= triggerThreshold;
            if (nextSprint) actions.BeginSprint();
            else if (sprintHeld) actions.EndSprint();
            sprintHeld = nextSprint;

            // A deliberate right-stick flick requests a skill move. Horizontal
            // direction selects the cut side; vertical flicks use the last side.
            Vector2 skill = ReadStick(rightHorizontalAxis, rightVerticalAxis);
            bool skillActive = skill.magnitude >= skillMoveThreshold;
            if (skillActive && !skillWasActive)
                actions.Feint(Mathf.Abs(skill.x) > 0.2f ? Mathf.Sign(skill.x) : 0f);
            skillWasActive = skillActive;

            if (Input.GetKeyDown(KeyCode.JoystickButton6)) actions.Feint(); // Back/Select fallback
            if (Input.GetKeyDown(KeyCode.JoystickButton7) && gameFlow)
                gameFlow.TogglePause(); // Start/Options
        }

        private Vector2 ReadStick(string xAxis, string yAxis)
        {
            Vector2 value = new Vector2(SafeGetAxis(xAxis), SafeGetAxis(yAxis));
            if (value.magnitude < stickDeadzone) return Vector2.zero;
            return Vector2.ClampMagnitude(value, 1f);
        }

        private float ReadTrigger(string axis)
        {
            float value = SafeGetAxis(axis);
            // Drivers expose triggers either as 0..1 or -1..1.
            return Mathf.Clamp01(value < 0f ? (value + 1f) * 0.5f : value);
        }

        private float SafeGetAxis(string axisName)
        {
            if (string.IsNullOrEmpty(axisName)) return 0f;
            try { return Input.GetAxisRaw(axisName); }
            catch (UnityException) { return 0f; }
        }

        private void OnDisable()
        {
            if (teamController) teamController.ClearGamepadMovement();
            PlayerActions actions = teamController ? teamController.ActiveActions : null;
            if (actions)
            {
                actions.EndSprint();
                actions.EndShield();
            }
            sprintHeld = false;
            shieldHeld = false;
            skillWasActive = false;
        }
    }
}
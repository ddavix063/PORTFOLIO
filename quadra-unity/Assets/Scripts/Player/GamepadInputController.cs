using UnityEngine;

namespace Quadra
{
    /// <summary>
    /// Optional legacy-Input-Manager gamepad layer. It runs beside the touch HUD:
    /// left stick/axes move, face/shoulder buttons trigger actions.
    /// </summary>
    public class GamepadInputController : MonoBehaviour
    {
        [SerializeField] private PlayerTeamController teamController;
        [SerializeField] private GameFlowController gameFlow;
        [SerializeField] private string horizontalAxis = "Horizontal";
        [SerializeField] private string verticalAxis = "Vertical";
        [SerializeField, Range(0f, 0.5f)] private float stickDeadzone = 0.16f;

        private bool sprintHeld;
        private bool shieldHeld;

        private void Update()
        {
            if (!teamController) return;

            Vector2 move = new Vector2(
                SafeGetAxis(horizontalAxis),
                SafeGetAxis(verticalAxis));
            if (move.magnitude < stickDeadzone) move = Vector2.zero;
            else move = Vector2.ClampMagnitude(move, 1f);
            teamController.SetGamepadMovement(move);

            PlayerActions actions = teamController.ActiveActions;
            if (!actions) return;

            // Standard Xbox-style layout. On other controllers, button names can
            // differ by platform/driver; the bindings are kept in one place.
            if (Input.GetKeyDown(KeyCode.JoystickButton0)) actions.Pass();       // A / Cross
            if (Input.GetKeyDown(KeyCode.JoystickButton1)) actions.Tackle();     // B / Circle
            if (Input.GetKeyDown(KeyCode.JoystickButton2)) actions.Shoot();      // X / Square
            if (Input.GetKeyDown(KeyCode.JoystickButton3)) teamController.CyclePlayer(); // Y / Triangle
            if (Input.GetKeyDown(KeyCode.JoystickButton5)) actions.BodyChallenge(); // RB / R1
            if (Input.GetKeyDown(KeyCode.JoystickButton6)) actions.Feint();      // Back / Select
            if (Input.GetKeyDown(KeyCode.JoystickButton7) && gameFlow)
                gameFlow.TogglePause();                                        // Start / Options

            bool nextShield = Input.GetKey(KeyCode.JoystickButton4);             // LB / L1
            if (nextShield != shieldHeld)
            {
                shieldHeld = nextShield;
                if (shieldHeld) actions.BeginShield();
                else actions.EndShield();
            }

            bool nextSprint = Input.GetKey(KeyCode.JoystickButton8);              // L3
            if (nextSprint != sprintHeld)
            {
                sprintHeld = nextSprint;
                if (sprintHeld) actions.BeginSprint();
                else actions.EndSprint();
            }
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
        }
    }
}

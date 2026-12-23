using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Quadra
{
    /// <summary>
    /// Context-sensitive football gamepad layout inspired by EA SPORTS FC.
    /// Xbox button indices are the common XInput layout; axis names are configurable.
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
        [SerializeField, Range(0.3f, 1.5f)] private float shotChargeDuration = 0.9f;

        private bool sprintHeld;
        private bool shieldHeld;
        private bool containHeld;
        private bool finesseHeld;
        private bool shotChargeActive;
        private bool shotChargeFinesse;
        private float shotChargeStartedAt;
        private PlayerActions shotChargePlayer;
        private bool skillWasActive;
        private bool aButtonHeld;
        private bool usingInputSystemPad;

        private void Update()
        {
            if (!teamController) return;
            if (Time.timeScale <= 0f)
            {
                ReleaseHeldControls();
#if ENABLE_INPUT_SYSTEM
                Gamepad pausedPad = Gamepad.current;
                if (pausedPad != null && pausedPad.startButton.wasPressedThisFrame && gameFlow)
                    gameFlow.Resume();
                else if (pausedPad == null && Input.GetKeyDown(KeyCode.JoystickButton7) && gameFlow)
                    gameFlow.Resume();
#else
                if (Input.GetKeyDown(KeyCode.JoystickButton7) && gameFlow)
                    gameFlow.Resume();
#endif
                return;
            }

            PlayerActions actions = teamController.ActiveActions;
            bool hasBall = actions && actions.HasPossession;
            if (shotChargeActive)
            {
                if (actions == shotChargePlayer && actions.HasPossession)
                {
                    float heldCharge = Mathf.Clamp01((Time.time - shotChargeStartedAt) / shotChargeDuration);
                    actions.UpdateShotCharge(heldCharge);
                }
                else
                {
                    if (shotChargePlayer) shotChargePlayer.CancelShotCharge();
                    shotChargeActive = false;
                    shotChargeFinesse = false;
                    shotChargePlayer = null;
                }
            }
#if ENABLE_INPUT_SYSTEM
            Gamepad currentPad = Gamepad.current;
            if (currentPad != null)
            {
                usingInputSystemPad = true;
                ProcessInputSystem(currentPad, actions, hasBall);
                return;
            }
            if (usingInputSystemPad)
            {
                ReleaseHeldControls();
                usingInputSystemPad = false;
            }
#endif
            Vector2 move = ReadStick(horizontalAxis, verticalAxis);
            teamController.SetGamepadMovement(move);
            if (Input.GetKeyDown(KeyCode.JoystickButton4))
            {
                if (hasBall) teamController.TriggerAttackingRun(); // LB: send a teammate on an attacking run
                else
                {
                    teamController.SelectNearestToBall(); // LB: switch to nearest defender
                    actions = teamController.ActiveActions;
                    hasBall = actions && actions.HasPossession;
                }
            }
            if (!actions) return;

            // A: short pass in possession; hold to contain/jockey when defending.
            if (Input.GetKeyDown(KeyCode.JoystickButton0))
            {
                if (hasBall) actions.Pass();
                else actions.BeginContain();
            }
            if (Input.GetKeyUp(KeyCode.JoystickButton0)
                || (hasBall && Input.GetKey(KeyCode.JoystickButton0)))
                actions.EndContain();

            // B: normal shot with possession, standing tackle without it.
            if (Input.GetKeyDown(KeyCode.JoystickButton1))
            {
                if (hasBall)
                {
                    shotChargeActive = true;
                    shotChargeStartedAt = Time.time;
                    shotChargeFinesse = finesseHeld;
                    shotChargePlayer = actions;
                    actions.BeginShotCharge(shotChargeFinesse);
                }
                else actions.Tackle();
            }
            if (Input.GetKeyUp(KeyCode.JoystickButton1) && shotChargeActive)
            {
                float charge = Mathf.Clamp01((Time.time - shotChargeStartedAt) / shotChargeDuration);
                if (actions == shotChargePlayer && actions.HasPossession)
                    actions.ShootCharged(charge, shotChargeFinesse || finesseHeld);
                if (shotChargePlayer) shotChargePlayer.CancelShotCharge();
                shotChargeActive = false;
                shotChargeFinesse = false;
                shotChargePlayer = null;
            }

            // X: lob pass/cross in attack; sliding tackle in defence.
            if (Input.GetKeyDown(KeyCode.JoystickButton2))
            {
                if (hasBall) actions.LobPass();
                else actions.SlideTackle();
            }

            // Y: through ball in attack; cycle controlled defender when defending.
            if (Input.GetKeyDown(KeyCode.JoystickButton3))
            {
                if (hasBall) actions.ThroughPass();
                else
                {
                    teamController.CyclePlayer();
                    actions = teamController.ActiveActions;
                    hasBall = actions && actions.HasPossession;
                }
            }

            // RB modifies finesse shots in attack and starts second-man pressure in defence.
            if (Input.GetKeyDown(KeyCode.JoystickButton5))
            {
                finesseHeld = hasBall;
                if (shotChargeActive) shotChargeFinesse = true;
                if (!hasBall)
                {
                    actions.BodyChallenge();
                    teamController.SetSecondManPress(true);
                }
            }
            if (Input.GetKeyUp(KeyCode.JoystickButton5))
            {
                finesseHeld = false;
                teamController.SetSecondManPress(false);
            }

            // LT protects possession; while defending it activates a compact jockey stance.
            bool nextShield = ReadTrigger(leftTriggerAxis) >= triggerThreshold;
            if (nextShield && hasBall) actions.BeginShield();
            else if (nextShield) actions.BeginContain();
            else
            {
                if (shieldHeld) actions.EndShield();
                if (containHeld) actions.EndContain();
            }
            shieldHeld = nextShield && hasBall;
            containHeld = nextShield && !hasBall;

            bool nextSprint = ReadTrigger(rightTriggerAxis) >= triggerThreshold;
            if (nextSprint) actions.BeginSprint();
            else if (sprintHeld) actions.EndSprint();
            sprintHeld = nextSprint;

            // Right-stick flick: directional skill move while in possession.
            Vector2 skill = ReadStick(rightHorizontalAxis, rightVerticalAxis);
            bool skillActive = skill.magnitude >= skillMoveThreshold;
            if (skillActive && !skillWasActive)
            {
                if (hasBall) actions.Feint(Mathf.Abs(skill.x) > 0.2f ? Mathf.Sign(skill.x) : 0f);
                else teamController.SelectPlayerInDirection(skill);
            }
            skillWasActive = skillActive;

            if (Input.GetKeyDown(KeyCode.JoystickButton6) && hasBall)
                actions.Feint(); // Back/Select fallback
            if (Input.GetKeyDown(KeyCode.JoystickButton7) && gameFlow)
                gameFlow.TogglePause(); // Start/Options
        }

#if ENABLE_INPUT_SYSTEM
        private void ProcessInputSystem(Gamepad pad, PlayerActions actions, bool hasBall)
        {
            teamController.SetGamepadMovement(pad.leftStick.ReadValue());

            if (pad.leftShoulder.wasPressedThisFrame)
            {
                if (hasBall) teamController.TriggerAttackingRun();
                else
                {
                    teamController.SelectNearestToBall();
                    actions = teamController.ActiveActions;
                    hasBall = actions && actions.HasPossession;
                }
            }

            if (actions)
            {
                if (pad.buttonSouth.wasPressedThisFrame && hasBall) actions.Pass();
                bool aPressed = pad.buttonSouth.isPressed;
                if (aPressed && !hasBall) actions.BeginContain();
                if (aButtonHeld && (hasBall || !aPressed)) actions.EndContain();
                aButtonHeld = aPressed && !hasBall;

                if (pad.buttonEast.wasPressedThisFrame)
                {
                    if (hasBall)
                    {
                        shotChargeActive = true;
                        shotChargeStartedAt = Time.time;
                        shotChargeFinesse = pad.rightShoulder.isPressed;
                        shotChargePlayer = actions;
                        actions.BeginShotCharge(shotChargeFinesse);
                    }
                    else actions.Tackle();
                }
                if (pad.buttonEast.wasReleasedThisFrame && shotChargeActive)
                {
                    float charge = Mathf.Clamp01((Time.time - shotChargeStartedAt) / shotChargeDuration);
                    if (actions == shotChargePlayer && actions.HasPossession)
                        actions.ShootCharged(charge, shotChargeFinesse || pad.rightShoulder.isPressed);
                    if (shotChargePlayer) shotChargePlayer.CancelShotCharge();
                    shotChargeActive = false;
                    shotChargeFinesse = false;
                    shotChargePlayer = null;
                }

                if (pad.buttonWest.wasPressedThisFrame)
                {
                    if (hasBall) actions.LobPass();
                    else actions.SlideTackle();
                }

                if (pad.buttonNorth.wasPressedThisFrame)
                {
                    if (hasBall) actions.ThroughPass();
                    else
                    {
                        teamController.CyclePlayer();
                        actions = teamController.ActiveActions;
                        hasBall = actions && actions.HasPossession;
                    }
                }

                if (pad.rightShoulder.wasPressedThisFrame)
                {
                    finesseHeld = hasBall;
                    if (shotChargeActive) shotChargeFinesse = true;
                    if (!hasBall) actions.BodyChallenge();
                }
                if (!pad.rightShoulder.isPressed)
                {
                    finesseHeld = false;
                    teamController.SetSecondManPress(false);
                }
                else if (!hasBall)
                {
                    teamController.SetSecondManPress(true);
                }

                float leftTrigger = pad.leftTrigger.ReadValue();
                bool nextShield = leftTrigger >= triggerThreshold;
                if (nextShield && hasBall) actions.BeginShield();
                else if (nextShield) actions.BeginContain();
                else
                {
                    if (shieldHeld) actions.EndShield();
                    if (containHeld) actions.EndContain();
                }
                shieldHeld = nextShield && hasBall;
                containHeld = nextShield && !hasBall;

                bool nextSprint = pad.rightTrigger.ReadValue() >= triggerThreshold;
                if (nextSprint) actions.BeginSprint();
                else if (sprintHeld) actions.EndSprint();
                sprintHeld = nextSprint;

                Vector2 skill = pad.rightStick.ReadValue();
                bool skillActive = skill.magnitude >= skillMoveThreshold;
                if (skillActive && !skillWasActive)
                {
                    if (hasBall) actions.Feint(Mathf.Abs(skill.x) > 0.2f ? Mathf.Sign(skill.x) : 0f);
                    else teamController.SelectPlayerInDirection(skill);
                }
                skillWasActive = skillActive;

                if (pad.selectButton.wasPressedThisFrame && hasBall) actions.Feint();
            }

            if (pad.startButton.wasPressedThisFrame && gameFlow)
                gameFlow.TogglePause();
        }
#endif

        private Vector2 ReadStick(string xAxis, string yAxis)
        {
            Vector2 value = new Vector2(SafeGetAxis(xAxis), SafeGetAxis(yAxis));
            if (value.magnitude < stickDeadzone) return Vector2.zero;
            return Vector2.ClampMagnitude(value, 1f);
        }

        private float ReadTrigger(string axis)
        {
            float value = SafeGetAxis(axis);
            return Mathf.Clamp01(value < 0f ? (value + 1f) * 0.5f : value);
        }

        private float SafeGetAxis(string axisName)
        {
            if (string.IsNullOrEmpty(axisName)) return 0f;
            try { return Input.GetAxisRaw(axisName); }
            catch (UnityException) { return 0f; }
        }

        private void ReleaseHeldControls()
        {
            if (teamController) teamController.ClearGamepadMovement();
            PlayerActions actions = teamController ? teamController.ActiveActions : null;
            if (actions)
            {
                actions.EndSprint();
                actions.EndShield();
                actions.EndContain();
            }
            if (shotChargePlayer) shotChargePlayer.CancelShotCharge();
            if (teamController) teamController.SetSecondManPress(false);
            sprintHeld = false;
            shieldHeld = false;
            containHeld = false;
            finesseHeld = false;
            shotChargeActive = false;
            shotChargeFinesse = false;
            shotChargePlayer = null;
            aButtonHeld = false;
            skillWasActive = false;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ReleaseHeldControls();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ReleaseHeldControls();
        }

        private void OnDisable()
        {
            ReleaseHeldControls();
            usingInputSystemPad = false;
        }
    }
}
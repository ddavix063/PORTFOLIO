using UnityEngine;

namespace Quadra
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private TouchStick movementStick;
        [SerializeField] private Transform cameraTransform;
        [SerializeField] private float moveSpeed = 6.2f;
        private float teamPaceMultiplier = 1f;
        [SerializeField] private float turnSpeed = 14f;
        [SerializeField] private float gravity = -22f;

        private CharacterController controller;
        private Vector3 verticalVelocity;
        private Vector2 externalInput;
        private Vector2 gamepadInput;
        private Vector3 externalWorldDirection;
        private bool useWorldDirection;
        private bool shielding;
        [SerializeField, Range(0.3f, 0.8f)] private float shieldMoveMultiplier = 0.58f;
        [SerializeField, Range(1.1f, 1.6f)] private float sprintSpeedMultiplier = 1.34f;
        [SerializeField, Min(1f)] private float staminaDrainPerSecond = 27f;
        [SerializeField, Min(1f)] private float staminaRecoveryPerSecond = 19f;
        [SerializeField, Min(0f)] private float staminaRecoveryDelay = 0.65f;
        [SerializeField, Range(1f, 30f)] private float sprintUnlockThreshold = 22f;
        [SerializeField, Range(0f, 20f)] private float sprintMinimumThreshold = 8f;
        private float stamina = 100f;
        private float staminaRecoveryAt;
        private bool sprintRequested;
        private bool sprintLocked;
        private Vector3 facingOverrideDirection;
        private float facingOverrideUntil;
        private Vector3 feintDirection;
        private float feintEndsAt;
        private bool containMode;
        private Vector3 slideDirection;
        private float slideEndsAt;
        private Vector3 staggerVelocity;
        private float staggerEndsAt;
        private float staggerStartedAt;
        private float staggerDuration;
        private float actionCarryUntil;
        [SerializeField, Range(0f, 0.8f)] private float staggerControlLoss = 0.42f;
        [SerializeField, Range(0.05f, 0.3f)] private float actionCarryDuration = 0.16f;
        [SerializeField, Range(1f, 1.15f)] private float actionCarrySpeed = 1.07f;
        [SerializeField, Range(2f, 18f)] private float staggerRecoverySpeed = 9f;
        [SerializeField, Range(0.15f, 0.5f)] private float slideDuration = 0.28f;
        [SerializeField, Range(1f, 4f)] private float slideLungeStrength = 2.4f;
        [SerializeField, Range(0.2f, 0.6f)] private float feintDuration = 0.28f;
        [SerializeField, Range(0.4f, 1.2f)] private float feintSteerStrength = 0.82f;
        [SerializeField, Range(1f, 1.5f)] private float feintSpeedMultiplier = 1.18f;

        public Vector3 MoveDirection { get; private set; }
        public bool HasMoveInput => MoveDirection.sqrMagnitude > 0.02f;
        public bool IsShielding => shielding;
        public bool IsSprinting { get; private set; }
        // Normalized planar displacement measured after CharacterController.Move.
        // Animation therefore follows actual movement, not only requested input.
        public float ActualSpeedNormalized
        {
            get
            {
                if (!controller) return 0f;
                float referenceSpeed = moveSpeed * teamPaceMultiplier
                    * (IsSprinting ? sprintSpeedMultiplier : 1f);
                if (referenceSpeed <= 0.01f) return 0f;
                float planarSpeed = Vector3.ProjectOnPlane(controller.velocity, Vector3.up).magnitude;
                return Mathf.Clamp01(planarSpeed / referenceSpeed);
            }
        }
        public bool IsStaggered => Time.time < staggerEndsAt || staggerVelocity.sqrMagnitude > 0.04f;
        public float StaggerNormalized => staggerDuration > 0f && Time.time < staggerEndsAt
            ? Mathf.Clamp01((staggerEndsAt - Time.time) / staggerDuration) : 0f;
        public float StaminaNormalized => stamina / 100f;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (!cameraTransform && Camera.main) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            Vector3 desired;
            if (useWorldDirection)
            {
                desired = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(externalWorldDirection, Vector3.up), 1f);
            }
            else
            {
                // Touch remains primary while the virtual stick is actively used.
                // A physical controller remains available whenever touch is idle.
                Vector2 touchInput = movementStick ? movementStick.Value : Vector2.zero;
                Vector2 input = touchInput.sqrMagnitude > 0.0025f
                    ? touchInput
                    : (gamepadInput.sqrMagnitude > 0.0025f ? gamepadInput : externalInput);
                Vector3 forward = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized : Vector3.forward;
                Vector3 right = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized : Vector3.right;
                desired = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
            }

            bool feintActive = Time.time < feintEndsAt;
            bool sliding = Time.time < slideEndsAt;
            if (sliding)
                desired = Vector3.ClampMagnitude(desired * 0.35f + slideDirection * 0.85f, 1f);
            else if (feintActive)
                desired = Vector3.ClampMagnitude(desired + feintDirection * feintSteerStrength, 1f);
            else
                feintDirection = Vector3.zero;

            float staggerProgress = staggerDuration > 0f
                ? Mathf.Clamp01((Time.time - staggerStartedAt) / staggerDuration) : 1f;
            float steeringFactor = IsStaggered
                ? Mathf.Lerp(1f - staggerControlLoss, 1f, staggerProgress) : 1f;
            desired *= steeringFactor;

            MoveDirection = desired;
            Vector3 facingDirection = desired.sqrMagnitude > 0.001f
                ? desired
                : Time.time < facingOverrideUntil ? facingOverrideDirection : Vector3.zero;
            if (facingDirection.sqrMagnitude > 0.001f)
            {
                Quaternion target = Quaternion.LookRotation(facingDirection, Vector3.up);
                float effectiveTurnSpeed = shielding ? turnSpeed * 0.72f : turnSpeed;
                if (containMode) effectiveTurnSpeed *= 1.18f;
                if (sliding) effectiveTurnSpeed *= 0.35f;
                float turnBlend = 1f - Mathf.Exp(-effectiveTurnSpeed * Time.deltaTime);
                transform.rotation = Quaternion.Slerp(transform.rotation, target, turnBlend);
            }

            UpdateStamina(desired.sqrMagnitude > 0.02f);
            if (controller.isGrounded && verticalVelocity.y < 0f) verticalVelocity.y = -2f;
            verticalVelocity.y += gravity * Time.deltaTime;
            float movementMultiplier = shielding ? shieldMoveMultiplier
                : (IsSprinting ? sprintSpeedMultiplier : (feintActive ? feintSpeedMultiplier
                    : Time.time < actionCarryUntil
                        ? Mathf.Lerp(1f, actionCarrySpeed,
                            Mathf.Clamp01((actionCarryUntil - Time.time) / actionCarryDuration))
                        : 1f));
            if (containMode) movementMultiplier *= 0.78f;
            if (sliding) movementMultiplier = Mathf.Max(movementMultiplier, slideLungeStrength);
            Vector3 staggerMovement = staggerVelocity;
            controller.Move((desired * moveSpeed * teamPaceMultiplier * movementMultiplier
                + staggerMovement + verticalVelocity) * Time.deltaTime);
            staggerVelocity = Vector3.MoveTowards(staggerVelocity, Vector3.zero,
                staggerRecoverySpeed * Time.deltaTime);
            if (Time.time >= staggerEndsAt && staggerVelocity.sqrMagnitude < 0.04f)
            {
                staggerVelocity = Vector3.zero;
                staggerDuration = 0f;
            }
        }

        private void UpdateStamina(bool hasMovementInput)
        {
            if (sprintLocked && stamina >= sprintUnlockThreshold) sprintLocked = false;

            bool activelySprinting = sprintRequested && !shielding && !containMode && !sprintLocked
                && stamina > sprintMinimumThreshold && hasMovementInput;
            IsSprinting = activelySprinting;

            if (activelySprinting)
            {
                stamina = Mathf.Max(0f, stamina - staminaDrainPerSecond * Time.deltaTime);
                staminaRecoveryAt = Time.time + staminaRecoveryDelay;
                if (stamina <= sprintMinimumThreshold)
                {
                    sprintLocked = true;
                    IsSprinting = false;
                }
            }
            else if (Time.time >= staminaRecoveryAt)
            {
                stamina = Mathf.Min(100f, stamina + staminaRecoveryPerSecond * Time.deltaTime);
            }
        }

        public bool PerformFeint(Vector3 movementDirection, float sideSign)
        {
            if (shielding || IsSprinting || Time.time < feintEndsAt) return false;
            Vector3 forward = movementDirection.sqrMagnitude > 0.02f ? movementDirection.normalized : transform.forward;
            Vector3 lateral = Vector3.Cross(Vector3.up, forward).normalized * Mathf.Sign(sideSign);
            feintDirection = lateral;
            feintEndsAt = Time.time + feintDuration;
            return true;
        }

        public void FaceDirection(Vector3 direction, float duration = 0.28f)
        {
            Vector3 horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (horizontal.sqrMagnitude < 0.001f) return;
            facingOverrideDirection = horizontal.normalized;
            facingOverrideUntil = Time.time + Mathf.Max(0f, duration);
        }

        public void SetSprinting(bool value)
        {
            sprintRequested = value;
            if (!value)
            {
                IsSprinting = false;
                staminaRecoveryAt = Time.time + staminaRecoveryDelay;
            }
            else if (shielding || containMode || sprintLocked || stamina <= sprintMinimumThreshold)
            {
                sprintRequested = false;
            }
        }

        public void EndSprintWithCarry()
        {
            bool wasSprinting = IsSprinting;
            SetSprinting(false);
            if (wasSprinting && !shielding && MoveDirection.sqrMagnitude > 0.08f)
                actionCarryUntil = Time.time + actionCarryDuration;
        }

        public void SetShielding(bool value)
        {
            if (value && !shielding) SetSprinting(false);
            shielding = value;
        }

        public void SetContainMode(bool value)
        {
            if (value && !containMode) SetSprinting(false);
            containMode = value;
        }

        public bool BeginSlideLunge(Vector3 direction)
        {
            if (shielding || Time.time < slideEndsAt) return false;
            Vector3 horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (horizontal.sqrMagnitude < 0.01f) horizontal = transform.forward;
            slideDirection = horizontal.normalized;
            slideEndsAt = Time.time + slideDuration;
            feintDirection = Vector3.zero;
            feintEndsAt = 0f;
            SetSprinting(false);
            SetShielding(false);
            return true;
        }

        // Resistance depends on whether contact arrives against the player's braced front.
        private float GetContactResistance(Vector3 pushDirection)
        {
            PlayerActions actions = GetComponent<PlayerActions>();
            if (!actions || !actions.IsShielding) return 1f;
            Vector3 incoming = -Vector3.ProjectOnPlane(pushDirection, Vector3.up).normalized;
            float frontImpact = Mathf.Clamp01(Vector3.Dot(transform.forward, incoming));
            return Mathf.Lerp(0.88f, 0.42f, frontImpact);
        }

        public void ApplyContactPush(Vector3 direction, float distance)
        {
            if (!controller || !controller.enabled || direction.sqrMagnitude < 0.001f || distance <= 0f) return;
            Vector3 horizontal = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
            controller.Move(horizontal * distance * GetContactResistance(horizontal));
        }

        public void ApplyStagger(Vector3 direction, float strength, float duration)
        {
            if (!controller || !controller.enabled || strength <= 0f || duration <= 0f) return;
            Vector3 horizontal = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (horizontal.sqrMagnitude < 0.001f) horizontal = -transform.forward;
            horizontal.Normalize();

            float resistance = GetContactResistance(horizontal);
            float appliedStrength = strength * resistance;
            staggerVelocity = Vector3.ClampMagnitude(
                staggerVelocity + horizontal * appliedStrength, 4.5f);
            staggerStartedAt = Time.time;
            staggerDuration = Mathf.Max(staggerDuration, duration);
            staggerEndsAt = Mathf.Max(staggerEndsAt, Time.time + duration);
            SetSprinting(false);
        }

        public void SetTeamPace(int paceRating)
        {
            teamPaceMultiplier = Mathf.Lerp(0.82f, 1.18f, Mathf.Clamp01(paceRating / 99f));
        }

        public void SetInput(Vector2 input)
        {
            useWorldDirection = false;
            externalInput = Vector2.ClampMagnitude(input, 1f);
        }

        public void SetGamepadInput(Vector2 input)
        {
            useWorldDirection = false;
            gamepadInput = Vector2.ClampMagnitude(input, 1f);
        }

        public void SetWorldDirection(Vector3 direction)
        {
            useWorldDirection = true;
            externalWorldDirection = Vector3.ClampMagnitude(direction, 1f);
        }

        public void SetMovementStick(TouchStick stick)
        {
            movementStick = stick;
            if (stick)
            {
                useWorldDirection = false;
                externalInput = Vector2.zero;
                externalWorldDirection = Vector3.zero;
            }
        }

        public void ResetTo(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            verticalVelocity = Vector3.zero;
            shielding = false;
            sprintRequested = false;
            IsSprinting = false;
            stamina = 100f;
            sprintLocked = false;
            staminaRecoveryAt = Time.time;
            feintDirection = Vector3.zero;
            feintEndsAt = 0f;
            containMode = false;
            slideDirection = Vector3.zero;
            slideEndsAt = 0f;
            staggerVelocity = Vector3.zero;
            staggerEndsAt = 0f;
            staggerStartedAt = 0f;
            staggerDuration = 0f;
            facingOverrideDirection = Vector3.zero;
            facingOverrideUntil = 0f;
            actionCarryUntil = 0f;
            feintDirection = Vector3.zero;
            externalInput = Vector2.zero;
            gamepadInput = Vector2.zero;
            externalWorldDirection = Vector3.zero;
            useWorldDirection = false;
        }
    }
}
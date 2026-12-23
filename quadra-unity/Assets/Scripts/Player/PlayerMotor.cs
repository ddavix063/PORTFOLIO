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
        private Vector3 externalWorldDirection;
        private bool useWorldDirection;
        private bool shielding;
        [SerializeField, Range(0.3f, 0.8f)] private float shieldMoveMultiplier = 0.58f;

        public Vector3 MoveDirection { get; private set; }
        public bool HasMoveInput => MoveDirection.sqrMagnitude > 0.02f;
        public bool IsShielding => shielding;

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
                Vector2 input = movementStick ? movementStick.Value : externalInput;
#if UNITY_EDITOR || UNITY_STANDALONE
                if (!movementStick)
                    input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#endif
                Vector3 forward = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized : Vector3.forward;
                Vector3 right = cameraTransform ? Vector3.ProjectOnPlane(cameraTransform.right, Vector3.up).normalized : Vector3.right;
                desired = Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
            }

            MoveDirection = desired;
            if (desired.sqrMagnitude > 0.001f)
            {
                Quaternion target = Quaternion.LookRotation(desired, Vector3.up);
                float effectiveTurnSpeed = shielding ? turnSpeed * 0.72f : turnSpeed;
                transform.rotation = Quaternion.Slerp(transform.rotation, target, effectiveTurnSpeed * Time.deltaTime);
            }

            if (controller.isGrounded && verticalVelocity.y < 0f) verticalVelocity.y = -2f;
            verticalVelocity.y += gravity * Time.deltaTime;
            float movementMultiplier = shielding ? shieldMoveMultiplier : 1f;
            controller.Move((desired * moveSpeed * teamPaceMultiplier * movementMultiplier + verticalVelocity) * Time.deltaTime);
        }

        public void SetShielding(bool value)
        {
            shielding = value;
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
            externalInput = Vector2.zero;
            externalWorldDirection = Vector3.zero;
            useWorldDirection = false;
        }
    }
}
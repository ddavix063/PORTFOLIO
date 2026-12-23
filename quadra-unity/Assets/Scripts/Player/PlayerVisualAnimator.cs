using UnityEngine;

namespace Quadra
{
    /// <summary>Procedural placeholder animation for the generated low-poly player model.</summary>
    public class PlayerVisualAnimator : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private float runFrequency = 9.5f;
        [SerializeField] private float runSwingAngle = 34f;
        [SerializeField] private float idleBreathAmount = 0.018f;

        private Vector3 visualBasePosition;
        private Quaternion visualBaseRotation;
        private Quaternion leftArmBase;
        private Quaternion rightArmBase;
        private Quaternion leftLegBase;
        private Quaternion rightLegBase;
        private float phaseOffset;
        private float actionStartedAt = -10f;
        private float actionDuration;
        private int actionType; // 1 = kick, 2 = tackle, 3 = feint, 4 = slide tackle
        private float feintSide = 1f;

        private void Awake()
        {
            if (!motor) motor = GetComponent<PlayerMotor>();
            if (!visualRoot) visualRoot = transform.Find("Visual");
            if (visualRoot)
            {
                if (!leftArm) leftArm = visualRoot.Find("Arm_Left");
                if (!rightArm) rightArm = visualRoot.Find("Arm_Right");
                if (!leftLeg) leftLeg = visualRoot.Find("Leg_Left");
                if (!rightLeg) rightLeg = visualRoot.Find("Leg_Right");
                visualBasePosition = visualRoot.localPosition;
                visualBaseRotation = visualRoot.localRotation;
            }

            if (leftArm) leftArmBase = leftArm.localRotation;
            if (rightArm) rightArmBase = rightArm.localRotation;
            if (leftLeg) leftLegBase = leftLeg.localRotation;
            if (rightLeg) rightLegBase = rightLeg.localRotation;
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        public void PlayKick()
        {
            actionType = 1;
            actionStartedAt = Time.time;
            actionDuration = 0.42f;
        }

        public void PlayTackle()
        {
            actionType = 2;
            actionStartedAt = Time.time;
            actionDuration = 0.52f;
        }

        public void PlaySlideTackle()
        {
            actionType = 4;
            actionStartedAt = Time.time;
            actionDuration = 0.62f;
        }

        public void PlayFeint(float side)
        {
            actionType = 3;
            feintSide = Mathf.Sign(side);
            actionStartedAt = Time.time;
            actionDuration = 0.32f;
        }

        private void LateUpdate()
        {
            // Resolve dependencies lazily: generated objects may attach this
            // component before PlayerMotor, so Awake alone is not sufficient.
            if (!motor) motor = GetComponent<PlayerMotor>();
            if (!visualRoot) visualRoot = transform.Find("Visual");
            if (visualRoot)
            {
                if (!leftArm) leftArm = visualRoot.Find("Arm_Left");
                if (!rightArm) rightArm = visualRoot.Find("Arm_Right");
                if (!leftLeg) leftLeg = visualRoot.Find("Leg_Left");
                if (!rightLeg) rightLeg = visualRoot.Find("Leg_Right");
            }
            if (!visualRoot || !motor) return;

            float movement = Mathf.Clamp01(motor.MoveDirection.magnitude);
            float sprintFactor = motor.IsSprinting ? 1.22f : 1f;
            float phase = Time.time * runFrequency * sprintFactor + phaseOffset;
            float swing = Mathf.Sin(phase) * runSwingAngle * (motor.IsSprinting ? 1.16f : 1f) * movement;
            float oppositeSwing = -swing;

            float leftLegAngle = swing;
            float rightLegAngle = oppositeSwing;
            float leftArmAngle = oppositeSwing * 0.72f;
            float rightArmAngle = swing * 0.72f;
            float actionBob = 0f;
            float actionLean = 0f;
            float actionYaw = 0f;

            float actionProgress = actionDuration > 0f ? (Time.time - actionStartedAt) / actionDuration : 1f;
            if (actionProgress >= 0f && actionProgress < 1f)
            {
                float pulse = Mathf.Sin(actionProgress * Mathf.PI);
                if (actionType == 1)
                {
                    leftLegAngle -= pulse * 52f;
                    rightArmAngle += pulse * 48f;
                    actionBob += pulse * 0.035f;
                    actionLean -= pulse * 7f;
                }
                else if (actionType == 2)
                {
                    leftLegAngle -= pulse * 38f;
                    rightLegAngle += pulse * 22f;
                    leftArmAngle -= pulse * 42f;
                    rightArmAngle -= pulse * 42f;
                    actionBob -= pulse * 0.06f;
                    actionLean += pulse * 15f;
                }
                else if (actionType == 3)
                {
                    leftLegAngle += pulse * 24f * feintSide;
                    rightLegAngle -= pulse * 24f * feintSide;
                    leftArmAngle -= pulse * 28f;
                    rightArmAngle += pulse * 28f;
                    actionBob += pulse * 0.025f;
                    actionLean -= pulse * 5f;
                    actionYaw = pulse * 9f * feintSide;
                }
                else if (actionType == 4)
                {
                    leftLegAngle -= pulse * 58f;
                    rightLegAngle += pulse * 42f;
                    leftArmAngle -= pulse * 52f;
                    rightArmAngle -= pulse * 52f;
                    actionBob -= pulse * 0.14f;
                    actionLean += pulse * 48f;
                    actionYaw = pulse * 5f;
                }
            }
            else
            {
                actionType = 0;
            }

            if (leftLeg) leftLeg.localRotation = leftLegBase * Quaternion.Euler(leftLegAngle, 0f, 0f);
            if (rightLeg) rightLeg.localRotation = rightLegBase * Quaternion.Euler(rightLegAngle, 0f, 0f);
            if (leftArm) leftArm.localRotation = leftArmBase * Quaternion.Euler(leftArmAngle, 0f, 0f);
            if (rightArm) rightArm.localRotation = rightArmBase * Quaternion.Euler(rightArmAngle, 0f, 0f);

            float bob = movement > 0.08f
                ? Mathf.Abs(Mathf.Sin(phase * 2f)) * 0.055f
                : Mathf.Sin(Time.time * 2.1f + phaseOffset) * idleBreathAmount;
            visualRoot.localPosition = visualBasePosition + Vector3.up * (bob + actionBob);
            float runningLean = -movement * (motor.IsSprinting ? 8f : 4.5f);
            visualRoot.localRotation = visualBaseRotation * Quaternion.Euler(runningLean + actionLean, actionYaw, 0f);
        }
    }
}
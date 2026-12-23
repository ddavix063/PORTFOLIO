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
        [SerializeField, Min(1f)] private float runFrequency = 9.5f;
        [SerializeField, Range(10f, 55f)] private float runSwingAngle = 34f;
        [SerializeField, Range(0f, 0.04f)] private float idleBreathAmount = 0.018f;
        [SerializeField, Range(2f, 24f)] private float locomotionBlendSpeed = 11f;
        [SerializeField, Range(2f, 24f)] private float poseBlendSpeed = 15f;
        [SerializeField, Range(0f, 14f)] private float turnLeanAngle = 7f;

        private Vector3 visualBasePosition;
        private Quaternion visualBaseRotation;
        private Quaternion leftArmBase;
        private Quaternion rightArmBase;
        private Quaternion leftLegBase;
        private Quaternion rightLegBase;
        private float phaseOffset;
        private float gaitPhase;
        private float locomotionBlend;
        private float locomotionBlendVelocity;
        private float actionStartedAt = -10f;
        private float actionDuration;
        private int actionType; // 1 = kick, 2 = tackle, 3 = feint, 4 = slide tackle, 5 = stagger
        private float actionSide = 1f;
        private Vector3 smoothedVisualPosition;
        private Quaternion smoothedVisualRotation;

        private void Awake()
        {
            ResolveReferences();
            if (visualRoot)
            {
                visualBasePosition = visualRoot.localPosition;
                visualBaseRotation = visualRoot.localRotation;
                smoothedVisualPosition = visualBasePosition;
                smoothedVisualRotation = visualBaseRotation;
            }

            if (leftArm) leftArmBase = leftArm.localRotation;
            if (rightArm) rightArmBase = rightArm.localRotation;
            if (leftLeg) leftLegBase = leftLeg.localRotation;
            if (rightLeg) rightLegBase = rightLeg.localRotation;
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            gaitPhase = phaseOffset;
        }

        private void ResolveReferences()
        {
            if (!motor) motor = GetComponent<PlayerMotor>();
            if (!visualRoot) visualRoot = transform.Find("Visual");
            if (!visualRoot) return;
            if (!leftArm) leftArm = visualRoot.Find("Arm_Left");
            if (!rightArm) rightArm = visualRoot.Find("Arm_Right");
            if (!leftLeg) leftLeg = visualRoot.Find("Leg_Left");
            if (!rightLeg) rightLeg = visualRoot.Find("Leg_Right");
        }

        public void PlayKick() => StartAction(1, 0.42f, 1f);
        public void PlayTackle() => StartAction(2, 0.52f, 1f);
        public void PlaySlideTackle() => StartAction(4, 0.62f, 1f);
        public void PlayStagger(float side) => StartAction(5, 0.38f, side);
        public void PlayFeint(float side) => StartAction(3, 0.32f, side);

        private void StartAction(int type, float duration, float side)
        {
            actionType = type;
            actionStartedAt = Time.time;
            actionDuration = duration;
            actionSide = Mathf.Abs(side) < 0.1f ? 1f : Mathf.Sign(side);
        }

        private void LateUpdate()
        {
            // Generated objects may attach this component before PlayerMotor.
            ResolveReferences();
            if (!visualRoot || !motor) return;

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            Vector3 move = motor.MoveDirection;
            float targetBlend = Mathf.Clamp01(move.magnitude);
            locomotionBlend = Mathf.SmoothDamp(locomotionBlend, targetBlend,
                ref locomotionBlendVelocity, 1f / Mathf.Max(1f, locomotionBlendSpeed),
                Mathf.Infinity, deltaTime);

            float sprintFactor = motor.IsSprinting ? 1.18f : 1f;
            float gaitRate = runFrequency * Mathf.Lerp(0.42f, 1f, locomotionBlend) * sprintFactor;
            gaitPhase += gaitRate * deltaTime;
            float swingScale = Mathf.Lerp(0.12f, 1f, locomotionBlend);
            float swing = Mathf.Sin(gaitPhase) * runSwingAngle
                * (motor.IsSprinting ? 1.12f : 1f) * swingScale;
            float oppositeSwing = -swing;

            float leftLegAngle = swing;
            float rightLegAngle = oppositeSwing;
            float leftArmAngle = oppositeSwing * 0.72f;
            float rightArmAngle = swing * 0.72f;
            float actionBob = 0f;
            float actionLean = 0f;
            float actionYaw = 0f;
            float actionRoll = 0f;

            float actionProgress = actionDuration > 0f
                ? (Time.time - actionStartedAt) / actionDuration : 1f;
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
                    leftLegAngle += pulse * 24f * actionSide;
                    rightLegAngle -= pulse * 24f * actionSide;
                    leftArmAngle -= pulse * 28f;
                    rightArmAngle += pulse * 28f;
                    actionBob += pulse * 0.025f;
                    actionLean -= pulse * 5f;
                    actionYaw = pulse * 9f * actionSide;
                    actionRoll = -pulse * 4f * actionSide;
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
                    actionRoll = pulse * 8f;
                }
                else if (actionType == 5)
                {
                    leftLegAngle -= pulse * 13f;
                    rightLegAngle += pulse * 10f;
                    leftArmAngle += pulse * 32f * actionSide;
                    rightArmAngle -= pulse * 32f * actionSide;
                    actionBob -= pulse * 0.045f;
                    actionLean += pulse * 13f;
                    actionYaw = pulse * 8f * actionSide;
                    actionRoll = pulse * 6f * actionSide;
                }
            }
            else
            {
                actionType = 0;
            }

            ApplyLimbPose(leftLeg, leftLegBase, leftLegAngle, deltaTime);
            ApplyLimbPose(rightLeg, rightLegBase, rightLegAngle, deltaTime);
            ApplyLimbPose(leftArm, leftArmBase, leftArmAngle, deltaTime);
            ApplyLimbPose(rightArm, rightArmBase, rightArmAngle, deltaTime);

            float movementBob = Mathf.Abs(Mathf.Sin(gaitPhase * 2f)) * 0.055f * locomotionBlend;
            float idleBreath = Mathf.Sin(Time.time * 2.1f + phaseOffset)
                * idleBreathAmount * (1f - locomotionBlend);
            float bob = movementBob + idleBreath + actionBob;

            Vector3 localMove = transform.InverseTransformDirection(move);
            float runningLean = -locomotionBlend * (motor.IsSprinting ? 8f : 4.5f);
            float staggerLean = motor.IsStaggered ? 5f : 0f;
            Quaternion targetRotation = visualBaseRotation * Quaternion.Euler(
                runningLean + actionLean + staggerLean,
                actionYaw + localMove.x * locomotionBlend * turnLeanAngle,
                actionRoll - localMove.x * locomotionBlend * turnLeanAngle * 0.55f);
            Vector3 targetPosition = visualBasePosition + Vector3.up * bob;

            float poseT = 1f - Mathf.Exp(-poseBlendSpeed * deltaTime);
            smoothedVisualPosition = Vector3.Lerp(smoothedVisualPosition, targetPosition, poseT);
            smoothedVisualRotation = Quaternion.Slerp(smoothedVisualRotation, targetRotation, poseT);
            visualRoot.localPosition = smoothedVisualPosition;
            visualRoot.localRotation = smoothedVisualRotation;
        }

        private void ApplyLimbPose(Transform limb, Quaternion baseRotation, float angle, float deltaTime)
        {
            if (!limb) return;
            Quaternion target = baseRotation * Quaternion.Euler(angle, 0f, 0f);
            float blend = 1f - Mathf.Exp(-poseBlendSpeed * deltaTime);
            limb.localRotation = Quaternion.Slerp(limb.localRotation, target, blend);
        }
    }
}
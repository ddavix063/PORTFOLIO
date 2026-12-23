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
        private int actionType; // 2 tackle, 3 feint, 4 slide, 5 stagger, 6 receive, 7 pass, 8 shot, 9 recovery
        private float actionSide = 1f;
        private float actionStrength = 1f;
        private Vector3 smoothedVisualPosition;
        private Quaternion smoothedVisualRotation;
        private bool wasStaggered;
        private PlayerActions actions;
        private float shieldPose;
        private float shieldPoseVelocity;
        private bool shotChargeActive;
        private bool shotChargeFinesse;
        private float shotCharge01;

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
            wasStaggered = motor && motor.IsStaggered;
        }

        private void ResolveReferences()
        {
            if (!motor) motor = GetComponent<PlayerMotor>();
            if (!actions) actions = GetComponent<PlayerActions>();
            if (!visualRoot) visualRoot = transform.Find("Visual");
            if (!visualRoot) return;
            if (!leftArm) leftArm = visualRoot.Find("Arm_Left");
            if (!rightArm) rightArm = visualRoot.Find("Arm_Right");
            if (!leftLeg) leftLeg = visualRoot.Find("Leg_Left");
            if (!rightLeg) rightLeg = visualRoot.Find("Leg_Right");
        }

        // Compatibility alias: a kick without the shot flag is a pass.
        public void PlayKick() => PlayPass();
        public void PlayTackle() => StartAction(2, 0.52f, 1f);
        public void PlaySlideTackle() => StartAction(4, 0.62f, 1f);
        public void PlayStagger(float side) => StartAction(5, 0.38f, side);
        public void PlayFeint(float side) => StartAction(3, 0.32f, side);
        public void PlayPass() => PlayPass(0.35f, false);

        public void PlayPass(float strength01, bool lofted)
        {
            float strength = Mathf.Lerp(0.85f, 1.2f, Mathf.Clamp01(strength01));
            StartAction(lofted ? 10 : 7, lofted ? 0.58f : 0.48f, 1f, strength);
        }
        public void PlayShot(bool finesse) => PlayShot(0.5f, finesse);

        // Called immediately after BallController accepts the kick. The charge pose
        // supplies the backswing; this action starts at ball contact and follows through.
        public void PlayShot(float charge01, bool finesse)
        {
            float charge = Mathf.Clamp01(charge01);
            float strength = Mathf.Lerp(0.82f, 1.22f, charge);
            if (finesse) strength *= 0.9f;
            StartAction(8, finesse ? 0.72f : 0.66f, 1f, strength);
        }
        public void PlayReceive(float alignment) => PlayReceive(alignment, 1f);

        public void PlayReceive(float alignment, float incomingSide)
        {
            float quality = Mathf.InverseLerp(-0.5f, 0.9f, alignment);
            StartAction(6, 0.42f, incomingSide, Mathf.Lerp(1.15f, 0.78f, quality));
        }

        private void PlayRecovery() => StartAction(9, 0.3f, 1f);

        public void BeginShotCharge(bool finesse)
        {
            shotChargeActive = true;
            shotChargeFinesse = finesse;
            shotCharge01 = 0f;
        }

        public void SetShotCharge(float charge01)
        {
            if (!shotChargeActive) return;
            shotCharge01 = Mathf.Clamp01(charge01);
        }

        public void CancelShotCharge()
        {
            shotChargeActive = false;
            shotCharge01 = 0f;
            shotChargeFinesse = false;
        }

        private void StartAction(int type, float duration, float side, float strength = 1f)
        {
            CancelShotCharge();
            actionType = type;
            actionStartedAt = Time.time;
            actionDuration = duration;
            actionSide = Mathf.Abs(side) < 0.1f ? 1f : Mathf.Sign(side);
            actionStrength = strength;
        }

        private void LateUpdate()
        {
            // Generated objects may attach this component before PlayerMotor.
            ResolveReferences();
            if (!visualRoot || !motor) return;

            bool staggered = motor.IsStaggered;
            if (wasStaggered && !staggered) PlayRecovery();
            wasStaggered = staggered;

            float deltaTime = Mathf.Max(Time.deltaTime, 0.0001f);
            bool shielding = actions && actions.IsShielding && actions.HasPossession;
            shieldPose = Mathf.SmoothDamp(shieldPose, shielding ? 1f : 0f,
                ref shieldPoseVelocity, 0.1f, Mathf.Infinity, deltaTime);
            Vector3 move = motor.MoveDirection;
            // Use the measured CharacterController velocity so blocked movement
            // fades the gait instead of leaving the player running in place.
            float targetBlend = motor.ActualSpeedNormalized;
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
            float leftArmSpread = 0f;
            float rightArmSpread = 0f;
            float actionBob = 0f;
            float actionLean = 0f;
            float actionYaw = 0f;
            float actionRoll = 0f;

            float progress = actionDuration > 0f
                ? (Time.time - actionStartedAt) / actionDuration : 1f;
            if (progress >= 0f && progress < 1f)
            {
                float pulse = Mathf.Sin(progress * Mathf.PI);
                float anticipation = 1f - Mathf.SmoothStep(0f, 0.38f, progress);
                float followThrough = Mathf.SmoothStep(0.42f, 0.78f, progress)
                    * (1f - Mathf.SmoothStep(0.82f, 1f, progress));

                if (actionType == 2)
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
                else if (actionType == 6) // First touch: open the frame and present the receiving side.
                {
                    float cushion = Mathf.Sin(progress * Mathf.PI);
                    leftArmAngle -= pulse * 18f;
                    rightArmAngle -= pulse * 18f;
                    leftArmSpread = -pulse * 16f * actionSide;
                    rightArmSpread = pulse * 20f * actionSide;
                    leftLegAngle += cushion * 8f - pulse * 7f * actionSide;
                    rightLegAngle += cushion * 8f + pulse * 7f * actionSide;
                    actionBob -= cushion * 0.045f * actionStrength;
                    actionLean += pulse * 7f * actionStrength;
                    actionYaw = pulse * 4f * actionSide;
                    actionRoll = pulse * 2.5f * actionSide;
                }
                else if (actionType == 7) // Ground/through pass: compact swing and low follow-through.
                {
                    float impact = 1f - Mathf.SmoothStep(0f, 0.3f, progress);
                    float recovery = Mathf.SmoothStep(0.12f, 0.52f, progress)
                        * (1f - Mathf.SmoothStep(0.82f, 1f, progress));
                    leftLegAngle -= anticipation * 8f + impact * 30f * actionStrength;
                    leftLegAngle += recovery * 13f * actionStrength;
                    rightLegAngle += impact * 10f + recovery * 7f;
                    leftArmAngle -= impact * 13f + recovery * 8f;
                    rightArmAngle += impact * 20f + recovery * 10f;
                    leftArmSpread = -impact * 7f - recovery * 4f;
                    rightArmSpread = impact * 9f + recovery * 6f;
                    actionLean -= anticipation * 4f;
                    actionLean += recovery * 7f;
                    actionBob -= impact * 0.022f;
                }
                else if (actionType == 10) // Lofted pass: more open balance and a higher leg follow-through.
                {
                    float impact = 1f - Mathf.SmoothStep(0f, 0.34f, progress);
                    float recovery = Mathf.SmoothStep(0.1f, 0.56f, progress)
                        * (1f - Mathf.SmoothStep(0.84f, 1f, progress));
                    leftLegAngle -= anticipation * 13f + impact * 38f * actionStrength;
                    leftLegAngle += recovery * 22f * actionStrength;
                    rightLegAngle += impact * 17f + recovery * 11f;
                    leftArmAngle -= impact * 25f + recovery * 10f;
                    rightArmAngle += impact * 32f + recovery * 14f;
                    leftArmSpread = -impact * 16f - recovery * 6f;
                    rightArmSpread = impact * 19f + recovery * 8f;
                    actionLean -= anticipation * 7f;
                    actionLean += recovery * 12f;
                    actionBob -= impact * 0.035f;
                    actionRoll += recovery * 2.5f;
                }
                else if (actionType == 8) // Shot: impact begins on the same frame as the accepted ball kick.
                {
                    float impact = 1f - Mathf.SmoothStep(0f, 0.24f, progress);
                    float recovery = Mathf.SmoothStep(0.08f, 0.48f, progress)
                        * (1f - Mathf.SmoothStep(0.82f, 1f, progress));
                    float legPower = 52f * actionStrength;
                    leftLegAngle -= impact * legPower;
                    leftLegAngle += recovery * (24f * actionStrength);
                    rightLegAngle += impact * 14f + recovery * 8f;
                    leftArmAngle -= impact * 20f + recovery * 10f;
                    rightArmAngle += impact * 30f + recovery * 12f;
                    leftArmSpread = -impact * 10f - recovery * 5f;
                    rightArmSpread = impact * 15f + recovery * 7f;
                    actionLean += impact * 5f + recovery * 11f;
                    actionYaw = (impact * 4f + recovery * 5f)
                        * (actionStrength > 0.9f ? 1f : 0.8f);
                    actionBob -= impact * 0.035f;
                }
                else if (actionType == 9) // Recover balance after a stagger.
                {
                    leftArmAngle += pulse * 14f * actionSide;
                    rightArmAngle -= pulse * 14f * actionSide;
                    actionLean -= pulse * 7f;
                    actionRoll -= pulse * 5f * actionSide;
                    actionBob += pulse * 0.02f;
                }
            }
            else
            {
                actionType = 0;
            }

            if (shieldPose > 0.001f)
            {
                // Braced stance protects the ball without freezing the player's feet.
                leftLegAngle -= shieldPose * 8f;
                rightLegAngle -= shieldPose * 8f;
                leftArmAngle -= shieldPose * 27f;
                rightArmAngle -= shieldPose * 27f;
                leftArmSpread += shieldPose * 13f;
                rightArmSpread -= shieldPose * 13f;
                actionLean -= shieldPose * 4f;
                actionBob -= shieldPose * 0.012f;
            }

            if (shotChargeActive)
            {
                float chargePose = Mathf.SmoothStep(0f, 1f, shotCharge01);
                float finesseBias = shotChargeFinesse ? 0.72f : 1f;
                leftLegAngle -= chargePose * 13f * finesseBias;
                rightLegAngle += chargePose * 5f;
                leftArmAngle -= chargePose * 9f;
                rightArmAngle += chargePose * 17f;
                leftArmSpread -= chargePose * 5f;
                rightArmSpread += chargePose * 5f;
                actionLean -= chargePose * 5f;
                actionBob -= chargePose * 0.018f;
            }

            ApplyLimbPose(leftLeg, leftLegBase, leftLegAngle, 0f, deltaTime);
            ApplyLimbPose(rightLeg, rightLegBase, rightLegAngle, 0f, deltaTime);
            ApplyLimbPose(leftArm, leftArmBase, leftArmAngle, leftArmSpread, deltaTime);
            ApplyLimbPose(rightArm, rightArmBase, rightArmAngle, rightArmSpread, deltaTime);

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

        private void ApplyLimbPose(Transform limb, Quaternion baseRotation, float angle,
            float sideSpread, float deltaTime)
        {
            if (!limb) return;
            Quaternion target = baseRotation * Quaternion.Euler(angle, 0f, sideSpread);
            float blend = 1f - Mathf.Exp(-poseBlendSpeed * deltaTime);
            limb.localRotation = Quaternion.Slerp(limb.localRotation, target, blend);
        }
    }
}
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
        private Quaternion leftArmBase;
        private Quaternion rightArmBase;
        private Quaternion leftLegBase;
        private Quaternion rightLegBase;
        private float phaseOffset;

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
            }

            if (leftArm) leftArmBase = leftArm.localRotation;
            if (rightArm) rightArmBase = rightArm.localRotation;
            if (leftLeg) leftLegBase = leftLeg.localRotation;
            if (rightLeg) rightLegBase = rightLeg.localRotation;
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
        }

        private void LateUpdate()
        {
            if (!visualRoot || !motor) return;

            float movement = Mathf.Clamp01(motor.MoveDirection.magnitude);
            float phase = Time.time * runFrequency + phaseOffset;
            float swing = Mathf.Sin(phase) * runSwingAngle * movement;
            float oppositeSwing = -swing;

            if (leftLeg) leftLeg.localRotation = leftLegBase * Quaternion.Euler(swing, 0f, 0f);
            if (rightLeg) rightLeg.localRotation = rightLegBase * Quaternion.Euler(oppositeSwing, 0f, 0f);
            if (leftArm) leftArm.localRotation = leftArmBase * Quaternion.Euler(oppositeSwing * 0.72f, 0f, 0f);
            if (rightArm) rightArm.localRotation = rightArmBase * Quaternion.Euler(swing * 0.72f, 0f, 0f);

            float bob = movement > 0.08f
                ? Mathf.Abs(Mathf.Sin(phase * 2f)) * 0.055f
                : Mathf.Sin(Time.time * 2.1f + phaseOffset) * idleBreathAmount;
            visualRoot.localPosition = visualBasePosition + Vector3.up * bob;
        }
    }
}
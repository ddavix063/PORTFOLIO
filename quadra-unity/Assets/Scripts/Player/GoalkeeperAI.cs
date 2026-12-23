using UnityEngine;

namespace Quadra
{
    /// <summary>
    /// Lightweight goalkeeper that tracks the ball across the goal mouth
    /// and anticipates lateral movement on shots travelling toward its goal.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class GoalkeeperAI : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [SerializeField] private bool protectsNegativeZ;
        [SerializeField] private float goalLineZ;
        [SerializeField] private float movementSpeed = 4.8f;
        [SerializeField] private float maxLateralRange = 2.25f;
        [SerializeField] private float predictionLimit = 0.8f;
        [SerializeField, Min(0.1f)] private float diveDuration = 0.42f;
        [SerializeField, Min(0.1f)] private float diveCooldown = 0.9f;
        [SerializeField, Min(0f)] private float diveTriggerOffset = 0.65f;
        [SerializeField, Min(1f)] private float diveSpeedMultiplier = 1.65f;
        [SerializeField, Range(10f, 80f)] private float diveLeanAngle = 48f;
        [SerializeField, Range(1f, 1.8f)] private float diveColliderRadiusMultiplier = 1.35f;
        [SerializeField, Range(0f, 0.5f)] private float diveColliderReach = 0.22f;
        [SerializeField, Range(0.25f, 1.5f)] private float saveReach = 0.72f;
        [SerializeField, Range(0.2f, 1.2f)] private float saveDepth = 0.55f;
        [SerializeField, Range(0.05f, 0.5f)] private float saveMinHeight = 0.12f;
        [SerializeField, Range(1f, 2.2f)] private float saveMaxHeight = 1.75f;
        [SerializeField, Range(0.1f, 1.5f)] private float saveCooldown = 0.45f;
        [SerializeField, Range(1f, 3f)] private float goalHalfWidth = 2.55f;
        [Header("One-on-One Positioning")]
        [SerializeField, Range(3f, 8f)] private float oneOnOneTriggerDistance = 5.5f;
        [SerializeField, Range(0.2f, 1.8f)] private float oneOnOneAdvance = 1.15f;
        [SerializeField, Range(0.1f, 0.8f)] private float oneOnOneLateralBias = 0.35f;
        [SerializeField, Range(0.05f, 0.5f)] private float oneOnOneLeadTime = 0.18f;

        private Rigidbody body;
        private CapsuleCollider hitCollider;
        private float baseColliderRadius;
        private Vector3 baseColliderCenter;
        private Vector3 initialPosition;
        private Quaternion initialRotation;
        private Transform visualRoot;
        private float diveTimer;
        private float nextDiveTime;
        private float diveDirection;
        private float nextSaveTime;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            initialPosition = transform.position;
            initialRotation = transform.rotation;
            hitCollider = GetComponent<CapsuleCollider>();
            if (hitCollider)
            {
                baseColliderRadius = hitCollider.radius;
                baseColliderCenter = hitCollider.center;
            }
            Transform visual = transform.Find("Visual");
            if (visual) visualRoot = visual;
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.constraints = RigidbodyConstraints.FreezeRotation;
        }

        public void Initialize(BallController matchBall, bool protectsHomeGoal, float lineZ)
        {
            ball = matchBall;
            protectsNegativeZ = protectsHomeGoal;
            goalLineZ = lineZ;
        }

        public void ResetToInitialPosition()
        {
            if (!body) return;
            body.position = initialPosition;
            body.rotation = initialRotation;
            diveTimer = 0f;
            nextDiveTime = 0f;
            nextSaveTime = 0f;
            diveDirection = 0f;
            if (hitCollider)
            {
                hitCollider.radius = baseColliderRadius;
                hitCollider.center = baseColliderCenter;
            }
            if (visualRoot) visualRoot.localRotation = Quaternion.identity;
        }

        private void OnDisable()
        {
            diveTimer = 0f;
            if (hitCollider)
            {
                hitCollider.radius = baseColliderRadius;
                hitCollider.center = baseColliderCenter;
            }
            if (visualRoot) visualRoot.localRotation = Quaternion.identity;
        }

        private void FixedUpdate()
        {
            if (!ball || !body) return;

            Vector3 ballPosition = ball.PhysicsPosition;
            float targetX = 0f;
            float targetZ = goalLineZ;
            float predictedCrossingX = 0f;
            bool hasPredictedShot = false;
            bool ballInDefensiveHalf = protectsNegativeZ
                ? ballPosition.z < 1f
                : ballPosition.z > -1f;

            if (ballInDefensiveHalf)
            {
                targetX = ballPosition.x;
                Vector3 velocity = ball.Velocity;
                bool shotTravellingTowardGoal = protectsNegativeZ
                    ? velocity.z < -0.5f
                    : velocity.z > 0.5f;

                if (shotTravellingTowardGoal)
                {
                    float distanceToGoal = Mathf.Abs(goalLineZ - ballPosition.z);
                    float forwardSpeed = Mathf.Abs(velocity.z);
                    float timeToGoal = distanceToGoal / Mathf.Max(forwardSpeed, 0.01f);

                    // Only predict a crossing that is actually reachable within the
                    // configured horizon. Clamping distant shots to the horizon made
                    // the keeper react to an inaccurate, prematurely projected point.
                    if (timeToGoal <= predictionLimit)
                    {
                        predictedCrossingX = ballPosition.x + velocity.x * timeToGoal;
                        targetX = predictedCrossingX;
                        hasPredictedShot = true;
                    }
                }
            }

            if (hasPredictedShot)
            {
                Vector3 velocity = ball.Velocity;
                float distanceToGoal = Mathf.Abs(goalLineZ - ballPosition.z);
                float timeToGoal = distanceToGoal / Mathf.Max(Mathf.Abs(velocity.z), 0.01f);
                float crossingHeight = ballPosition.y + velocity.y * timeToGoal
                    - 0.5f * Mathf.Abs(Physics.gravity.y) * timeToGoal * timeToGoal;
                float reachableKeeperX = Mathf.MoveTowards(body.position.x,
                    Mathf.Clamp(predictedCrossingX, -maxLateralRange, maxLateralRange),
                    movementSpeed * timeToGoal);
                bool crossingInsideReach = Mathf.Abs(predictedCrossingX - reachableKeeperX) <= saveReach;
                bool crossingAtReachableHeight = crossingHeight >= saveMinHeight
                    && crossingHeight <= saveMaxHeight;
                bool crossingInsideGoalMouth = Mathf.Abs(predictedCrossingX) <= goalHalfWidth;
                bool ballStillBeforeGoalLine = protectsNegativeZ
                    ? ballPosition.z >= goalLineZ
                    : ballPosition.z <= goalLineZ;

                // Resolve the save at the goal plane, not from a distance: this
                // avoids magnetically pulling the ball toward the goalkeeper.
                if (Time.time >= nextSaveTime && ballStillBeforeGoalLine
                    && distanceToGoal <= saveDepth && crossingInsideReach
                    && crossingAtReachableHeight && crossingInsideGoalMouth)
                {
                    Vector3 reboundNormal = protectsNegativeZ ? Vector3.forward : Vector3.back;
                    float lateralDirection = Mathf.Sign(predictedCrossingX - body.position.x);
                    if (Mathf.Abs(lateralDirection) < 0.01f)
                        lateralDirection = Mathf.Sign(velocity.x);
                    if (ball.DeflectFromGoalkeeper(reboundNormal, lateralDirection))
                    {
                        nextSaveTime = Time.time + saveCooldown;
                        diveTimer = 0f;
                        hasPredictedShot = false;
                    }
                }
            }

            if (hasPredictedShot && Mathf.Abs(predictedCrossingX) <= goalHalfWidth
                && Time.time >= nextDiveTime
                && Mathf.Abs(predictedCrossingX - body.position.x) >= diveTriggerOffset
                && Mathf.Abs(goalLineZ - ballPosition.z) <= 4.5f)
            {
                diveDirection = Mathf.Sign(predictedCrossingX - body.position.x);
                diveTimer = diveDuration;
                nextDiveTime = Time.time + diveCooldown;
            }

            bool diving = diveTimer > 0f;
            if (diving) diveTimer = Mathf.Max(0f, diveTimer - Time.fixedDeltaTime);

            if (!hasPredictedShot && ballInDefensiveHalf && ball.Owner)
            {
                float fieldDirection = protectsNegativeZ ? 1f : -1f;
                float attackerDepth = (ball.Owner.transform.position.z - goalLineZ) * fieldDirection;
                if (attackerDepth > 0f && attackerDepth < oneOnOneTriggerDistance)
                {
                    float urgency = 1f - Mathf.Clamp01(attackerDepth / oneOnOneTriggerDistance);
                    targetZ += fieldDirection * oneOnOneAdvance * urgency;
                    Vector3 carrierPrediction = ball.Owner.transform.position
                        + ball.Owner.MoveDirection * oneOnOneLeadTime;
                    targetX = Mathf.Lerp(targetX,
                        carrierPrediction.x * 0.65f,
                        oneOnOneLateralBias * urgency);
                }
            }

            targetX = Mathf.Clamp(targetX, -maxLateralRange, maxLateralRange);
            Vector3 targetPosition = new Vector3(targetX, body.position.y, targetZ);
            float currentSpeed = movementSpeed * (diving ? diveSpeedMultiplier : 1f);
            Vector3 nextPosition = Vector3.MoveTowards(
                body.position, targetPosition, currentSpeed * Time.fixedDeltaTime);
            body.MovePosition(nextPosition);

            float localDiveDirection = Mathf.Sign(
                transform.InverseTransformDirection(Vector3.right * diveDirection).x);
            if (hitCollider)
            {
                hitCollider.radius = baseColliderRadius * (diving ? diveColliderRadiusMultiplier : 1f);
                hitCollider.center = baseColliderCenter
                    + (diving ? Vector3.right * localDiveDirection * diveColliderReach : Vector3.zero);
            }

            if (visualRoot)
            {
                float lean = diving ? -localDiveDirection * diveLeanAngle : 0f;
                Quaternion targetRotation = Quaternion.Euler(0f, 0f, lean);
                float blend = 1f - Mathf.Exp(-14f * Time.fixedDeltaTime);
                visualRoot.localRotation = Quaternion.Slerp(visualRoot.localRotation, targetRotation, blend);
            }
        }
    }
}
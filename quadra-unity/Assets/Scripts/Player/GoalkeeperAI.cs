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
        [SerializeField, Range(0f, 0.5f)] private float diveColliderReach = 0.2f;

        private Rigidbody body;
        private CapsuleCollider hitCollider;
        private float baseColliderRadius;
        private Vector3 baseColliderCenter;
        private Transform visualRoot;
        private float diveTimer;
        private float nextDiveTime;
        private float diveDirection;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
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

        private void FixedUpdate()
        {
            if (!ball || !body) return;

            Vector3 ballPosition = ball.transform.position;
            float targetX = 0f;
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

            if (hasPredictedShot && Time.time >= nextDiveTime
                && Mathf.Abs(predictedCrossingX - body.position.x) >= diveTriggerOffset
                && Mathf.Abs(goalLineZ - ballPosition.z) <= 4.5f)
            {
                diveDirection = Mathf.Sign(predictedCrossingX - body.position.x);
                diveTimer = diveDuration;
                nextDiveTime = Time.time + diveCooldown;
            }

            bool diving = diveTimer > 0f;
            if (diving) diveTimer = Mathf.Max(0f, diveTimer - Time.fixedDeltaTime);

            targetX = Mathf.Clamp(targetX, -maxLateralRange, maxLateralRange);
            Vector3 targetPosition = new Vector3(targetX, body.position.y, goalLineZ);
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
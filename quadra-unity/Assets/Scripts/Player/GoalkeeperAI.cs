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

        private Rigidbody body;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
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
                        targetX += velocity.x * timeToGoal;
                }
            }

            targetX = Mathf.Clamp(targetX, -maxLateralRange, maxLateralRange);
            Vector3 targetPosition = new Vector3(targetX, body.position.y, goalLineZ);
            Vector3 nextPosition = Vector3.MoveTowards(
                body.position, targetPosition, movementSpeed * Time.fixedDeltaTime);
            body.MovePosition(nextPosition);

        }
    }
}
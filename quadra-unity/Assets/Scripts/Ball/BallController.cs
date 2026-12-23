using UnityEngine;

namespace Quadra
{
    [RequireComponent(typeof(Rigidbody))]
    public class BallController : MonoBehaviour
    {
        [Header("Possession")]
        [SerializeField] private Transform kickoffPoint;
        [SerializeField] private float dribbleDistance = 0.72f;
        [SerializeField] private float dribbleHeight = 0.22f;
        [SerializeField] private float dribbleFollowSpeed = 15f;
        [SerializeField, Range(20f, 80f)] private float dribbleAcceleration = 46f;
        [SerializeField] private float claimDistance = 1.35f;
        [SerializeField] private float runningDribbleDistance = 0.98f;
        [SerializeField] private float sideTouchAmount = 0.13f;
        [SerializeField] private float touchFrequency = 7.5f;
        [SerializeField] private float maxFollowVelocity = 10f;
        [SerializeField, Min(1f)] private float maxClaimSpeed = 12f;
        [SerializeField, Range(0f, 1f)] private float firstTouchVelocityRetention = 0.18f;
        [SerializeField, Range(0f, 1f)] private float firstTouchSpinRetention = 0.35f;
        [SerializeField, Range(0.05f, 0.4f)] private float firstTouchMinimumRetention = 0.1f;
        [SerializeField, Range(0.1f, 0.5f)] private float firstTouchMaximumRetention = 0.3f;
        [SerializeField, Range(0f, 0.2f)] private float alignedTouchBonus = 0.08f;
        [SerializeField, Range(0.5f, 1.5f)] private float sprintDribbleDistance = 1.12f;

        [Header("Ground and Aerial Rebound")]
        [SerializeField, Range(0.2f, 1f)] private float groundBounceRetention = 0.72f;
        [SerializeField, Range(1f, 6f)] private float maxGroundBounceSpeed = 3.2f;
        [SerializeField, Range(0.85f, 1f)] private float groundContactHorizontalRetention = 0.985f;

        [Header("Goalkeeper Rebound")]
        [SerializeField, Range(0.2f, 1f)] private float keeperReboundRetention = 0.58f;
        [SerializeField, Range(0f, 4f)] private float keeperReboundForwardBoost = 1.8f;
        [SerializeField, Range(0f, 3f)] private float keeperReboundLateralBoost = 1.1f;
        [SerializeField, Range(2f, 14f)] private float keeperReboundMaxSpeed = 10.5f;

        [Header("Kick")]
        [SerializeField] private float maxShotForce = 13f;
        [SerializeField] private float passForce = 7f;
        [SerializeField, Range(0f, 0.35f)] private float shotLift = 0.18f;
        [SerializeField, Range(0f, 0.12f)] private float passLift = 0.025f;
        [SerializeField, Range(0f, 1f)] private float passGroundBias = 0.92f;
        [SerializeField, Range(0.15f, 0.55f)] private float lobPassLift = 0.34f;
        [SerializeField, Min(1f)] private float lobPassForce = 8.4f;
        [SerializeField, Range(0.5f, 8f)] private float finesseCurveAcceleration = 3.2f;
        [SerializeField, Range(0.1f, 1f)] private float finesseCurveDuration = 0.42f;

        private float finesseCurveUntil;
        private float finesseCurveSign = 1f;
        private Rigidbody body;
        private PlayerMotor owner;
        private PlayerActions ownerActions;
        private float lastTouchTime;
        private float dribblePhase;
        private float firstTouchCarryUntil;
        private float firstTouchCarryDistance;
        [SerializeField, Min(0f)] private float postKickClaimLock = 0.32f;
        private PlayerMotor lastKicker;
        private float kickerClaimBlockedUntil;
        private float lastFeintAt = -10f;
        private PlayerMotor lastFeintOwner;
        private float lastFeintSide = 1f;
        private Vector3 lastControlDirection;

        public PlayerMotor Owner => owner;
        public PlayerMotor LastKicker => lastKicker;
        public PlayerMotor LastFeintOwner => lastFeintOwner;
        public float LastFeintAt => lastFeintAt;
        public float LastFeintSide => lastFeintSide;
        public float LastTouchTime => lastTouchTime;
        public Vector3 Velocity => body ? body.velocity : Vector3.zero;
        public Vector3 PhysicsPosition => body ? body.position : transform.position;
        public bool IsOwned => owner != null;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void FixedUpdate()
        {
            if (!owner)
            {
                if (Time.time < finesseCurveUntil && body.velocity.sqrMagnitude > 0.5f)
                {
                    Vector3 lateral = Vector3.Cross(Vector3.up, body.velocity.normalized).normalized;
                    body.AddForce(lateral * finesseCurveSign * finesseCurveAcceleration, ForceMode.Acceleration);
                }
                return;
            }

            float movement = owner.MoveDirection.magnitude;
            bool shielding = ownerActions && ownerActions.IsShielding;
            float distance = Mathf.Lerp(dribbleDistance, runningDribbleDistance, Mathf.Clamp01(movement));
            if (owner.IsSprinting)
                distance = Mathf.Max(distance, sprintDribbleDistance);
            if (shielding) distance *= 0.68f;
            Vector3 controlDirection = movement > 0.08f
                ? owner.MoveDirection.normalized : owner.transform.forward;
            float turnIntensity = 0f;
            float turnSide = 0f;
            if (movement > 0.08f && lastControlDirection.sqrMagnitude > 0.01f)
            {
                float turnDot = Vector3.Dot(lastControlDirection, controlDirection);
                turnIntensity = Mathf.InverseLerp(0.8f, -0.25f, turnDot);
                turnSide = Mathf.Sign(Vector3.Dot(
                    Vector3.Cross(lastControlDirection, controlDirection), Vector3.up));
            }
            if (movement > 0.08f) lastControlDirection = controlDirection;
            float actualSpeed = owner.ActualSpeedNormalized;
            distance += Mathf.Lerp(0f, 0.12f, actualSpeed);
            distance -= turnIntensity * 0.14f;
            if (!shielding && movement > 0.08f && Time.time < firstTouchCarryUntil)
            {
                float carryBlend = Mathf.Clamp01((firstTouchCarryUntil - Time.time) / 0.18f);
                distance += firstTouchCarryDistance * carryBlend;
            }
            dribblePhase += Time.fixedDeltaTime * touchFrequency * Mathf.Lerp(0.45f, 1f, movement);

            // A ball is nudged toward the outside of a turn instead of cutting through the player's feet.
            float side = !shielding && movement > 0.08f
                ? Mathf.Sin(dribblePhase) * sideTouchAmount * movement
                    + turnIntensity * 0.12f * turnSide
                : 0f;
            if (!shielding && movement > 0.08f && lastFeintOwner == owner
                && Time.time - lastFeintAt < 0.24f)
                side += lastFeintSide * 0.2f * (1f - (Time.time - lastFeintAt) / 0.24f);

            Vector3 target = owner.transform.position
                + controlDirection * distance
                + owner.transform.right * side
                + Vector3.up * dribbleHeight;

            Vector3 delta = target - body.position;
            float followMultiplier = shielding ? 0.72f
                : Mathf.Lerp(0.92f, 1.15f, actualSpeed) * Mathf.Lerp(1f, 0.82f, turnIntensity);
            Vector3 desiredVelocity = Vector3.ClampMagnitude(
                delta * dribbleFollowSpeed * followMultiplier,
                shielding ? maxFollowVelocity * 0.72f : maxFollowVelocity);
            body.velocity = Vector3.MoveTowards(body.velocity, desiredVelocity,
                dribbleAcceleration * Time.fixedDeltaTime);
            body.angularVelocity *= 0.92f;
        }

        private void SetOwner(PlayerMotor newOwner)
        {
            owner = newOwner;
            ownerActions = owner ? owner.GetComponent<PlayerActions>() : null;
        }

        public void RegisterFeint(PlayerMotor player, float side)
        {
            if (!player || owner != player) return;
            lastFeintOwner = player;
            lastFeintAt = Time.time;
            lastFeintSide = Mathf.Abs(side) < 0.1f ? 1f : Mathf.Sign(side);
        }

        public bool Kick(PlayerMotor kicker, Vector3 direction, bool shot, float powerMultiplier = 1f,
            bool lobPass = false, bool finesse = false, float curveSign = 1f)
        {
            if (!kicker) return false;
            if (owner && owner != kicker) return false;

            SetOwner(null);
            lastTouchTime = Time.time;
            lastKicker = kicker;
            kickerClaimBlockedUntil = Time.time + postKickClaimLock;

            Vector3 horizontalAim = Vector3.ProjectOnPlane(direction, Vector3.up);
            if (horizontalAim.sqrMagnitude < 0.01f)
                horizontalAim = Vector3.ProjectOnPlane(kicker.transform.forward, Vector3.up);
            horizontalAim.Normalize();

            // Passes stay low and travel mostly along the floor. Shots receive
            // a deliberate, tunable launch angle instead of sharing pass lift.
            float verticalLaunch = shot
                ? Mathf.Max(0f, shotLift + Mathf.Clamp(direction.y, -0.05f, 0.18f))
                : (lobPass ? lobPassLift : passLift);
            Vector3 launchDirection = (horizontalAim * (shot ? 1f : (lobPass ? 0.9f : passGroundBias))
                + Vector3.up * verticalLaunch).normalized;

            float baseForce = shot ? maxShotForce : (lobPass ? lobPassForce : passForce);
            float force = baseForce * Mathf.Clamp(powerMultiplier, 0.75f, 1.25f);
            if (finesse) force *= 0.94f;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.AddForce(launchDirection * force, ForceMode.VelocityChange);
            finesseCurveUntil = finesse ? Time.time + finesseCurveDuration : 0f;
            finesseCurveSign = Mathf.Sign(curveSign == 0f ? 1f : curveSign);
            return true;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!body || owner || collision == null) return;

            bool contactedGround = false;
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y > 0.55f)
                {
                    contactedGround = true;
                    break;
                }
            }
            if (!contactedGround) return;

            Vector3 velocity = body.velocity;
            velocity.x *= groundContactHorizontalRetention;
            velocity.z *= groundContactHorizontalRetention;
            if (velocity.y > 0f)
                velocity.y = Mathf.Min(velocity.y * groundBounceRetention, maxGroundBounceSpeed);
            body.velocity = velocity;
        }

        public bool DeflectFromGoalkeeper(Vector3 reboundNormal, float lateralDirection)
        {
            if (!body || owner) return false;

            Vector3 normal = Vector3.ProjectOnPlane(reboundNormal, Vector3.up);
            if (normal.sqrMagnitude < 0.01f) return false;
            normal.Normalize();

            Vector3 incoming = body.velocity;
            if (Vector3.Dot(incoming, normal) >= -0.1f) return false;

            // A save releases the ball into open play; it never grants possession
            // to the goalkeeper or leaves the previous shooter as its owner.
            Vector3 rebound = Vector3.Reflect(incoming, normal) * keeperReboundRetention;
            rebound += normal * keeperReboundForwardBoost;
            rebound += Vector3.right * Mathf.Clamp(lateralDirection, -1f, 1f)
                * keeperReboundLateralBoost;
            rebound.y = Mathf.Max(0.65f, Mathf.Abs(incoming.y) * 0.35f);
            body.velocity = Vector3.ClampMagnitude(rebound, keeperReboundMaxSpeed);
            body.angularVelocity *= 0.45f;

            SetOwner(null);
            lastKicker = null;
            kickerClaimBlockedUntil = 0f;
            lastTouchTime = Time.time;
            return true;
        }

        public bool TryClaim(PlayerMotor player, float distance = -1f)
        {
            if (!player) return false;
            if (owner && owner != player) return false;
            // Prevent the passer/shooter from instantly reclaiming a slow pass
            // while the ball is still beside their feet.
            if (!owner && player == lastKicker && Time.time < kickerClaimBlockedUntil)
                return false;

            float allowedDistance = distance > 0f ? distance : claimDistance;
            if (Vector3.Distance(player.transform.position, transform.position) > allowedDistance)
                return false;

            // A controlled first touch can receive a moving pass without
            // snapping the ball from an unrealistic distance or speed.
            PlayerActions receiverActions = player.GetComponent<PlayerActions>();
            float controlQuality = receiverActions ? receiverActions.ControlQuality : 1f;
            float skill01 = Mathf.InverseLerp(0.85f, 1.15f, controlQuality);
            float effectiveMaxClaimSpeed = maxClaimSpeed * Mathf.Lerp(0.9f, 1.1f, skill01);
            if (body.velocity.magnitude > effectiveMaxClaimSpeed) return false;

            bool receivingMovingBall = body.velocity.sqrMagnitude > 0.25f;
            float receiveAlignment = 0f;
            float receiveSide = 1f;
            float incomingSpeed01 = Mathf.InverseLerp(2f, effectiveMaxClaimSpeed,
                body.velocity.magnitude);
            Vector3 incomingDirection = receivingMovingBall
                ? Vector3.ProjectOnPlane(body.velocity, Vector3.up).normalized : Vector3.zero;
            if (receivingMovingBall && incomingDirection.sqrMagnitude > 0.01f)
            {
                // A stationary receiver turns toward the pass source before the first touch.
                if (!player.HasMoveInput) player.FaceDirection(-incomingDirection, 0.3f);
                receiveSide = Vector3.Dot(incomingDirection, player.transform.right) >= 0f ? 1f : -1f;
            }
            SetOwner(player);
            if (receivingMovingBall)
            {
                Vector3 intendedDirection = player.HasMoveInput
                    ? player.MoveDirection.normalized : player.transform.forward;
                receiveAlignment = incomingDirection.sqrMagnitude > 0.01f
                    ? Vector3.Dot(incomingDirection, intendedDirection) : 0f;
                float angleBonus = Mathf.Lerp(0f, alignedTouchBonus,
                    Mathf.InverseLerp(-0.5f, 0.8f, receiveAlignment));
                float skillRetention = Mathf.Lerp(0.24f, 0.12f,
                    Mathf.InverseLerp(0.85f, 1.15f, controlQuality));
                // Faster passes demand more absorption; technique and body alignment
                // preserve control without making powerful passes impossible to receive.
                float speedAbsorption = Mathf.Lerp(0f, 0.065f, incomingSpeed01);
                float retention = Mathf.Clamp(skillRetention + angleBonus - speedAbsorption,
                    firstTouchMinimumRetention, firstTouchMaximumRetention);
                body.velocity *= retention;
                float spinRetention = Mathf.Lerp(firstTouchSpinRetention * 0.8f,
                    firstTouchSpinRetention * 0.55f,
                    Mathf.InverseLerp(0.85f, 1.15f, controlQuality));
                body.angularVelocity *= spinRetention;
            }
            firstTouchCarryDistance = player.HasMoveInput
                ? Mathf.Lerp(0.12f, 0.3f, Mathf.InverseLerp(-0.5f, 0.9f, receiveAlignment))
                : 0f;
            firstTouchCarryUntil = player.HasMoveInput ? Time.time + 0.18f : 0f;
            lastTouchTime = Time.time;
            PlayerVisualAnimator receiverAnimator = player.GetComponent<PlayerVisualAnimator>();
            if (receiverAnimator) receiverAnimator.PlayReceive(receiveAlignment, receiveSide);
            return true;
        }

        public bool TrySteal(PlayerMotor challenger, float distance = 1.5f)
        {
            if (!challenger) return false;
            if (!owner) return TryClaim(challenger, distance);
            if (owner == challenger) return false;
            float effectiveStealDistance = distance;
            if (ownerActions && ownerActions.IsShielding)
            {
                Vector3 challengerDirection = challenger.transform.position - owner.transform.position;
                challengerDirection.y = 0f;
                float approachFromFront = challengerDirection.sqrMagnitude > 0.001f
                    ? Vector3.Dot(owner.transform.forward, challengerDirection.normalized) : 0f;
                // A braced player protects the ball best when the opponent must get through the body.
                float shieldResistance = Mathf.Lerp(0.58f, 0.82f,
                    Mathf.InverseLerp(-0.8f, 0.8f, approachFromFront));
                effectiveStealDistance *= shieldResistance;
            }
            if (Vector3.Distance(challenger.transform.position, transform.position) > effectiveStealDistance)
                return false;

            SetOwner(challenger);
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            lastTouchTime = Time.time;
            return true;
        }

        public void Release(PlayerMotor player)
        {
            if (owner == player) SetOwner(null);
        }

        public void ResetBall()
        {
            SetOwner(null);
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            // Move the interpolated Rigidbody directly so its physics pose and
            // rendered Transform cannot drift apart during kickoff/reset.
            body.position = kickoffPoint ? kickoffPoint.position : Vector3.up * 0.25f;
            body.rotation = Quaternion.identity;
            dribblePhase = 0f;
            lastControlDirection = Vector3.zero;
            lastFeintOwner = null;
            lastFeintAt = -10f;
            firstTouchCarryUntil = 0f;
            firstTouchCarryDistance = 0f;
            lastKicker = null;
            kickerClaimBlockedUntil = 0f;
            finesseCurveUntil = 0f;
        }
    }
}
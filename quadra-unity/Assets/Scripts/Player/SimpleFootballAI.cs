using UnityEngine;

namespace Quadra
{
    [RequireComponent(typeof(PlayerMotor))]
    public class SimpleFootballAI : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private BallController ball;
        [SerializeField] private Transform homePosition;
        [SerializeField] private bool chaseBall;
        [SerializeField] private float decisionRadius = 8f;
        [SerializeField] private float kickDistance = 1.35f;
        [SerializeField, Min(0.5f)] private float challengeDecisionDistance = 1.8f;
        [SerializeField] private PlayerActions actions;
        [SerializeField] private PlayerMotor[] teammates;
        [SerializeField] private PlayerMotor[] opponents;
        [SerializeField] private float actionCooldown = 1.1f;
        [SerializeField, Range(0.1f, 0.8f)] private float failedChallengeRetryDelay = 0.32f;
        [SerializeField, Range(0.4f, 1.5f)] private float successfulChallengeRecovery = 0.95f;
        [SerializeField] private float stopDistance = 0.7f;
        [SerializeField] private Vector3 attackGoalPosition;
        [SerializeField] private float shootingDecisionDistance = 6.5f;
        [SerializeField, Range(0.5f, 2f)] private float shotLaneClearance = 0.95f;
        [SerializeField, Range(0f, 5f)] private float maxShotLaneRisk = 1.6f;
        [SerializeField, Range(0.5f, 2f)] private float shotTargetOffset = 1.25f;
        [SerializeField, Range(0f, 2.5f)] private float passLeadDistance = 1.2f;
        [SerializeField] private float looseBallLeadTime = 0.18f;
        [SerializeField] private float maxLooseBallLead = 1.8f;
        [SerializeField, Range(0.05f, 0.3f)] private float carrierInterceptLeadTime = 0.14f;
        [SerializeField, Range(0.2f, 0.9f)] private float maxCarrierInterceptLead = 0.65f;
        [SerializeField, Min(0.5f)] private float teammateSeparationRadius = 1.35f;
        [SerializeField, Range(0f, 2f)] private float teammateSeparationWeight = 0.85f;
        [SerializeField, Min(1f)] private float sprintStartDistance = 4.5f;
        [SerializeField, Min(0.5f)] private float sprintStopDistance = 2.1f;
        private float nextActionTime;
        private bool hasTacticalOrder;
        private Vector3 tacticalSupportPoint;
        private GoalkeeperAI[] goalkeepers;
        private static GoalkeeperAI[] sharedGoalkeepers;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSharedGoalkeeperCache()
        {
            sharedGoalkeepers = null;
        }

        private static GoalkeeperAI[] GetSharedGoalkeepers()
        {
            // Each generated match has exactly two goalkeepers. Require both
            // cached references to remain alive so a scene transition cannot
            // leave one stale goalkeeper in the shared array.
            bool cacheIsValid = sharedGoalkeepers != null && sharedGoalkeepers.Length == 2;
            if (cacheIsValid)
            {
                for (int i = 0; i < sharedGoalkeepers.Length; i++)
                {
                    if (!sharedGoalkeepers[i])
                    {
                        cacheIsValid = false;
                        break;
                    }
                }
            }

            if (!cacheIsValid)
                sharedGoalkeepers = FindObjectsOfType<GoalkeeperAI>();

            return sharedGoalkeepers;
        }

        private void Awake()
        {
            if (!motor) motor = GetComponent<PlayerMotor>();
            if (!actions) actions = GetComponent<PlayerActions>();
            // All six field-player AIs share one scene lookup instead of each
            // scanning the hierarchy independently during initialization.
            goalkeepers = GetSharedGoalkeepers();
        }

        public void ResetForKickoff()
        {
            hasTacticalOrder = false;
            chaseBall = false;
            tacticalSupportPoint = transform.position;
            nextActionTime = Time.time;
            if (actions)
            {
                actions.EndShield();
                actions.EndContain();
                actions.EndSprint();
                actions.CancelShotCharge();
            }
        }

        public void SetTacticalOrder(bool shouldChaseBall, Vector3 supportPoint)
        {
            hasTacticalOrder = true;
            chaseBall = shouldChaseBall;
            tacticalSupportPoint = supportPoint;
        }

        public void SetAttackGoal(Vector3 goalPosition)
        {
            attackGoalPosition = goalPosition;
        }

        public void SetTeammates(PlayerMotor[] teamPlayers)
        {
            teammates = teamPlayers;
        }

        private bool TryGetBestPassTarget(out Vector3 targetPosition)
        {
            Vector3 attackDirection = attackGoalPosition - transform.position;
            attackDirection.y = 0f;
            if (attackDirection.sqrMagnitude < 0.01f)
                attackDirection = transform.forward;
            attackDirection.Normalize();

            PlayerMotor bestPlayer = null;
            Vector3 bestTarget = Vector3.zero;
            float bestScore = float.MaxValue;
            if (teammates != null)
            {
                for (int i = 0; i < teammates.Length; i++)
                {
                    PlayerMotor candidate = teammates[i];
                    if (!candidate || candidate == motor) continue;

                    // Lead a moving teammate into the space they are running toward,
                    // instead of aiming every pass at the receiver's current feet.
                    Vector3 receiverPosition = candidate.transform.position;
                    Vector3 receiverMovement = candidate.MoveDirection;
                    receiverMovement.y = 0f;
                    receiverPosition += Vector3.ClampMagnitude(receiverMovement * passLeadDistance,
                        passLeadDistance);

                    Vector3 offset = receiverPosition - transform.position;
                    offset.y = 0f;
                    float distance = offset.magnitude;
                    float forwardProgress = Vector3.Dot(offset, attackDirection);
                    if (distance < 1.5f || distance > 10f || forwardProgress < -0.75f) continue;

                    float lateralDistance = (offset - attackDirection * forwardProgress).magnitude;
                    float lanePenalty = 0f;
                    float receiverPressure = 0f;
                    if (opponents != null)
                    {
                        Vector3 passerPosition = transform.position;
                        passerPosition.y = 0f;
                        receiverPosition.y = 0f;
                        Vector3 passSegment = receiverPosition - passerPosition;
                        float segmentLengthSquared = passSegment.sqrMagnitude;
                        for (int j = 0; j < opponents.Length; j++)
                        {
                            PlayerMotor defender = opponents[j];
                            if (!defender) continue;
                            Vector3 defenderPosition = defender.transform.position;
                            defenderPosition.y = 0f;
                            float projection = segmentLengthSquared > 0.001f
                                ? Mathf.Clamp01(Vector3.Dot(defenderPosition - passerPosition, passSegment) / segmentLengthSquared)
                                : 0f;
                            float distanceToLane = Vector3.Distance(defenderPosition, passerPosition + passSegment * projection);
                            if (projection > 0.08f && projection < 0.92f && distanceToLane < 1.15f)
                                lanePenalty += (1.15f - distanceToLane) * 2.4f;
                            float distanceToReceiver = Vector3.Distance(defenderPosition, receiverPosition);
                            if (distanceToReceiver < 2.2f)
                                receiverPressure += (2.2f - distanceToReceiver) * 1.1f;
                        }
                    }
                    float score = distance + lateralDistance * 0.35f - forwardProgress * 0.2f
                        + lanePenalty + receiverPressure;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestPlayer = candidate;
                        bestTarget = receiverPosition;
                    }
                }
            }

            targetPosition = bestPlayer ? bestTarget : Vector3.zero;
            return bestPlayer != null;
        }

        private float GetShotLaneRisk(Vector3 target)
        {
            Vector3 origin = transform.position;
            origin.y = 0f;
            target.y = 0f;
            Vector3 segment = target - origin;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared < 0.01f || opponents == null) return 0f;

            float risk = 0f;
            for (int i = 0; i < opponents.Length; i++)
            {
                PlayerMotor defender = opponents[i];
                if (!defender) continue;
                Vector3 position = defender.transform.position;
                position.y = 0f;
                float projection = Mathf.Clamp01(Vector3.Dot(position - origin, segment) / lengthSquared);
                if (projection < 0.08f || projection > 0.94f) continue;
                float laneDistance = Vector3.Distance(position, origin + segment * projection);
                if (laneDistance < shotLaneClearance)
                    risk += (shotLaneClearance - laneDistance) * 2f;
            }
            return risk;
        }

        private Vector3 GetBestShotTarget(out float laneRisk)
        {
            Vector3 bestTarget = attackGoalPosition;
            laneRisk = float.MaxValue;
            float bestScore = float.MaxValue;
            GoalkeeperAI opposingKeeper = null;
            float keeperGoalDistance = float.MaxValue;
            if (goalkeepers != null)
            {
                for (int i = 0; i < goalkeepers.Length; i++)
                {
                    GoalkeeperAI keeper = goalkeepers[i];
                    if (!keeper) continue;
                    float distance = Vector3.Distance(keeper.transform.position, attackGoalPosition);
                    if (distance < keeperGoalDistance)
                    {
                        keeperGoalDistance = distance;
                        opposingKeeper = keeper;
                    }
                }
            }

            for (int side = -1; side <= 1; side++)
            {
                Vector3 candidate = attackGoalPosition + Vector3.right * (side * shotTargetOffset);
                float risk = GetShotLaneRisk(candidate);
                float keeperCoverage = opposingKeeper
                    ? Mathf.Max(0f, 1.45f - Mathf.Abs(candidate.x - opposingKeeper.transform.position.x))
                    : 0f;
                float score = risk * 2f + keeperCoverage * 1.05f + Mathf.Abs(side) * 0.12f;
                if (score < bestScore)
                {
                    bestScore = score;
                    laneRisk = risk;
                    bestTarget = candidate;
                }
            }
            return bestTarget;
        }

        private Vector3 GetBallChasePoint()
        {
            Vector3 point = ball.transform.position;
            // When the ball is loose, run toward its short-term projected position
            // instead of following its current position and arriving too late.
            Vector3 horizontalVelocity = ball.Velocity;
            horizontalVelocity.y = 0f;
            if (ball.Owner == null)
            {
                // Loose-ball pursuit uses a short projection; team coordination
                // supplies the longer friction-aware interception estimate.
                Vector3 lead = horizontalVelocity * looseBallLeadTime;
                point += Vector3.ClampMagnitude(lead, maxLooseBallLead);
            }
            else if (ball.Owner != motor)
            {
                // When defending, aim at the carrier's near-future ball position
                // rather than trailing the current attachment point.
                Vector3 carrierLead = horizontalVelocity * carrierInterceptLeadTime;
                point += Vector3.ClampMagnitude(carrierLead, maxCarrierInterceptLead);
            }
            return point;
        }

        // Adds local steering away from nearby teammates to reduce bunching during support runs.
        private float GetNearestOpponentDistance()
        {
            if (opponents == null) return float.MaxValue;
            float nearest = float.MaxValue;
            for (int i = 0; i < opponents.Length; i++)
            {
                PlayerMotor opponent = opponents[i];
                if (!opponent) continue;
                float distance = Vector3.Distance(transform.position, opponent.transform.position);
                if (distance < nearest) nearest = distance;
            }
            return nearest;
        }

        private Vector3 GetTeammateSeparation()
        {
            if (teammates == null || teammateSeparationWeight <= 0f) return Vector3.zero;
            Vector3 separation = Vector3.zero;
            for (int i = 0; i < teammates.Length; i++)
            {
                PlayerMotor teammate = teammates[i];
                if (!teammate || teammate == motor) continue;
                Vector3 away = transform.position - teammate.transform.position;
                away.y = 0f;
                float distance = away.magnitude;
                if (distance < 0.01f || distance >= teammateSeparationRadius) continue;
                float strength = 1f - distance / teammateSeparationRadius;
                separation += away.normalized * strength;
            }
            return Vector3.ClampMagnitude(separation, 1f) * teammateSeparationWeight;
        }

        private void Update()
        {
            if (!motor || !ball) return;

            Vector3 target = homePosition ? homePosition.position : transform.position;
            float distanceToBall = Vector3.Distance(transform.position, ball.transform.position);
            if (ball.Owner == motor)
                target = attackGoalPosition;
            else if (hasTacticalOrder)
                target = chaseBall ? GetBallChasePoint() : tacticalSupportPoint;
            else if (chaseBall || distanceToBall < decisionRadius)
                target = GetBallChasePoint();

            Vector3 delta = target - transform.position;
            delta.y = 0f;
            bool opponentFeintingNearby = ball.Owner && ball.Owner != motor
                && ball.LastFeintOwner == ball.Owner && Time.time - ball.LastFeintAt < 0.28f
                && distanceToBall < 2.1f;
            if (opponentFeintingNearby)
            {
                // Avoid the cut lane and recover from an angle instead of freezing.
                Vector3 attackerRight = ball.LastFeintOwner.transform.right;
                Vector3 feintEscape = -attackerRight * ball.LastFeintSide;
                Vector3 awayFromCarrier = transform.position - ball.LastFeintOwner.transform.position;
                awayFromCarrier.y = 0f;
                Vector3 recoveryDirection = Vector3.ClampMagnitude(
                    feintEscape * 0.72f + awayFromCarrier.normalized * 0.48f, 1f);
                motor.SetWorldDirection(recoveryDirection);
                if (actions)
                {
                    actions.EndShield();
                    actions.EndSprint();
                }
                return;
            }

            Vector3 desiredDirection = delta.magnitude > stopDistance ? delta.normalized : Vector3.zero;
            Vector3 separation = GetTeammateSeparation();
            if (desiredDirection.sqrMagnitude > 0.001f)
                desiredDirection = Vector3.ClampMagnitude(desiredDirection + separation, 1f);
            else
                desiredDirection = Vector3.ClampMagnitude(separation, 1f);
            motor.SetWorldDirection(desiredDirection);

            if (actions)
            {
                if (ball.Owner == motor && GetNearestOpponentDistance() <= 1.65f)
                {
                    actions.BeginShield();
                }
                else
                {
                    actions.EndShield();
                    if (delta.magnitude >= sprintStartDistance && desiredDirection.sqrMagnitude > 0.02f)
                        actions.BeginSprint();
                    else if (delta.magnitude <= sprintStopDistance || desiredDirection.sqrMagnitude <= 0.02f)
                        actions.EndSprint();
                }
            }

            if (!actions || Time.time < nextActionTime) return;

            if (ball.Owner == motor && distanceToBall <= kickDistance)
            {
                nextActionTime = Time.time + actionCooldown;
                float distanceToGoal = Vector3.Distance(transform.position,
                    new Vector3(attackGoalPosition.x, transform.position.y, attackGoalPosition.z));
                if (distanceToGoal <= shootingDecisionDistance)
                {
                    float shotRisk;
                    Vector3 shotTarget = GetBestShotTarget(out shotRisk);
                    Vector3 passTarget;
                    bool hasSafePass = TryGetBestPassTarget(out passTarget);
                    if (shotRisk <= maxShotLaneRisk || !hasSafePass)
                        actions.ShootAt(shotTarget);
                    else
                        actions.PassAt(passTarget);
                }
                else
                {
                    Vector3 passTarget;
                    if (TryGetBestPassTarget(out passTarget))
                        actions.PassAt(passTarget);
                    else
                        actions.ShootAt(attackGoalPosition);
                }
            }
            else if (ball.Owner != null && ball.Owner != motor
                && distanceToBall <= challengeDecisionDistance)
            {
                // Start the body challenge before reaching the ball's pickup radius.
                // BodyChallenge still enforces player-to-player and ball proximity checks.
                bool wonChallenge = actions.BodyChallenge();
                // A failed contest should not freeze the defender for a full
                // offensive action cycle; allow a quick retry if contact remains possible.
                nextActionTime = Time.time + (wonChallenge
                    ? successfulChallengeRecovery : failedChallengeRetryDelay);
            }
        }
    }
}
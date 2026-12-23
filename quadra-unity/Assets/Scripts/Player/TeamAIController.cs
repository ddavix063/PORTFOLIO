using UnityEngine;

namespace Quadra
{
    /// <summary>
    /// Coordinates the off-ball behavior of one team: one eligible AI pressures the ball,
    /// while the remaining AI players move into support lanes.
    /// </summary>
    public class TeamAIController : MonoBehaviour
    {
        [SerializeField] private PlayerMotor[] players;
        [SerializeField] private PlayerMotor[] opponents;
        [SerializeField] private BallController ball;
        [SerializeField] private bool attackPositiveZ = true;
        [SerializeField] private float decisionInterval = 0.2f;
        [SerializeField] private float supportDepth = 2.2f;
        [SerializeField] private float supportWidth = 3f;
        [SerializeField, Range(0f, 3f)] private float supportLanePreferenceWeight = 1.35f;
        [Header("Off-Ball Receiving Movement")]
        [SerializeField, Range(0.5f, 3.5f)] private float receivingLeadDistance = 1.6f;
        [SerializeField, Range(1.5f, 4.5f)] private float receiverMinimumSeparation = 2.4f;
        [SerializeField, Range(0.2f, 2f)] private float receivingSpaceWeight = 1.1f;
        [SerializeField, Range(0f, 1.5f)] private float receivingLaneRiskWeight = 0.85f;
        [SerializeField] private Vector2 courtHalfExtents = new Vector2(8.5f, 7.2f);
        [Header("Loose Ball Recovery")]
        [SerializeField, Range(0.1f, 1.2f)] private float interceptHorizon = 0.8f;
        [SerializeField, Range(0.05f, 0.3f)] private float interceptSampleStep = 0.1f;
        [SerializeField, Range(3f, 8f)] private float interceptSpeedEstimate = 5.2f;
        [SerializeField, Range(0.1f, 1.2f)] private float looseBallDeceleration = 0.55f;
        [SerializeField, Range(0f, 2f)] private float looseBallSupportSpread = 1.15f;
        [Header("Pass Reception")]
        [SerializeField, Range(0.4f, 1.8f)] private float passReceptionHorizon = 1.25f;
        [SerializeField, Range(0.05f, 0.25f)] private float passReceptionSampleStep = 0.1f;
        [SerializeField, Range(0.5f, 2.5f)] private float passReceptionLaneRadius = 1.65f;
        [SerializeField, Range(0.1f, 1.5f)] private float passReceptionArrivalWeight = 0.75f;
        [SerializeField, Range(0.1f, 1.2f)] private float passReceptionDeceleration = 0.48f;
        [SerializeField, Range(0f, 2f)] private float passReceptionContestWeight = 0.85f;
        [Header("Pressure Support")]
        [SerializeField, Range(1f, 4f)] private float carrierPressureDistance = 2.35f;
        [SerializeField, Range(0.4f, 1.8f)] private float pressureOutletDepth = 1.05f;
        [SerializeField, Range(0.3f, 1.5f)] private float pressureOutletDuration = 0.75f;
        [SerializeField, Range(0.5f, 2.5f)] private float passLaneClearance = 1.25f;
        [Header("Defensive Shape")]
        [SerializeField, Range(0.6f, 2.2f)] private float markingDepth = 1.15f;
        [SerializeField, Range(0.8f, 3.5f)] private float centralCoverDepth = 2.1f;
        [SerializeField, Range(0.5f, 2.5f)] private float coverLaneSpacing = 1.1f;

        private float nextDecisionTime;
        private float automaticOutletUntil;
        private int automaticOutletIndex = -1;
        private PlayerMotor automaticOutletCarrier;
        private bool secondManPressRequested;
        private float attackingRunUntil;
        [Header("Defensive Transition")]
        [SerializeField, Range(0.3f, 2f)] private float transitionRecoveryDuration = 1.1f;
        [SerializeField, Range(0.8f, 4f)] private float transitionRetreatDepth = 2.4f;
        [SerializeField, Range(0.4f, 1.5f)] private float transitionCompactSpacing = 0.85f;

        private float defensiveTransitionUntil;
        [Header("Offensive Transition")]
        [SerializeField, Range(0.4f, 2.5f)] private float counterAttackDuration = 1.6f;
        [SerializeField, Range(0.5f, 2.5f)] private float counterAttackSupportDepth = 1.25f;
        [SerializeField, Range(0.8f, 3.5f)] private float counterAttackRunnerDepth = 2.1f;

        private float counterAttackUntil;
        private int counterAttackRunnerIndex = -1;
        private PlayerMotor counterAttackCarrier;
        private bool previousTeamHadPossession;
        private static readonly float[] SupportLanes = { -1f, 0f, 1f };

        public void ResetForKickoff()
        {
            nextDecisionTime = Time.time;
            automaticOutletUntil = 0f;
            automaticOutletIndex = -1;
            automaticOutletCarrier = null;
            secondManPressRequested = false;
            attackingRunUntil = 0f;
            defensiveTransitionUntil = 0f;
            counterAttackUntil = 0f;
            counterAttackRunnerIndex = -1;
            counterAttackCarrier = null;
            previousTeamHadPossession = false;

            if (players == null) return;
            for (int i = 0; i < players.Length; i++)
            {
                PlayerMotor player = players[i];
                if (!player) continue;
                SimpleFootballAI ai = player.GetComponent<SimpleFootballAI>();
                if (ai) ai.ResetForKickoff();
            }
        }

        public void TriggerAttackingRun()
        {
            attackingRunUntil = Time.time + 1.45f;
            nextDecisionTime = 0f;
        }

        public void SetSecondManPress(bool active)
        {
            secondManPressRequested = active;
            nextDecisionTime = 0f;
        }

        private void Update()
        {
            if (!ball || players == null || Time.time < nextDecisionTime) return;
            nextDecisionTime = Time.time + Mathf.Max(0.05f, decisionInterval);
            UpdateTeamOrders();
        }

        private Vector3 GetBestSupportPoint(PlayerMotor player, int playerIndex, Vector3 carrierPosition,
            Vector3 attackDirection)
        {
            Vector3 right = Vector3.right;
            float carrierPace = ball.Owner ? ball.Owner.ActualSpeedNormalized : 0f;
            float depth = supportDepth + (playerIndex % 2) * 1.1f
                + Mathf.Clamp01(carrierPace) * 0.7f;
            float dynamicWidth = supportWidth * Mathf.Lerp(1f, 1.16f, carrierPace);
            float sidelinePressure = Mathf.InverseLerp(
                courtHalfExtents.x * 0.45f, courtHalfExtents.x, Mathf.Abs(carrierPosition.x));
            dynamicWidth *= Mathf.Lerp(1f, 0.72f, sidelinePressure);
            Vector3 bestPoint = carrierPosition + attackDirection * depth;
            float bestScore = float.MaxValue;
            float preferredLane = SupportLanes[playerIndex % SupportLanes.Length];

            // Lead the receiver into the space the moving carrier is approaching.
            Vector3 carrierMovement = ball.Owner ? ball.Owner.MoveDirection : Vector3.zero;
            carrierMovement.y = 0f;
            if (carrierMovement.sqrMagnitude > 0.01f)
                carrierMovement.Normalize();
            else
                carrierMovement = attackDirection;

            Vector3 leadOffset = carrierMovement * receivingLeadDistance;
            leadOffset = Vector3.ProjectOnPlane(leadOffset, attackDirection) * 0.35f
                + attackDirection * Mathf.Max(0f, Vector3.Dot(leadOffset, attackDirection));

            // Three depths by three lanes: each AI receiver can select a distinct
            // reachable pocket instead of converging on one fixed support point.
            for (int depthStep = 0; depthStep < 3; depthStep++)
            {
                float depthOffset = (depthStep - 1) * 1.15f;
                for (int laneIndex = 0; laneIndex < SupportLanes.Length; laneIndex++)
                {
                    Vector3 candidate = carrierPosition + attackDirection * (depth + depthOffset)
                        + right * (SupportLanes[laneIndex] * dynamicWidth) + leadOffset;
                    candidate.x = Mathf.Clamp(candidate.x, -courtHalfExtents.x, courtHalfExtents.x);
                    candidate.z = Mathf.Clamp(candidate.z, -courtHalfExtents.y, courtHalfExtents.y);

                    float nearestOpponent = 6f;
                    if (opponents != null)
                    {
                        for (int j = 0; j < opponents.Length; j++)
                        {
                            PlayerMotor opponent = opponents[j];
                            if (!opponent) continue;
                            nearestOpponent = Mathf.Min(nearestOpponent,
                                Vector3.Distance(candidate, opponent.transform.position));
                        }
                    }

                    float teammateCrowding = 0f;
                    if (players != null)
                    {
                        for (int j = 0; j < players.Length; j++)
                        {
                            PlayerMotor teammate = players[j];
                            if (!teammate || teammate == player || teammate == ball.Owner) continue;
                            float spacing = Vector3.Distance(candidate, teammate.transform.position);
                            if (spacing < receiverMinimumSeparation)
                                teammateCrowding += (receiverMinimumSeparation - spacing) * 1.9f;
                        }
                    }

                    float carrierDistance = Vector3.Distance(candidate, carrierPosition);
                    float connectionPenalty = carrierDistance < 1.8f
                        ? (1.8f - carrierDistance) * 2.2f
                        : carrierDistance > 7.2f ? (carrierDistance - 7.2f) * 0.9f : 0f;
                    float laneRisk = GetPassLaneRisk(carrierPosition, candidate);
                    float lanePreferencePenalty = Mathf.Abs(SupportLanes[laneIndex] - preferredLane)
                        * supportLanePreferenceWeight;
                    float reachCost = Vector3.Distance(player.transform.position, candidate) * 0.16f;
                    float spaceReward = Mathf.Min(nearestOpponent, 5f) * receivingSpaceWeight;
                    float score = reachCost + teammateCrowding + connectionPenalty
                        + laneRisk * receivingLaneRiskWeight + lanePreferencePenalty - spaceReward;

                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestPoint = candidate;
                    }
                }
            }

            return bestPoint;
        }

        private PlayerMotor GetDefensiveMark(int defenderIndex, int chaserIndex)
        {
            if (opponents == null || opponents.Length == 0 || players == null) return null;

            // Assign opponents greedily in defender order. Each covering defender
            // receives a different mark whenever enough opponents are available.
            bool[] assigned = new bool[opponents.Length];
            PlayerMotor selectedForDefender = null;
            for (int slot = 0; slot <= defenderIndex && slot < players.Length; slot++)
            {
                if (slot == chaserIndex) continue;
                PlayerMotor defender = players[slot];
                SimpleFootballAI defenderAI = defender ? defender.GetComponent<SimpleFootballAI>() : null;
                if (!defender || !defenderAI || !defenderAI.isActiveAndEnabled) continue;

                int bestOpponentIndex = -1;
                float bestScore = float.MaxValue;
                for (int j = 0; j < opponents.Length; j++)
                {
                    PlayerMotor opponent = opponents[j];
                    if (!opponent || assigned[j]) continue;

                    float distance = Vector3.Distance(defender.transform.position, opponent.transform.position);
                    float ballThreat = ball && ball.Owner == opponent ? 0.35f : 0f;
                    float score = distance - ballThreat;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestOpponentIndex = j;
                    }
                }

                // If there are fewer opponents than covering defenders, allow
                // the closest mark to be shared rather than leaving a defender idle.
                if (bestOpponentIndex < 0)
                {
                    for (int j = 0; j < opponents.Length; j++)
                    {
                        PlayerMotor opponent = opponents[j];
                        if (!opponent) continue;
                        float score = Vector3.Distance(defender.transform.position, opponent.transform.position);
                        if (score < bestScore)
                        {
                            bestScore = score;
                            bestOpponentIndex = j;
                        }
                    }
                }

                if (bestOpponentIndex >= 0)
                {
                    selectedForDefender = opponents[bestOpponentIndex];
                    assigned[bestOpponentIndex] = true;
                }
            }

            return selectedForDefender;
        }

        private Vector3 GetDefensiveSupportPoint(PlayerMotor markedOpponent, int defenderIndex,
            int chaserIndex, Vector3 attackDirection, Vector3 ballPosition)
        {
            Vector3 ownGoalDirection = -attackDirection;
            Vector3 lateral = Vector3.right;
            Vector3 markPosition = markedOpponent ? markedOpponent.transform.position : ballPosition;
            Vector3 goalSideMark = markPosition + ownGoalDirection * markingDepth;

            // If the marked opponent has possession, shade the central route toward
            // our goal instead of following the carrier directly into the ball.
            if (markedOpponent && ball.Owner == markedOpponent)
            {
                float lane = (defenderIndex - (players.Length - 1) * 0.5f) * coverLaneSpacing;
                Vector3 coverPoint = ballPosition + ownGoalDirection * centralCoverDepth
                    + lateral * lane;
                return Vector3.Lerp(goalSideMark, coverPoint, 0.62f);
            }

            // Keep the defender goal-side while avoiding a straight-line collapse
            // onto the same opponent or the pressing teammate.
            float lateralOffset = (defenderIndex - (players.Length - 1) * 0.5f) * coverLaneSpacing;
            Vector3 support = goalSideMark + lateral * lateralOffset;
            if (chaserIndex >= 0 && defenderIndex != chaserIndex)
            {
                PlayerMotor pressingPlayer = players[chaserIndex];
                if (pressingPlayer)
                {
                    Vector3 toPressingPlayer = support - pressingPlayer.transform.position;
                    toPressingPlayer.y = 0f;
                    if (toPressingPlayer.magnitude < 1.35f && toPressingPlayer.sqrMagnitude > 0.01f)
                        support += toPressingPlayer.normalized * (1.35f - toPressingPlayer.magnitude);
                }
            }
            return support;
        }

        private float GetPassLaneRisk(Vector3 start, Vector3 end)
        {
            Vector3 segment = end - start;
            segment.y = 0f;
            float lengthSquared = segment.sqrMagnitude;
            if (lengthSquared < 0.01f || opponents == null) return 0f;

            float risk = 0f;
            for (int i = 0; i < opponents.Length; i++)
            {
                PlayerMotor defender = opponents[i];
                if (!defender) continue;
                Vector3 position = defender.transform.position;
                position.y = 0f;
                float projection = Mathf.Clamp01(Vector3.Dot(position - start, segment) / lengthSquared);
                if (projection < 0.08f || projection > 0.92f) continue;
                float distance = Vector3.Distance(position, start + segment * projection);
                if (distance < passLaneClearance)
                    risk += (passLaneClearance - distance) * 1.8f;
            }
            return risk;
        }

        private int GetBestPressureOutlet(PlayerMotor carrier, Vector3 attackDirection)
        {
            if (!carrier || players == null) return -1;
            int bestIndex = -1;
            float bestScore = float.MaxValue;
            Vector3 origin = carrier.transform.position;
            origin.y = 0f;

            for (int i = 0; i < players.Length; i++)
            {
                PlayerMotor candidate = players[i];
                SimpleFootballAI candidateAI = candidate ? candidate.GetComponent<SimpleFootballAI>() : null;
                if (!candidate || candidate == carrier || !candidateAI || !candidateAI.isActiveAndEnabled) continue;

                Vector3 target = candidate.transform.position;
                target.y = 0f;
                Vector3 offset = target - origin;
                float distance = offset.magnitude;
                if (distance < 1.25f || distance > 7.5f) continue;

                float forwardProgress = Vector3.Dot(offset, attackDirection);
                float laneRisk = GetPassLaneRisk(origin, target);
                float nearestDefender = 6f;
                if (opponents != null)
                {
                    for (int j = 0; j < opponents.Length; j++)
                    {
                        PlayerMotor defender = opponents[j];
                        if (!defender) continue;
                        nearestDefender = Mathf.Min(nearestDefender,
                            Vector3.Distance(target, defender.transform.position));
                    }
                }

                float score = distance * 0.22f - Mathf.Min(nearestDefender, 4f) * 0.9f
                    + laneRisk - forwardProgress * 0.12f;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }
            return bestIndex;
        }

        private int GetBestCounterAttackRunner(PlayerMotor carrier, Vector3 attackDirection)
        {
            if (!carrier || players == null) return -1;
            int bestIndex = -1;
            float bestScore = float.MaxValue;
            Vector3 origin = carrier.transform.position;
            origin.y = 0f;

            for (int i = 0; i < players.Length; i++)
            {
                PlayerMotor candidate = players[i];
                SimpleFootballAI candidateAI = candidate ? candidate.GetComponent<SimpleFootballAI>() : null;
                if (!candidate || candidate == carrier || !candidateAI || !candidateAI.isActiveAndEnabled)
                    continue;

                Vector3 target = candidate.transform.position;
                target.y = 0f;
                Vector3 offset = target - origin;
                float forwardProgress = Vector3.Dot(offset, attackDirection);
                if (forwardProgress < -0.5f) continue;

                float nearestDefender = 6f;
                if (opponents != null)
                {
                    for (int j = 0; j < opponents.Length; j++)
                    {
                        PlayerMotor defender = opponents[j];
                        if (!defender) continue;
                        nearestDefender = Mathf.Min(nearestDefender,
                            Vector3.Distance(target, defender.transform.position));
                    }
                }

                float laneRisk = GetPassLaneRisk(origin, target);
                float score = Vector3.Distance(origin, target) * 0.12f
                    - Mathf.Min(forwardProgress, 5f) * 0.42f
                    - Mathf.Min(nearestDefender, 4f) * 0.5f
                    + laneRisk;
                if (score < bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            return bestIndex;
        }

        private bool IsOwnPlayer(PlayerMotor player)
        {
            if (!player || players == null) return false;
            for (int i = 0; i < players.Length; i++)
                if (players[i] == player) return true;
            return false;
        }

        private bool TryGetPassReceiver(out int receiverIndex, out Vector3 receivePoint)
        {
            receiverIndex = -1;
            receivePoint = ball ? ball.PhysicsPosition : Vector3.zero;
            if (!ball || players == null || !ball.LastKicker) return false;

            Vector3 origin = ball.PhysicsPosition;
            Vector3 horizontalVelocity = ball.Velocity;
            horizontalVelocity.y = 0f;
            float speed = horizontalVelocity.magnitude;
            if (speed < 1.25f) return false;

            float bestScore = float.MaxValue;
            int samples = Mathf.Max(1,
                Mathf.CeilToInt(passReceptionHorizon / passReceptionSampleStep));
            for (int i = 0; i < players.Length; i++)
            {
                PlayerMotor candidate = players[i];
                SimpleFootballAI candidateAI = candidate ? candidate.GetComponent<SimpleFootballAI>() : null;
                if (!candidate || candidate == ball.LastKicker
                    || !candidateAI || !candidateAI.isActiveAndEnabled) continue;

                for (int sample = 1; sample <= samples; sample++)
                {
                    float ballTime = Mathf.Min(sample * passReceptionSampleStep, passReceptionHorizon);
                    float travelFactor = (1f - Mathf.Exp(-passReceptionDeceleration * ballTime))
                        / Mathf.Max(0.01f, passReceptionDeceleration);
                    Vector3 point = origin + horizontalVelocity * travelFactor;
                    point.x = Mathf.Clamp(point.x, -courtHalfExtents.x, courtHalfExtents.x);
                    point.z = Mathf.Clamp(point.z, -courtHalfExtents.y, courtHalfExtents.y);
                    point.y = candidate.transform.position.y;

                    Vector3 toPoint = point - candidate.transform.position;
                    toPoint.y = 0f;
                    float travelTime = toPoint.magnitude / Mathf.Max(1f, interceptSpeedEstimate);
                    if (travelTime > ballTime + 0.18f) continue;

                    Vector3 playerOffset = candidate.transform.position - origin;
                    playerOffset.y = 0f;
                    float alongPath = Mathf.Clamp(Vector3.Dot(playerOffset, horizontalVelocity.normalized),
                        0f, speed * passReceptionHorizon);
                    Vector3 closestPathPoint = origin + horizontalVelocity.normalized * alongPath;
                    float lateralMiss = Vector3.Distance(candidate.transform.position, closestPathPoint);
                    if (lateralMiss > passReceptionLaneRadius + 1.25f) continue;

                    float opponentArrival = float.MaxValue;
                    if (opponents != null)
                    {
                        for (int opponentIndex = 0; opponentIndex < opponents.Length; opponentIndex++)
                        {
                            PlayerMotor opponent = opponents[opponentIndex];
                            if (!opponent) continue;
                            float opponentTime = Vector3.Distance(
                                opponent.transform.position, point)
                                / Mathf.Max(1f, interceptSpeedEstimate);
                            opponentArrival = Mathf.Min(opponentArrival, opponentTime);
                        }
                    }
                    float contestPenalty = opponentArrival < travelTime
                        ? (travelTime - opponentArrival) * passReceptionContestWeight : 0f;
                    float score = ballTime + travelTime * passReceptionArrivalWeight
                        + lateralMiss * 0.35f + contestPenalty;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        receiverIndex = i;
                        receivePoint = point;
                    }
                }
            }

            return receiverIndex >= 0;
        }

        private Vector3 GetLooseBallInterceptPoint(PlayerMotor player, out float arrivalScore)
        {
            Vector3 ballPosition = ball.PhysicsPosition;
            Vector3 horizontalVelocity = ball.Velocity;
            horizontalVelocity.y = 0f;

            Vector3 bestPoint = ballPosition;
            arrivalScore = float.MaxValue;
            int samples = Mathf.Max(1, Mathf.CeilToInt(interceptHorizon / interceptSampleStep));
            for (int sample = 1; sample <= samples; sample++)
            {
                float time = Mathf.Min(sample * interceptSampleStep, interceptHorizon);
                // Approximate rolling resistance so the team targets where the ball
                // is likely to be, not an unrealistic constant-velocity projection.
                float travelFactor = (1f - Mathf.Exp(-looseBallDeceleration * time))
                    / Mathf.Max(0.01f, looseBallDeceleration);
                Vector3 candidate = ballPosition + horizontalVelocity * travelFactor;
                candidate.x = Mathf.Clamp(candidate.x, -courtHalfExtents.x, courtHalfExtents.x);
                candidate.z = Mathf.Clamp(candidate.z, -courtHalfExtents.y, courtHalfExtents.y);

                float travelTime = Vector3.Distance(player.transform.position, candidate)
                    / Mathf.Max(1f, interceptSpeedEstimate);
                float score = time + travelTime;
                if (score < arrivalScore)
                {
                    arrivalScore = score;
                    bestPoint = candidate;
                }
            }

            return bestPoint;
        }

        private void UpdateTeamOrders()
        {
            int chaserIndex = -1;
            float nearestDistance = float.MaxValue;
            bool teamHasPossession = false;

            // Do not send a defender to chase a ball already controlled by a teammate.
            if (ball.Owner)
            {
                for (int i = 0; i < players.Length; i++)
                {
                    if (players[i] == ball.Owner)
                    {
                        teamHasPossession = true;
                        break;
                    }
                }
            }

            if (previousTeamHadPossession && !teamHasPossession)
                defensiveTransitionUntil = Time.time + transitionRecoveryDuration;

            Vector3 attackDirection = attackPositiveZ ? Vector3.forward : Vector3.back;
            if (!previousTeamHadPossession && teamHasPossession && ball.Owner)
            {
                counterAttackCarrier = ball.Owner;
                counterAttackRunnerIndex = GetBestCounterAttackRunner(ball.Owner, attackDirection);
                counterAttackUntil = Time.time + counterAttackDuration;
            }
            else if (!teamHasPossession)
            {
                counterAttackUntil = 0f;
                counterAttackRunnerIndex = -1;
                counterAttackCarrier = null;
            }
            else if (teamHasPossession && ball.Owner && ball.Owner != counterAttackCarrier
                && Time.time < counterAttackUntil)
            {
                // Keep the counterattack alive after a quick pass to a teammate,
                // but recalculate the runner relative to the new ball carrier.
                counterAttackCarrier = ball.Owner;
                counterAttackRunnerIndex = GetBestCounterAttackRunner(ball.Owner, attackDirection);
            }

            previousTeamHadPossession = teamHasPossession;
            bool recoveringDefensively = !teamHasPossession && Time.time < defensiveTransitionUntil;

            Vector3 looseBallInterceptPoint = ball.PhysicsPosition;
            int secondChaserIndex = -1;
            if (!teamHasPossession)
            {
                for (int i = 0; i < players.Length; i++)
                {
                    PlayerMotor player = players[i];
                    if (!player) continue;

                    SimpleFootballAI ai = player.GetComponent<SimpleFootballAI>();
                    if (!ai || !ai.isActiveAndEnabled) continue;

                    float score;
                    Vector3 candidatePoint;
                    if (ball.Owner == null)
                        candidatePoint = GetLooseBallInterceptPoint(player, out score);
                    else
                    {
                        candidatePoint = ball.PhysicsPosition;
                        score = Vector3.Distance(player.transform.position, candidatePoint)
                            / Mathf.Max(1f, interceptSpeedEstimate);
                    }

                    if (score < nearestDistance)
                    {
                        nearestDistance = score;
                        chaserIndex = i;
                        looseBallInterceptPoint = candidatePoint;
                    }
                }
            }

            // If this team played the ball, assign one receiver to its moving path
            // instead of making all teammates attack the loose ball independently.
            if (!teamHasPossession && ball.Owner == null
                && ball.LastKicker && Time.time - ball.LastTouchTime <= passReceptionHorizon
                && IsOwnPlayer(ball.LastKicker))
            {
                int receiverIndex;
                Vector3 receivePoint;
                if (TryGetPassReceiver(out receiverIndex, out receivePoint))
                {
                    chaserIndex = receiverIndex;
                    looseBallInterceptPoint = receivePoint;
                }
            }

            if (secondManPressRequested && !teamHasPossession && chaserIndex >= 0)
            {
                float secondNearestDistance = float.MaxValue;
                for (int i = 0; i < players.Length; i++)
                {
                    if (i == chaserIndex || !players[i]) continue;
                    SimpleFootballAI candidateAI = players[i].GetComponent<SimpleFootballAI>();
                    if (!candidateAI || !candidateAI.isActiveAndEnabled) continue;
                    float distance = Vector3.Distance(players[i].transform.position, ball.PhysicsPosition);
                    if (distance < secondNearestDistance)
                    {
                        secondNearestDistance = distance;
                        secondChaserIndex = i;
                    }
                }
            }

            Vector3 carrierPosition = teamHasPossession && ball.Owner
                ? ball.Owner.transform.position
                : ball.Owner == null ? looseBallInterceptPoint : ball.PhysicsPosition;
            int runnerIndex = -1;
            bool carrierUnderPressure = false;
            if (teamHasPossession && ball.Owner)
            {
                float nearestPressure = float.MaxValue;
                if (opponents != null)
                {
                    for (int i = 0; i < opponents.Length; i++)
                    {
                        if (!opponents[i]) continue;
                        nearestPressure = Mathf.Min(nearestPressure,
                            Vector3.Distance(ball.Owner.transform.position, opponents[i].transform.position));
                    }
                }
                carrierUnderPressure = nearestPressure <= carrierPressureDistance;
                if (automaticOutletCarrier != ball.Owner)
                {
                    automaticOutletCarrier = ball.Owner;
                    automaticOutletUntil = 0f;
                    automaticOutletIndex = -1;
                }
                if (carrierUnderPressure && Time.time >= automaticOutletUntil)
                {
                    automaticOutletIndex = GetBestPressureOutlet(ball.Owner, attackDirection);
                    automaticOutletUntil = Time.time + pressureOutletDuration;
                }
                if (!carrierUnderPressure && Time.time >= automaticOutletUntil)
                    automaticOutletIndex = -1;
                if (Time.time < automaticOutletUntil && automaticOutletIndex >= 0)
                    runnerIndex = automaticOutletIndex;
            }
            if (teamHasPossession && runnerIndex < 0 && Time.time < counterAttackUntil
                && ball.Owner == counterAttackCarrier)
                runnerIndex = counterAttackRunnerIndex;

            if (teamHasPossession && runnerIndex < 0 && Time.time < attackingRunUntil)
            {
                float nearestCarrierDistance = float.MaxValue;
                for (int i = 0; i < players.Length; i++)
                {
                    PlayerMotor candidate = players[i];
                    if (!candidate || candidate == ball.Owner) continue;
                    SimpleFootballAI candidateAI = candidate.GetComponent<SimpleFootballAI>();
                    if (!candidateAI || !candidateAI.isActiveAndEnabled) continue;
                    float distance = Vector3.Distance(candidate.transform.position, carrierPosition);
                    if (distance < nearestCarrierDistance)
                    {
                        nearestCarrierDistance = distance;
                        runnerIndex = i;
                    }
                }
            }

            for (int i = 0; i < players.Length; i++)
            {
                PlayerMotor player = players[i];
                if (!player) continue;

                SimpleFootballAI ai = player.GetComponent<SimpleFootballAI>();
                if (!ai || !ai.isActiveAndEnabled) continue;

                bool isChaser = i == chaserIndex || i == secondChaserIndex;
                float lane = (i - (players.Length - 1) * 0.5f) * supportWidth;
                Vector3 supportDirection = teamHasPossession ? attackDirection : -attackDirection;
                Vector3 supportPoint;
                if (!teamHasPossession && !isChaser && opponents != null && opponents.Length > 0)
                {
                    // Each covering defender tracks a different opposing player,
                    // staying goal-side rather than collapsing onto the ball.
                    PlayerMotor markedOpponent = GetDefensiveMark(i, chaserIndex);
                    supportPoint = GetDefensiveSupportPoint(markedOpponent, i, chaserIndex,
                        attackDirection, ball.PhysicsPosition);
                }
                else if (teamHasPossession)
                {
                    supportPoint = GetBestSupportPoint(player, i, carrierPosition, attackDirection);
                    if (Time.time < counterAttackUntil && ball.Owner == counterAttackCarrier
                        && player != ball.Owner)
                        supportPoint += attackDirection * counterAttackSupportDepth;
                    if (i == runnerIndex)
                        supportPoint += attackDirection * (Time.time < counterAttackUntil
                            ? counterAttackRunnerDepth
                            : carrierUnderPressure ? pressureOutletDepth : 2.15f);
                }
                else if (ball.Owner == null)
                {
                    // Teammates spread around the best interception point instead
                    // of all collapsing onto the ball's current position.
                    supportPoint = looseBallInterceptPoint
                        - attackDirection * supportDepth * 0.45f
                        + Vector3.right * (lane * looseBallSupportSpread);
                }
                else
                {
                    supportPoint = ball.PhysicsPosition
                        + supportDirection * supportDepth
                        + Vector3.right * lane;
                }

                if (recoveringDefensively && !isChaser)
                {
                    // On a turnover, non-pressing players recover toward a compact
                    // goal-side line before resuming individual marking assignments.
                    Vector3 recoveryAnchor = ball.PhysicsPosition
                        - attackDirection * transitionRetreatDepth
                        + Vector3.right * (lane * transitionCompactSpacing);
                    supportPoint = Vector3.Lerp(supportPoint, recoveryAnchor, 0.68f);
                }

                supportPoint.x = Mathf.Clamp(supportPoint.x, -courtHalfExtents.x, courtHalfExtents.x);
                supportPoint.z = Mathf.Clamp(supportPoint.z, -courtHalfExtents.y, courtHalfExtents.y);
                ai.SetTacticalOrder(isChaser, supportPoint);
            }
        }
    }
}

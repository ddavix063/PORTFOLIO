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
        [SerializeField] private Vector2 courtHalfExtents = new Vector2(8.5f, 7.2f);

        private float nextDecisionTime;
        private static readonly float[] SupportLanes = { -1f, 0f, 1f };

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
            float depth = supportDepth + (playerIndex % 2) * 1.1f;
            Vector3 bestPoint = carrierPosition + attackDirection * depth;
            float bestScore = float.MaxValue;
            float preferredLane = SupportLanes[playerIndex % SupportLanes.Length];

            for (int laneIndex = 0; laneIndex < SupportLanes.Length; laneIndex++)
            {
                Vector3 candidate = carrierPosition + attackDirection * depth
                    + right * (SupportLanes[laneIndex] * supportWidth);
                candidate.x = Mathf.Clamp(candidate.x, -courtHalfExtents.x, courtHalfExtents.x);
                candidate.z = Mathf.Clamp(candidate.z, -courtHalfExtents.y, courtHalfExtents.y);

                float nearestOpponent = 5f;
                if (opponents != null)
                {
                    for (int j = 0; j < opponents.Length; j++)
                    {
                        PlayerMotor opponent = opponents[j];
                        if (!opponent) continue;
                        float distance = Vector3.Distance(candidate, opponent.transform.position);
                        if (distance < nearestOpponent) nearestOpponent = distance;
                    }
                }

                float teammateCrowding = 0f;
                if (players != null)
                {
                    for (int j = 0; j < players.Length; j++)
                    {
                        PlayerMotor teammate = players[j];
                        if (!teammate || teammate == player) continue;
                        float spacing = Vector3.Distance(candidate, teammate.transform.position);
                        if (spacing < 2.2f) teammateCrowding += (2.2f - spacing) * 1.8f;
                    }
                }

                // Prefer reachable lanes that are not already occupied by a defender
                // or another teammate, while keeping the run connected to the carrier.
                float lanePreferencePenalty = Mathf.Abs(SupportLanes[laneIndex] - preferredLane)
                    * supportLanePreferenceWeight;
                float score = Vector3.Distance(player.transform.position, candidate) * 0.18f
                    - Mathf.Min(nearestOpponent, 5f) * 0.9f + teammateCrowding
                    + lanePreferencePenalty;
                if (score < bestScore)
                {
                    bestScore = score;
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

            if (!teamHasPossession)
            {
                for (int i = 0; i < players.Length; i++)
                {
                    PlayerMotor player = players[i];
                    if (!player) continue;

                    SimpleFootballAI ai = player.GetComponent<SimpleFootballAI>();
                    if (!ai || !ai.isActiveAndEnabled) continue;

                    float distance = (player.transform.position - ball.transform.position).sqrMagnitude;
                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        chaserIndex = i;
                    }
                }
            }

            Vector3 attackDirection = attackPositiveZ ? Vector3.forward : Vector3.back;
            Vector3 carrierPosition = teamHasPossession && ball.Owner
                ? ball.Owner.transform.position : ball.transform.position;

            for (int i = 0; i < players.Length; i++)
            {
                PlayerMotor player = players[i];
                if (!player) continue;

                SimpleFootballAI ai = player.GetComponent<SimpleFootballAI>();
                if (!ai || !ai.isActiveAndEnabled) continue;

                bool isChaser = i == chaserIndex;
                float lane = (i - (players.Length - 1) * 0.5f) * supportWidth;
                Vector3 supportDirection = teamHasPossession ? attackDirection : -attackDirection;
                Vector3 supportPoint;
                if (!teamHasPossession && !isChaser && opponents != null && opponents.Length > 0)
                {
                    // Each covering defender tracks a different opposing player,
                    // staying goal-side rather than collapsing onto the ball.
                    int defenderSlot = chaserIndex >= 0 && i > chaserIndex ? i - 1 : i;
                    PlayerMotor markedOpponent = opponents[defenderSlot % opponents.Length];
                    Vector3 markPosition = markedOpponent ? markedOpponent.transform.position : ball.transform.position;
                    supportPoint = markPosition - attackDirection * 1.05f + Vector3.right * lane * 0.18f;
                }
                else if (teamHasPossession)
                {
                    supportPoint = GetBestSupportPoint(player, i, carrierPosition, attackDirection);
                }
                else
                {
                    supportPoint = ball.transform.position
                        + supportDirection * supportDepth
                        + Vector3.right * lane;
                }

                supportPoint.x = Mathf.Clamp(supportPoint.x, -courtHalfExtents.x, courtHalfExtents.x);
                supportPoint.z = Mathf.Clamp(supportPoint.z, -courtHalfExtents.y, courtHalfExtents.y);
                ai.SetTacticalOrder(isChaser, supportPoint);
            }
        }
    }
}

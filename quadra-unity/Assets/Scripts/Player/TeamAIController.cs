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
        [SerializeField] private Vector2 courtHalfExtents = new Vector2(8.5f, 7.2f);

        private float nextDecisionTime;

        private void Update()
        {
            if (!ball || players == null || Time.time < nextDecisionTime) return;
            nextDecisionTime = Time.time + Mathf.Max(0.05f, decisionInterval);
            UpdateTeamOrders();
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
                    PlayerMotor markedOpponent = opponents[i % opponents.Length];
                    Vector3 markPosition = markedOpponent ? markedOpponent.transform.position : ball.transform.position;
                    supportPoint = markPosition - attackDirection * 1.05f + Vector3.right * lane * 0.18f;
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

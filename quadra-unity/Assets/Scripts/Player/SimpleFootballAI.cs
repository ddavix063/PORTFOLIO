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
        [SerializeField] private PlayerActions actions;
        [SerializeField] private float actionCooldown = 1.1f;
        [SerializeField] private float stopDistance = 0.7f;
        [SerializeField] private Vector3 attackGoalPosition;
        [SerializeField] private float shootingDecisionDistance = 6.5f;
        private float nextActionTime;
        private bool hasTacticalOrder;
        private Vector3 tacticalSupportPoint;

        private void Awake()
        {
            if (!motor) motor = GetComponent<PlayerMotor>();
            if (!actions) actions = GetComponent<PlayerActions>();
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

        private void Update()
        {
            if (!motor || !ball) return;

            Vector3 target = homePosition ? homePosition.position : transform.position;
            float distanceToBall = Vector3.Distance(transform.position, ball.transform.position);
            if (hasTacticalOrder)
                target = chaseBall ? ball.transform.position : tacticalSupportPoint;
            else if (chaseBall || distanceToBall < decisionRadius)
                target = ball.transform.position;

            Vector3 delta = target - transform.position;
            delta.y = 0f;
            motor.SetWorldDirection(delta.magnitude > stopDistance ? delta.normalized : Vector3.zero);

            if (distanceToBall <= kickDistance && actions && Time.time >= nextActionTime)
            {
                nextActionTime = Time.time + actionCooldown;
                if (ball.Owner == motor)
                {
                    float distanceToGoal = Vector3.Distance(transform.position,
                        new Vector3(attackGoalPosition.x, transform.position.y, attackGoalPosition.z));
                    if (distanceToGoal <= shootingDecisionDistance)
                        actions.ShootAt(attackGoalPosition);
                    else
                        actions.Pass();
                }
                else if (ball.Owner != null)
                {
                    actions.Tackle();
                }
            }
        }
    }
}
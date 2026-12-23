using UnityEngine;

namespace Quadra
{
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
        private float nextActionTime;

        private void Awake()
        {
            if (!motor) motor = GetComponent<PlayerMotor>();
            if (!actions) actions = GetComponent<PlayerActions>();
        }

        private void Update()
        {
            if (!motor || !ball) return;
            Vector3 target = homePosition ? homePosition.position : transform.position;
            float distance = Vector3.Distance(transform.position, ball.transform.position);
            if (chaseBall || distance < decisionRadius) target = ball.transform.position;
            Vector3 delta = target - transform.position;
            delta.y = 0f;
            motor.SetInput(delta.sqrMagnitude > 0.1f ? new Vector2(Vector3.Dot(delta.normalized, transform.right), Vector3.Dot(delta.normalized, transform.forward)) : Vector2.zero);

            if (distance <= kickDistance && actions && Time.time >= nextActionTime)
            {
                nextActionTime = Time.time + actionCooldown;
                actions.Pass();
            }
        }
    }
}
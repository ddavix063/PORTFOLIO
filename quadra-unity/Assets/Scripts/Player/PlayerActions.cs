using UnityEngine;

namespace Quadra
{
    public class PlayerActions : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private BallController ball;
        [SerializeField] private float controlDistance = 1.45f;
        [SerializeField] private float shotAimHeight = 0.08f;
        [SerializeField] private float tackleDistance = 1.5f;
        [SerializeField] private float tackleCooldown = 0.7f;
        private float nextTackleTime;

        private void Awake()
        {
            if (!motor) motor = GetComponent<PlayerMotor>();
        }

        private void Update()
        {
            if (!ball || !motor) return;
            if (Vector3.Distance(transform.position, ball.transform.position) <= controlDistance)
                ball.TryClaim(motor, controlDistance);
        }

        public void Pass()
        {
            if (!CanPlayBall()) return;
            Vector3 direction = motor.HasMoveInput ? motor.MoveDirection : transform.forward;
            ball.Kick(motor, direction, false);
        }

        public void Shoot()
        {
            if (!CanPlayBall()) return;
            Vector3 direction = motor.HasMoveInput ? motor.MoveDirection : transform.forward;
            direction.y += shotAimHeight;
            ball.Kick(motor, direction, true);
        }

        public bool Tackle()
        {
            if (!ball || !motor || Time.time < nextTackleTime) return false;
            nextTackleTime = Time.time + tackleCooldown;
            return ball.TrySteal(motor, tackleDistance);
        }

        private bool CanPlayBall()
        {
            return ball && motor && Vector3.Distance(transform.position, ball.transform.position) <= controlDistance + 0.35f;
        }
    }
}
using UnityEngine;

namespace Quadra
{
    public class PlayerActions : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private BallController ball;
        [SerializeField] private float controlDistance = 1.45f;
        private float controlMultiplier = 1f;
        private float shootingMultiplier = 1f;
        [SerializeField] private float shotAimHeight = 0.08f;
        [SerializeField] private float tackleDistance = 1.5f;
        [SerializeField] private float tackleCooldown = 0.7f;
        private float nextTackleTime;
        [SerializeField, Min(0.2f)] private float feintCooldown = 1.15f;
        private float nextFeintTime;
        private float nextFeintSide = 1f;
        public bool IsShielding { get; private set; }
        public bool IsSprinting => motor && motor.IsSprinting;

        private void Awake()
        {
            if (!motor) motor = GetComponent<PlayerMotor>();
        }

        private void Update()
        {
            if (!ball || !motor) return;
            if (ball.Owner != motor && IsShielding) EndShield();
            if (Vector3.Distance(transform.position, ball.transform.position) <= controlDistance * controlMultiplier)
                ball.TryClaim(motor, controlDistance * controlMultiplier);
        }

        public void Pass()
        {
            EndShield();
            EndSprint();
            if (!CanPlayBall()) return;
            Vector3 direction = motor.HasMoveInput ? motor.MoveDirection : transform.forward;
            ball.Kick(motor, direction, false, shootingMultiplier);
            PlayerVisualAnimator visualAnimator = GetComponent<PlayerVisualAnimator>();
            if (visualAnimator) visualAnimator.PlayKick();
        }

        public void PassAt(Vector3 target)
        {
            EndShield();
            EndSprint();
            if (!CanPlayBall()) return;
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            ball.Kick(motor, direction, false, shootingMultiplier);
            PlayerVisualAnimator visualAnimator = GetComponent<PlayerVisualAnimator>();
            if (visualAnimator) visualAnimator.PlayKick();
        }

        public void Shoot()
        {
            EndShield();
            EndSprint();
            if (!CanPlayBall()) return;
            Vector3 direction = motor.HasMoveInput ? motor.MoveDirection : transform.forward;
            ShootInDirection(direction);
        }

        public void ShootAt(Vector3 target)
        {
            EndShield();
            EndSprint();
            if (!CanPlayBall()) return;
            Vector3 direction = target - transform.position;
            direction.y = Mathf.Clamp(direction.y, 0f, 0.25f);
            ShootInDirection(direction);
        }

        private void ShootInDirection(Vector3 direction)
        {
            direction.y += shotAimHeight;
            ball.Kick(motor, direction, true, shootingMultiplier);
            PlayerVisualAnimator visualAnimator = GetComponent<PlayerVisualAnimator>();
            if (visualAnimator) visualAnimator.PlayKick();
        }

        public void SetTeamSkills(int controlRating, int shootingRating)
        {
            controlMultiplier = Mathf.Lerp(0.85f, 1.15f, Mathf.Clamp01(controlRating / 99f));
            shootingMultiplier = Mathf.Lerp(0.82f, 1.2f, Mathf.Clamp01(shootingRating / 99f));
        }

        public bool Tackle()
        {
            EndShield();
            EndSprint();
            if (!ball || !motor || Time.time < nextTackleTime) return false;
            nextTackleTime = Time.time + tackleCooldown;
            bool wonBall = ball.TrySteal(motor, tackleDistance);
            if (wonBall)
            {
                PlayerVisualAnimator visualAnimator = GetComponent<PlayerVisualAnimator>();
                if (visualAnimator) visualAnimator.PlayTackle();
            }
            return wonBall;
        }

        public bool Feint()
        {
            if (!ball || !motor || ball.Owner != motor || Time.time < nextFeintTime || IsShielding) return false;
            EndSprint();
            if (!motor.PerformFeint(motor.MoveDirection, nextFeintSide)) return false;
            nextFeintTime = Time.time + feintCooldown;
            nextFeintSide *= -1f;
            ball.RegisterFeint(motor);
            PlayerVisualAnimator visualAnimator = GetComponent<PlayerVisualAnimator>();
            if (visualAnimator) visualAnimator.PlayFeint(-nextFeintSide);
            return true;
        }

        public void BeginShield()
        {
            if (!ball || !motor || ball.Owner != motor) return;
            EndSprint();
            IsShielding = true;
            motor.SetShielding(true);
        }

        public void EndShield()
        {
            IsShielding = false;
            if (motor) motor.SetShielding(false);
        }

        public void BeginSprint()
        {
            if (!motor) return;
            EndShield();
            motor.SetSprinting(true);
        }

        public void EndSprint()
        {
            if (motor) motor.SetSprinting(false);
        }

        private bool CanPlayBall()
        {
            return ball && motor && ball.Owner == motor
                && Vector3.Distance(transform.position, ball.transform.position) <= controlDistance * controlMultiplier + 0.35f;
        }
    }
}
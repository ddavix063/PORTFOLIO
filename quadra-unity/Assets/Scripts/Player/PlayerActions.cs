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
        [SerializeField, Min(0.2f)] private float bodyChallengeCooldown = 0.9f;
        [SerializeField, Min(0.5f)] private float bodyChallengeRange = 1.8f;
        private float nextBodyChallengeTime;
        private float nextFeintTime;
        private float nextFeintSide = 1f;
        public bool IsShielding { get; private set; }
        public bool IsSprinting => motor && motor.IsSprinting;
        public bool HasPossession => ball && motor && ball.Owner == motor;
        public float ControlQuality => controlMultiplier;

        public bool BeginShotCharge(bool finesse)
        {
            if (!CanPlayBall()) return false;
            PlayerVisualAnimator animator = GetComponent<PlayerVisualAnimator>();
            if (animator) animator.BeginShotCharge(finesse);
            return true;
        }

        public void UpdateShotCharge(float charge01)
        {
            PlayerVisualAnimator animator = GetComponent<PlayerVisualAnimator>();
            if (animator && HasPossession) animator.SetShotCharge(charge01);
            else CancelShotCharge();
        }

        public void CancelShotCharge()
        {
            PlayerVisualAnimator animator = GetComponent<PlayerVisualAnimator>();
            if (animator) animator.CancelShotCharge();
        }

        private float nextSlideTackleTime;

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
            EndContain();
            EndShield();
            if (!CanPlayBall()) return;
            motor.EndSprintWithCarry();
            Vector3 direction = motor.HasMoveInput ? motor.MoveDirection : transform.forward;
            if (ball.Kick(motor, direction, false, shootingMultiplier))
                PlayPassAnimation(0.35f, false);
        }

        public void PassAt(Vector3 target)
        {
            EndContain();
            EndShield();
            if (!CanPlayBall()) return;
            motor.EndSprintWithCarry();
            Vector3 direction = target - transform.position;
            direction.y = 0f;
            if (ball.Kick(motor, direction, false, shootingMultiplier))
                PlayPassAnimation(0.35f, false);
        }

        public void Shoot(bool finesse = false)
        {
            EndContain();
            EndShield();
            if (!CanPlayBall()) return;
            motor.EndSprintWithCarry();
            Vector3 direction = motor.HasMoveInput ? motor.MoveDirection : transform.forward;
            ShootInDirection(direction, finesse);
        }

        public void ShootCharged(float charge01, bool finesse)
        {
            EndContain();
            EndShield();
            if (!CanPlayBall()) { CancelShotCharge(); return; }
            motor.EndSprintWithCarry();
            Vector3 direction = motor.HasMoveInput ? motor.MoveDirection : transform.forward;
            float chargeMultiplier = Mathf.Lerp(0.78f, 1.2f, Mathf.Clamp01(charge01));
            ShootInDirection(direction, finesse, chargeMultiplier);
        }

        public void ThroughPass()
        {
            EndContain();
            EndShield();
            if (!CanPlayBall()) return;
            motor.EndSprintWithCarry();
            Vector3 direction = motor.HasMoveInput ? motor.MoveDirection : transform.forward;
            direction.y = 0.015f;
            if (ball.Kick(motor, direction, false, 1.12f))
                PlayPassAnimation(0.68f, false);
        }

        public void LobPass()
        {
            EndContain();
            EndShield();
            if (!CanPlayBall()) return;
            motor.EndSprintWithCarry();
            Vector3 direction = motor.HasMoveInput ? motor.MoveDirection : transform.forward;
            if (ball.Kick(motor, direction, false, 1f, true))
                PlayPassAnimation(0.72f, true);
        }

        private void PlayPassAnimation(float strength, bool lofted)
        {
            PlayerVisualAnimator visualAnimator = GetComponent<PlayerVisualAnimator>();
            if (visualAnimator) visualAnimator.PlayPass(strength, lofted);
        }

        public void ShootAt(Vector3 target)
        {
            EndContain();
            EndShield();
            if (!CanPlayBall()) return;
            motor.EndSprintWithCarry();
            Vector3 direction = target - transform.position;
            direction.y = Mathf.Clamp(direction.y, 0f, 0.25f);
            ShootInDirection(direction);
        }

        private float chargeMultiplierTo01(float multiplier)
        {
            return Mathf.InverseLerp(0.78f, 1.2f, multiplier);
        }

        private void ShootInDirection(Vector3 direction, bool finesse = false, float chargeMultiplier = 1f)
        {
            direction.y += shotAimHeight;
            float curveSign = Vector3.Dot(Vector3.Cross(Vector3.up, direction.normalized), motor.transform.right) >= 0f ? 1f : -1f;
            bool kickAccepted = ball.Kick(motor, direction, true,
                shootingMultiplier * chargeMultiplier, false, finesse, curveSign);
            if (!kickAccepted) { CancelShotCharge(); return; }

            PlayerVisualAnimator visualAnimator = GetComponent<PlayerVisualAnimator>();
            if (visualAnimator) visualAnimator.PlayShot(chargeMultiplierTo01(chargeMultiplier), finesse);
        }

        public void SetTeamSkills(int controlRating, int shootingRating)
        {
            controlMultiplier = Mathf.Lerp(0.85f, 1.15f, Mathf.Clamp01(controlRating / 99f));
            shootingMultiplier = Mathf.Lerp(0.82f, 1.2f, Mathf.Clamp01(shootingRating / 99f));
        }

        public bool SlideTackle()
        {
            if (!ball || !motor || Time.time < nextSlideTackleTime || ball.Owner == motor) return false;
            EndContain();
            EndShield();
            EndSprint();
            Vector3 direction = motor.HasMoveInput ? motor.MoveDirection : motor.transform.forward;
            if (!motor.BeginSlideLunge(direction)) return false;
            // A short collision-aware initial lunge makes the extended steal
            // radius correspond to visible player movement rather than a remote snap.
            motor.ApplyContactPush(direction, 0.22f);
            nextSlideTackleTime = Time.time + 1.05f;
            PlayerMotor previousOwner = ball.Owner;
            bool wonBall = ball.TrySteal(motor, tackleDistance * 1.28f);
            if (wonBall && previousOwner)
            {
                Vector3 reaction = previousOwner.transform.position - motor.transform.position;
                previousOwner.ApplyStagger(reaction, 1.35f, 0.48f);
                PlayerVisualAnimator opponentAnimator = previousOwner.GetComponent<PlayerVisualAnimator>();
                if (opponentAnimator)
                    opponentAnimator.PlayStagger(Vector3.Dot(reaction, previousOwner.transform.right));
            }
            else if (!wonBall)
            {
                motor.ApplyStagger(-direction, 0.42f, 0.22f);
            }
            PlayerVisualAnimator visualAnimator = GetComponent<PlayerVisualAnimator>();
            if (visualAnimator) visualAnimator.PlaySlideTackle();
            return wonBall;
        }

        public void BeginContain()
        {
            if (!motor) return;
            motor.SetContainMode(true);
        }

        public void EndContain()
        {
            if (motor) motor.SetContainMode(false);
        }

        public bool Tackle()
        {
            EndContain();
            EndShield();
            EndSprint();
            if (!ball || !motor || Time.time < nextTackleTime) return false;
            nextTackleTime = Time.time + tackleCooldown;
            PlayerMotor previousOwner = ball.Owner;
            bool wonBall = ball.TrySteal(motor, tackleDistance);
            if (wonBall)
            {
                if (previousOwner)
                {
                    Vector3 reaction = previousOwner.transform.position - motor.transform.position;
                    previousOwner.ApplyStagger(reaction, 1.05f, 0.34f);
                    PlayerVisualAnimator opponentAnimator = previousOwner.GetComponent<PlayerVisualAnimator>();
                    if (opponentAnimator)
                        opponentAnimator.PlayStagger(Vector3.Dot(reaction, previousOwner.transform.right));
                }
                PlayerVisualAnimator visualAnimator = GetComponent<PlayerVisualAnimator>();
                if (visualAnimator) visualAnimator.PlayTackle();
            }
            else
            {
                motor.ApplyStagger(-motor.transform.forward, 0.28f, 0.18f);
            }
            return wonBall;
        }

        public bool BodyChallenge()
        {
            EndContain();
            if (!ball || !motor || Time.time < nextBodyChallengeTime) return false;
            if (Vector3.Distance(motor.transform.position, ball.transform.position) > bodyChallengeRange + 0.35f)
                return false;
            PlayerMotor opponent = ball.Owner;
            if (!opponent || opponent == motor) return false;

            Vector3 contactDirection = opponent.transform.position - transform.position;
            contactDirection.y = 0f;
            float distance = contactDirection.magnitude;
            if (distance > bodyChallengeRange || distance < 0.01f) return false;

            nextBodyChallengeTime = Time.time + bodyChallengeCooldown;
            EndShield();
            PlayerActions opponentActions = opponent.GetComponent<PlayerActions>();
            bool opponentShielding = opponentActions && opponentActions.IsShielding;
            // BallController applies the shielding resistance once. Passing the
            // unmodified base range here avoids stacking the penalty twice.
            bool wonBall = ball.TrySteal(motor, 1.8f);

            float pushDistance = wonBall ? 0.34f : 0.18f;
            if (opponentShielding) pushDistance *= 0.45f;
            float sprintBonus = motor.IsSprinting ? 1.15f : 1f;
            opponent.ApplyContactPush(contactDirection.normalized, pushDistance * sprintBonus);
            opponent.ApplyStagger(contactDirection.normalized,
                (wonBall ? 1.25f : 0.72f) * sprintBonus, wonBall ? 0.42f : 0.28f);
            motor.ApplyContactPush(-contactDirection.normalized, wonBall ? 0.04f : 0.1f);
            if (!wonBall) motor.ApplyStagger(-contactDirection.normalized, 0.22f, 0.16f);

            PlayerVisualAnimator opponentVisual = opponent.GetComponent<PlayerVisualAnimator>();
            if (opponentVisual)
                opponentVisual.PlayStagger(Vector3.Dot(contactDirection, opponent.transform.right));
            PlayerVisualAnimator visualAnimator = GetComponent<PlayerVisualAnimator>();
            if (visualAnimator) visualAnimator.PlayTackle();
            if (wonBall) EndSprint();
            return wonBall;
        }

        public bool Feint()
        {
            return Feint(nextFeintSide);
        }

        public bool Feint(float side)
        {
            if (!ball || !motor || ball.Owner != motor || Time.time < nextFeintTime || IsShielding) return false;
            EndSprint();
            float chosenSide = Mathf.Abs(side) < 0.1f ? nextFeintSide : Mathf.Sign(side);
            if (!motor.PerformFeint(motor.MoveDirection, chosenSide)) return false;
            nextFeintTime = Time.time + feintCooldown;
            nextFeintSide = -chosenSide;
            ball.RegisterFeint(motor, chosenSide);
            PlayerVisualAnimator visualAnimator = GetComponent<PlayerVisualAnimator>();
            if (visualAnimator) visualAnimator.PlayFeint(chosenSide);
            return true;
        }

        public void BeginShield()
        {
            if (!ball || !motor || ball.Owner != motor) return;
            if (!IsShielding) EndSprint();
            EndContain();
            IsShielding = true;
            motor.SetShielding(true);
        }

        public void ResetForKickoff()
        {
            EndShield();
            EndContain();
            EndSprint();
            nextTackleTime = Time.time;
            nextBodyChallengeTime = Time.time;
            nextFeintTime = Time.time;
            nextSlideTackleTime = Time.time;
            nextFeintSide = 1f;
            CancelShotCharge();

            PlayerVisualAnimator animator = GetComponent<PlayerVisualAnimator>();
            if (animator) animator.CancelShotCharge();
        }

        public void EndShield()
        {
            IsShielding = false;
            if (motor) motor.SetShielding(false);
        }

        public void BeginSprint()
        {
            if (!motor) return;
            EndContain();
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
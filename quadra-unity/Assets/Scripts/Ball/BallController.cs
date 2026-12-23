using UnityEngine;

namespace Quadra
{
    [RequireComponent(typeof(Rigidbody))]
    public class BallController : MonoBehaviour
    {
        [Header("Possession")]
        [SerializeField] private Transform kickoffPoint;
        [SerializeField] private float dribbleDistance = 0.78f;
        [SerializeField] private float dribbleHeight = 0.22f;
        [SerializeField] private float dribbleFollowSpeed = 15f;
        [SerializeField] private float claimDistance = 1.35f;

        [Header("Kick")]
        [SerializeField] private float maxShotForce = 13f;
        [SerializeField] private float passForce = 7f;
        [SerializeField] private float lift = 0.12f;

        private Rigidbody body;
        private PlayerMotor owner;
        private float lastTouchTime;

        public PlayerMotor Owner => owner;
        public float LastTouchTime => lastTouchTime;
        public bool IsOwned => owner != null;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        private void FixedUpdate()
        {
            if (!owner) return;

            Vector3 target = owner.transform.position
                + owner.transform.forward * dribbleDistance
                + Vector3.up * dribbleHeight;

            // A velocidade acompanha o atleta sem teletransportar a bola.
            Vector3 delta = target - body.position;
            body.velocity = Vector3.ClampMagnitude(delta * dribbleFollowSpeed, 10f);
            body.angularVelocity *= 0.92f;
        }

        public void Kick(PlayerMotor kicker, Vector3 direction, bool shot, float powerMultiplier = 1f)
        {
            if (!kicker) return;
            if (owner && owner != kicker) return;

            owner = null;
            lastTouchTime = Time.time;

            Vector3 aim = direction.sqrMagnitude > 0.01f
                ? direction.normalized
                : kicker.transform.forward;

            float force = (shot ? maxShotForce : passForce) * Mathf.Clamp(powerMultiplier, 0.75f, 1.25f);
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.AddForce((aim + Vector3.up * lift).normalized * force, ForceMode.VelocityChange);
        }

        public bool TryClaim(PlayerMotor player, float distance = -1f)
        {
            if (!player) return false;
            if (owner && owner != player) return false;

            float allowedDistance = distance > 0f ? distance : claimDistance;
            if (Vector3.Distance(player.transform.position, transform.position) > allowedDistance)
                return false;

            if (body.velocity.magnitude > 10f) return false;

            owner = player;
            lastTouchTime = Time.time;
            return true;
        }

        public bool TrySteal(PlayerMotor challenger, float distance = 1.5f)
        {
            if (!challenger) return false;
            if (!owner) return TryClaim(challenger, distance);
            if (owner == challenger) return false;
            if (Vector3.Distance(challenger.transform.position, transform.position) > distance)
                return false;

            owner = challenger;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            lastTouchTime = Time.time;
            return true;
        }

        public void Release(PlayerMotor player)
        {
            if (owner == player) owner = null;
        }

        public void ResetBall()
        {
            owner = null;
            body.velocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            transform.position = kickoffPoint ? kickoffPoint.position : Vector3.up * 0.25f;
            transform.rotation = Quaternion.identity;
        }
    }
}
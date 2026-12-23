using UnityEngine;

namespace Quadra
{
    /// <summary>
    /// Smooth world-space follow camera for the QUADRA pitch.
    /// The camera keeps a stable field orientation instead of rotating around
    /// the player whenever the controlled athlete changes facing direction.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 8.5f, -7.5f);
        [SerializeField, Min(0.1f)] private float followSharpness = 7f;
        [SerializeField, Min(0f)] private float lookHeight = 0.8f;
        [SerializeField, Min(0.01f)] private float minimumLookDistance = 0.1f;

        private void LateUpdate()
        {
            if (!target) return;

            // Keep the camera aligned with the pitch. Rotating the offset by
            // the athlete's yaw can cause sudden 180-degree camera swings.
            Vector3 desiredPosition = target.position + offset;
            float blend = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);

            Vector3 lookPoint = target.position + Vector3.up * lookHeight;
            Vector3 lookDirection = lookPoint - transform.position;
            if (lookDirection.sqrMagnitude < minimumLookDistance * minimumLookDistance)
                return;

            Quaternion desiredRotation = Quaternion.LookRotation(lookDirection, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, blend);
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        private void OnValidate()
        {
            followSharpness = Mathf.Max(0.1f, followSharpness);
            lookHeight = Mathf.Max(0f, lookHeight);
            minimumLookDistance = Mathf.Max(0.01f, minimumLookDistance);
            if (offset.y < 0.1f) offset.y = 0.1f;
        }
    }
}
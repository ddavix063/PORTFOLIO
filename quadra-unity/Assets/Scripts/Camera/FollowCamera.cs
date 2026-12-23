using UnityEngine;

namespace Quadra
{
    public class FollowCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 offset = new Vector3(0f, 8.5f, -7.5f);
        [SerializeField] private float followSharpness = 7f;
        [SerializeField] private float lookHeight = 0.8f;

        private void LateUpdate()
        {
            if (!target) return;
            Vector3 desired = target.position + target.rotation * offset;
            float t = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, t);
            Vector3 lookPoint = target.position + Vector3.up * lookHeight;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookPoint - transform.position), t);
        }

        public void SetTarget(Transform newTarget) => target = newTarget;
    }
}
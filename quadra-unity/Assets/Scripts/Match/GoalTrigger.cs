using UnityEngine;

namespace Quadra
{
    [RequireComponent(typeof(Collider))]
    public class GoalTrigger : MonoBehaviour
    {
        [SerializeField] private TeamSide scoringSide;
        [SerializeField] private MatchManager matchManager;

        private void OnTriggerEnter(Collider other)
        {
            if (!other.GetComponentInParent<BallController>() || !matchManager) return;
            matchManager.RegisterGoal(scoringSide);
        }
    }
}
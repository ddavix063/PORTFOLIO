using UnityEngine;
using UnityEngine.EventSystems;

namespace Quadra
{
    public class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public enum ActionType { Pass, Shoot, Tackle, Shield, Sprint }
        [SerializeField] private ActionType actionType;
        [SerializeField] private PlayerActions playerActions;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!playerActions) return;
            if (actionType == ActionType.Pass) playerActions.Pass();
            else if (actionType == ActionType.Shoot) playerActions.Shoot();
            else if (actionType == ActionType.Tackle) playerActions.Tackle();
            else if (actionType == ActionType.Shield) playerActions.BeginShield();
            else if (actionType == ActionType.Sprint) playerActions.BeginSprint();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            ReleaseHoldAction();
        }

        private void OnDisable()
        {
            ReleaseHoldAction();
        }

        private void ReleaseHoldAction()
        {
            if (!playerActions) return;
            if (actionType == ActionType.Shield) playerActions.EndShield();
            else if (actionType == ActionType.Sprint) playerActions.EndSprint();
        }

        public void SetPlayer(PlayerActions actions)
        {
            ReleaseHoldAction();
            playerActions = actions;
        }
    }
}
using UnityEngine;
using UnityEngine.EventSystems;

namespace Quadra
{
    public class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
    {
        public enum ActionType { Pass, Shoot, Tackle, Shield }
        [SerializeField] private ActionType actionType;
        [SerializeField] private PlayerActions playerActions;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!playerActions) return;
            if (actionType == ActionType.Pass) playerActions.Pass();
            else if (actionType == ActionType.Shoot) playerActions.Shoot();
            else if (actionType == ActionType.Tackle) playerActions.Tackle();
            else playerActions.BeginShield();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (actionType == ActionType.Shield && playerActions)
                playerActions.EndShield();
        }

        public void SetPlayer(PlayerActions actions) => playerActions = actions;
    }
}
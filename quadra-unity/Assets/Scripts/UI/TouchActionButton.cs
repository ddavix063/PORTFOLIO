using UnityEngine;
using UnityEngine.EventSystems;

namespace Quadra
{
    public class TouchActionButton : MonoBehaviour, IPointerDownHandler
    {
        public enum ActionType { Pass, Shoot }
        [SerializeField] private ActionType actionType;
        [SerializeField] private PlayerActions playerActions;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!playerActions) return;
            if (actionType == ActionType.Pass) playerActions.Pass();
            else playerActions.Shoot();
        }

        public void SetPlayer(PlayerActions actions) => playerActions = actions;
    }
}
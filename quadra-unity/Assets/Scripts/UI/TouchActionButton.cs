using UnityEngine;
using UnityEngine.EventSystems;

namespace Quadra
{
    public class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum ActionType { Pass, Shoot, Tackle, Shield, Sprint, Feint, BodyCheck }
        [SerializeField] private ActionType actionType;
        [SerializeField] private PlayerActions playerActions;

        private int activePointerId = int.MinValue;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!playerActions || activePointerId != int.MinValue) return;
            activePointerId = eventData.pointerId;

            if (actionType == ActionType.Pass) playerActions.Pass();
            else if (actionType == ActionType.Shoot) playerActions.Shoot();
            else if (actionType == ActionType.Tackle) playerActions.Tackle();
            else if (actionType == ActionType.Shield) playerActions.BeginShield();
            else if (actionType == ActionType.Sprint) playerActions.BeginSprint();
            else if (actionType == ActionType.Feint) playerActions.Feint();
            else if (actionType == ActionType.BodyCheck) playerActions.BodyChallenge();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            ReleaseActivePointer();
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            // Releasing outside the button prevents a held action from sticking
            // if the touch is dragged away or the pointer is cancelled by UI flow.
            if (eventData.pointerId != activePointerId) return;
            ReleaseActivePointer();
        }

        private void OnDisable()
        {
            ReleaseActivePointer();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ReleaseActivePointer();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ReleaseActivePointer();
        }

        private void ReleaseActivePointer()
        {
            activePointerId = int.MinValue;
            if (!playerActions) return;
            if (actionType == ActionType.Shield) playerActions.EndShield();
            else if (actionType == ActionType.Sprint) playerActions.EndSprint();
        }

        public void SetPlayer(PlayerActions actions)
        {
            ReleaseActivePointer();
            playerActions = actions;
        }
    }
}
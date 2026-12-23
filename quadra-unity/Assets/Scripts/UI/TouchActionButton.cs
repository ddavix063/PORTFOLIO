using UnityEngine;
using UnityEngine.EventSystems;

namespace Quadra
{
    public class TouchActionButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum ActionType { Pass, Shoot, Tackle, Shield, Sprint, Feint, BodyCheck }
        [SerializeField] private ActionType actionType;
        [SerializeField] private PlayerActions playerActions;
        [SerializeField, Range(0.3f, 1.5f)] private float shotChargeDuration = 0.9f;

        private int activePointerId = int.MinValue;
        private bool shotChargeStarted;
        private float shotChargeStartedAt;

        private void Update()
        {
            if (Time.timeScale <= 0f && activePointerId != int.MinValue)
                ReleaseActivePointer(false);
        }

        public void OnPointerDown(PointerEventData eventData)
        {
            if (Time.timeScale <= 0f || !playerActions || activePointerId != int.MinValue) return;
            activePointerId = eventData.pointerId;

            if (actionType == ActionType.Pass) playerActions.Pass();
            else if (actionType == ActionType.Shoot)
            {
                shotChargeStarted = playerActions.BeginShotCharge(false);
                if (shotChargeStarted) shotChargeStartedAt = Time.time;
            }
            else if (actionType == ActionType.Tackle) playerActions.Tackle();
            else if (actionType == ActionType.Shield) playerActions.BeginShield();
            else if (actionType == ActionType.Sprint) playerActions.BeginSprint();
            else if (actionType == ActionType.Feint) playerActions.Feint();
            else if (actionType == ActionType.BodyCheck) playerActions.BodyChallenge();
        }

        public void OnPointerUp(PointerEventData eventData)
        {
            if (eventData.pointerId != activePointerId) return;
            ReleaseActivePointer(true);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            // Releasing outside the button prevents a held action from sticking
            // if the touch is dragged away or the pointer is cancelled by UI flow.
            if (eventData.pointerId != activePointerId) return;
            ReleaseActivePointer(false);
        }

        private void OnDisable()
        {
            ReleaseActivePointer(false);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ReleaseActivePointer(false);
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) ReleaseActivePointer(false);
        }

        private void ReleaseActivePointer(bool releaseShot = false)
        {
            activePointerId = int.MinValue;
            if (!playerActions) return;
            if (actionType == ActionType.Shoot && shotChargeStarted)
            {
                if (releaseShot && playerActions.HasPossession)
                {
                    float charge = Mathf.Clamp01((Time.time - shotChargeStartedAt) / shotChargeDuration);
                    playerActions.ShootCharged(charge, false);
                }
                else playerActions.CancelShotCharge();
                shotChargeStarted = false;
            }
            if (actionType == ActionType.Shield) playerActions.EndShield();
            else if (actionType == ActionType.Sprint) playerActions.EndSprint();
        }

        public void SetPlayer(PlayerActions actions)
        {
            ReleaseActivePointer(false);
            playerActions = actions;
        }
    }
}
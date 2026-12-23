using UnityEngine;
using UnityEngine.EventSystems;

namespace Quadra
{
    /// <summary>Attach to a UI button to switch the controlled teammate.</summary>
    public class PlayerSwitchButton : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] private PlayerTeamController teamController;
        [SerializeField] private bool selectNearestToBall = true;

        public void OnPointerDown(PointerEventData eventData)
        {
            if (!teamController) return;
            if (selectNearestToBall) teamController.SelectNearestToBall();
            else teamController.CyclePlayer();
        }

        // Also supports a standard Unity Button OnClick event.
        public void SwitchPlayer()
        {
            if (teamController) teamController.CyclePlayer();
        }

        public void SelectNearest()
        {
            if (teamController) teamController.SelectNearestToBall();
        }
    }
}
using UnityEngine;
using UnityEngine.UI;

namespace Quadra
{
    /// <summary>
    /// Assigns the touch controls and camera to one active outfield player.
    /// Put this component on the team root and populate the player array in the Inspector.
    /// </summary>
    public class PlayerTeamController : MonoBehaviour
    {
        [SerializeField] private PlayerMotor[] players;
        [SerializeField] private TouchStick movementStick;
        [SerializeField] private TouchActionButton passButton;
        [SerializeField] private TouchActionButton shootButton;
        [SerializeField] private TouchActionButton tackleButton;
        [SerializeField] private TouchActionButton shieldButton;
        [SerializeField] private TouchActionButton sprintButton;
        [SerializeField] private TouchActionButton feintButton;
        [SerializeField] private TouchActionButton bodyCheckButton;
        [SerializeField] private Image staminaFill;
        [SerializeField] private FollowCamera followCamera;
        [SerializeField] private BallController ball;
        [SerializeField] private int startingPlayerIndex;

        private int activeIndex;

        private void Update()
        {
            if (!staminaFill) return;
            float stamina = ActivePlayer ? ActivePlayer.StaminaNormalized : 0f;
            staminaFill.fillAmount = stamina;
            staminaFill.color = Color.Lerp(
                new Color(0.88f, 0.2f, 0.16f, 1f),
                new Color(0.95f, 0.82f, 0.28f, 1f),
                stamina);
        }

        public PlayerMotor ActivePlayer =>
            players != null && players.Length > 0 && activeIndex >= 0 && activeIndex < players.Length
                ? players[activeIndex]
                : null;

        public PlayerActions ActiveActions => ActivePlayer
            ? ActivePlayer.GetComponent<PlayerActions>()
            : null;

        public void SetGamepadMovement(Vector2 input)
        {
            if (ActivePlayer) ActivePlayer.SetGamepadInput(input);
        }

        public void ClearGamepadMovement()
        {
            if (players == null) return;
            foreach (PlayerMotor player in players)
                if (player) player.SetGamepadInput(Vector2.zero);
        }

        public void SetSecondManPress(bool active)
        {
            TeamAIController coordinator = GetComponentInParent<TeamAIController>();
            if (coordinator) coordinator.SetSecondManPress(active);
        }

        public void TriggerAttackingRun()
        {
            TeamAIController coordinator = GetComponentInParent<TeamAIController>();
            if (coordinator) coordinator.TriggerAttackingRun();
        }

        private void Start()
        {
            if (players == null || players.Length == 0)
            {
                Debug.LogError("QUADRA: PlayerTeamController precisa de pelo menos um jogador.", this);
                enabled = false;
                return;
            }

            startingPlayerIndex = Mathf.Clamp(startingPlayerIndex, 0, players.Length - 1);
            activeIndex = FindValidPlayerIndex(startingPlayerIndex, 1);
            if (activeIndex < 0)
            {
                Debug.LogError("QUADRA: a escalação não contém nenhum PlayerMotor válido.", this);
                enabled = false;
                return;
            }
            AssignActivePlayer();
        }

        public void CyclePlayer()
        {
            if (players == null || players.Length < 2) return;
            int next = FindValidPlayerIndex(activeIndex + 1, 1);
            if (next >= 0 && next != activeIndex)
            {
                activeIndex = next;
                AssignActivePlayer();
            }
        }

        public void ResetToStartingPlayer()
        {
            if (players == null || players.Length == 0) return;
            int initial = FindValidPlayerIndex(startingPlayerIndex, 1);
            if (initial < 0) return;
            activeIndex = initial;
            AssignActivePlayer();
        }

        private int FindValidPlayerIndex(int start, int direction)
        {
            if (players == null || players.Length == 0) return -1;
            int count = players.Length;
            int index = ((start % count) + count) % count;
            for (int i = 0; i < count; i++)
            {
                if (players[index]) return index;
                index = (index + direction + count) % count;
            }
            return -1;
        }

        public void SelectNearestToBall()
        {
            if (!ball || players == null || players.Length == 0) return;

            int bestIndex = -1;
            float bestDistance = float.MaxValue;
            for (int i = 0; i < players.Length; i++)
            {
                if (!players[i]) continue;
                float distance = (players[i].transform.position - ball.PhysicsPosition).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestIndex = i;
                }
            }

            if (bestIndex >= 0)
            {
                activeIndex = bestIndex;
                AssignActivePlayer();
            }
        }

        public void SelectPlayer(int index)
        {
            if (players == null || index < 0 || index >= players.Length || !players[index]) return;
            activeIndex = index;
            AssignActivePlayer();
        }

        public void SelectPlayerInDirection(Vector2 inputDirection)
        {
            if (players == null || players.Length < 2 || inputDirection.sqrMagnitude < 0.25f) return;

            Transform cameraTransform = Camera.main ? Camera.main.transform : transform;
            Vector3 desiredDirection = Vector3.ProjectOnPlane(
                cameraTransform.right * inputDirection.x + cameraTransform.forward * inputDirection.y,
                Vector3.up).normalized;
            if (desiredDirection.sqrMagnitude < 0.01f) return;

            int bestIndex = -1;
            float bestScore = float.MinValue;
            Vector3 origin = ActivePlayer ? ActivePlayer.transform.position : transform.position;
            for (int i = 0; i < players.Length; i++)
            {
                PlayerMotor candidate = players[i];
                if (!candidate || i == activeIndex) continue;

                Vector3 offset = candidate.transform.position - origin;
                offset.y = 0f;
                float distance = offset.magnitude;
                if (distance < 0.05f) continue;
                float alignment = Vector3.Dot(desiredDirection, offset / distance);
                if (alignment < 0.05f) continue;

                float score = alignment * 2.5f - distance * 0.035f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestIndex = i;
                }
            }

            if (bestIndex >= 0) SelectPlayer(bestIndex);
        }

        private void AssignActivePlayer()
        {
            PlayerMotor active = ActivePlayer;
            if (!active)
            {
                int fallback = FindValidPlayerIndex(activeIndex, 1);
                if (fallback < 0) return;
                activeIndex = fallback;
                active = ActivePlayer;
            }

            foreach (PlayerMotor player in players)
            {
                if (!player) continue;
                bool isActive = player == active;
                // Clear AI-held actions on every reassignment, including the player
                // becoming human-controlled, so shield/sprint cannot remain latched.
                PlayerActions playerActions = player.GetComponent<PlayerActions>();
                if (playerActions)
                {
                    playerActions.EndShield();
                    playerActions.EndSprint();
                    playerActions.EndContain();
                }
                player.SetMovementStick(isActive ? movementStick : null);
                player.SetGamepadInput(Vector2.zero);

                SimpleFootballAI ai = player.GetComponent<SimpleFootballAI>();
                if (ai) ai.enabled = !isActive;
            }

            PlayerActions actions = active.GetComponent<PlayerActions>();
            if (passButton) passButton.SetPlayer(actions);
            if (shootButton) shootButton.SetPlayer(actions);
            if (tackleButton) tackleButton.SetPlayer(actions);
            if (shieldButton) shieldButton.SetPlayer(actions);
            if (sprintButton) sprintButton.SetPlayer(actions);
            if (feintButton) feintButton.SetPlayer(actions);
            if (bodyCheckButton) bodyCheckButton.SetPlayer(actions);
            if (followCamera) followCamera.SetTarget(active.transform);
        }
    }
}
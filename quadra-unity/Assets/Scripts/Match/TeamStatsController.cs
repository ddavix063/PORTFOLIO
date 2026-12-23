using UnityEngine;

namespace Quadra
{
    /// <summary>Applies the selected team's ratings to every player in its lineup.</summary>
    public class TeamStatsController : MonoBehaviour
    {
        [SerializeField] private TeamSide side = TeamSide.Home;
        [SerializeField] private TeamDefinition team;
        [SerializeField] private PlayerMotor[] players;

        public TeamDefinition Team => team;

        private void Awake()
        {
            TeamDefinition selected = MatchSetupSelection.GetTeam(side);
            if (selected) team = selected;
            ApplyTeam();
        }

        public bool ApplyTeam(TeamDefinition definition)
        {
            if (!definition) return false;
            team = definition;
            MatchSetupSelection.SetTeam(side, definition);
            return ApplyTeam();
        }

        public bool ApplyTeam()
        {
            if (!team || players == null || players.Length == 0)
            {
                Debug.LogWarning("QUADRA: equipe ou jogadores não configurados no TeamStatsController.", this);
                return false;
            }

            foreach (PlayerMotor player in players)
            {
                if (!player) continue;
                player.SetTeamPace(team.Pace);

                PlayerActions actions = player.GetComponent<PlayerActions>();
                if (actions) actions.SetTeamSkills(team.Control, team.Shooting);
            }

            return true;
        }
    }
}

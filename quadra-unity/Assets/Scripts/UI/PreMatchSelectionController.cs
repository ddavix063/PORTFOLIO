using TMPro;
using UnityEngine;

namespace Quadra
{
    /// <summary>Controls the pre-match team and formation selection screen.</summary>
    public class PreMatchSelectionController : MonoBehaviour
    {
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject preMatchPanel;
        [SerializeField] private TMP_Text homeTeamLabel;
        [SerializeField] private TMP_Text awayTeamLabel;
        [SerializeField] private TMP_Text homeFormationLabel;
        [SerializeField] private TMP_Text awayFormationLabel;
        [SerializeField] private TeamDefinition[] availableTeams;
        [SerializeField] private FormationDefinition[] availableFormations;
        [SerializeField] private GameFlowController gameFlow;

        private int homeTeamIndex;
        private int awayTeamIndex = 1;
        private int homeFormationIndex;
        private int awayFormationIndex;

        private void Start()
        {
            if (availableTeams == null || availableTeams.Length == 0)
                Debug.LogError("QUADRA: nenhuma equipe foi cadastrada para a seleção.", this);
            if (availableFormations == null || availableFormations.Length == 0)
                Debug.LogError("QUADRA: nenhuma formação foi cadastrada para a seleção.", this);

            if (availableTeams != null && availableTeams.Length > 0)
            {
                homeTeamIndex = Mathf.Clamp(homeTeamIndex, 0, availableTeams.Length - 1);
                awayTeamIndex = Mathf.Clamp(awayTeamIndex, 0, availableTeams.Length - 1);
                if (availableTeams.Length > 1 && homeTeamIndex == awayTeamIndex)
                    awayTeamIndex = NextIndex(homeTeamIndex, availableTeams.Length);
            }
            if (availableFormations != null && availableFormations.Length > 0)
            {
                homeFormationIndex = Mathf.Clamp(homeFormationIndex, 0, availableFormations.Length - 1);
                awayFormationIndex = Mathf.Clamp(awayFormationIndex, 0, availableFormations.Length - 1);
            }
            RefreshLabels();
        }

        public void Open()
        {
            if (mainMenuPanel) mainMenuPanel.SetActive(false);
            if (preMatchPanel) preMatchPanel.SetActive(true);
            RefreshLabels();
        }

        public void Back()
        {
            if (preMatchPanel) preMatchPanel.SetActive(false);
            if (mainMenuPanel) mainMenuPanel.SetActive(true);
        }

        public void NextHomeTeam() { if (availableTeams == null || availableTeams.Length == 0) return; homeTeamIndex = NextIndex(homeTeamIndex, availableTeams.Length); if (availableTeams.Length > 1 && homeTeamIndex == awayTeamIndex) homeTeamIndex = NextIndex(homeTeamIndex, availableTeams.Length); RefreshLabels(); }
        public void PreviousHomeTeam() { if (availableTeams == null || availableTeams.Length == 0) return; homeTeamIndex = PreviousIndex(homeTeamIndex, availableTeams.Length); if (availableTeams.Length > 1 && homeTeamIndex == awayTeamIndex) homeTeamIndex = PreviousIndex(homeTeamIndex, availableTeams.Length); RefreshLabels(); }
        public void NextAwayTeam() { if (availableTeams == null || availableTeams.Length == 0) return; awayTeamIndex = NextIndex(awayTeamIndex, availableTeams.Length); if (availableTeams.Length > 1 && awayTeamIndex == homeTeamIndex) awayTeamIndex = NextIndex(awayTeamIndex, availableTeams.Length); RefreshLabels(); }
        public void PreviousAwayTeam() { if (availableTeams == null || availableTeams.Length == 0) return; awayTeamIndex = PreviousIndex(awayTeamIndex, availableTeams.Length); if (availableTeams.Length > 1 && awayTeamIndex == homeTeamIndex) awayTeamIndex = PreviousIndex(awayTeamIndex, availableTeams.Length); RefreshLabels(); }
        public void NextHomeFormation() { if (availableFormations == null) return; homeFormationIndex = NextIndex(homeFormationIndex, availableFormations.Length); RefreshLabels(); }
        public void PreviousHomeFormation() { if (availableFormations == null) return; homeFormationIndex = PreviousIndex(homeFormationIndex, availableFormations.Length); RefreshLabels(); }
        public void NextAwayFormation() { if (availableFormations == null) return; awayFormationIndex = NextIndex(awayFormationIndex, availableFormations.Length); RefreshLabels(); }
        public void PreviousAwayFormation() { if (availableFormations == null) return; awayFormationIndex = PreviousIndex(awayFormationIndex, availableFormations.Length); RefreshLabels(); }

        public void ConfirmAndStart()
        {
            if (!HasValidSelections())
            {
                Debug.LogError("QUADRA: seleção inválida. Confira equipes, formações, índices e GameFlow antes de iniciar.", this);
                return;
            }

            MatchSetupSelection.SetTeam(TeamSide.Home, availableTeams[homeTeamIndex]);
            MatchSetupSelection.SetTeam(TeamSide.Away, availableTeams[awayTeamIndex]);
            MatchSetupSelection.SetFormation(TeamSide.Home, availableFormations[homeFormationIndex]);
            MatchSetupSelection.SetFormation(TeamSide.Away, availableFormations[awayFormationIndex]);
            gameFlow.StartMatch();
        }

        private bool HasValidSelections()
        {
            if (!gameFlow || availableTeams == null || availableTeams.Length == 0
                || availableFormations == null || availableFormations.Length == 0)
                return false;
            if (homeTeamIndex < 0 || homeTeamIndex >= availableTeams.Length
                || awayTeamIndex < 0 || awayTeamIndex >= availableTeams.Length
                || homeFormationIndex < 0 || homeFormationIndex >= availableFormations.Length
                || awayFormationIndex < 0 || awayFormationIndex >= availableFormations.Length)
                return false;
            if (!availableTeams[homeTeamIndex] || !availableTeams[awayTeamIndex]
                || !availableFormations[homeFormationIndex] || !availableFormations[awayFormationIndex])
                return false;
            return availableTeams.Length < 2 || homeTeamIndex != awayTeamIndex;
        }

        private void RefreshLabels()
        {
            TeamDefinition homeTeam = availableTeams != null && homeTeamIndex >= 0
                && homeTeamIndex < availableTeams.Length ? availableTeams[homeTeamIndex] : null;
            TeamDefinition awayTeam = availableTeams != null && awayTeamIndex >= 0
                && awayTeamIndex < availableTeams.Length ? availableTeams[awayTeamIndex] : null;
            FormationDefinition homeFormation = availableFormations != null && homeFormationIndex >= 0
                && homeFormationIndex < availableFormations.Length
                ? availableFormations[homeFormationIndex] : null;
            FormationDefinition awayFormation = availableFormations != null && awayFormationIndex >= 0
                && awayFormationIndex < availableFormations.Length
                ? availableFormations[awayFormationIndex] : null;

            if (homeTeamLabel)
                homeTeamLabel.text = homeTeam
                    ? "CASA  •  " + homeTeam.TeamName + "\nVEL " + homeTeam.Pace
                        + "   CONT " + homeTeam.Control + "   CHUTE " + homeTeam.Shooting
                    : "CASA  •  EQUIPE INDISPONÍVEL";
            if (awayTeamLabel)
                awayTeamLabel.text = awayTeam
                    ? "VISITANTE  •  " + awayTeam.TeamName + "\nVEL " + awayTeam.Pace
                        + "   CONT " + awayTeam.Control + "   CHUTE " + awayTeam.Shooting
                    : "VISITANTE  •  EQUIPE INDISPONÍVEL";
            if (homeFormationLabel)
                homeFormationLabel.text = homeFormation
                    ? "FORMAÇÃO CASA  •  " + homeFormation.FormationName
                    : "FORMAÇÃO CASA  •  INDISPONÍVEL";
            if (awayFormationLabel)
                awayFormationLabel.text = awayFormation
                    ? "FORMAÇÃO VISITANTE  •  " + awayFormation.FormationName
                    : "FORMAÇÃO VISITANTE  •  INDISPONÍVEL";
        }

        private static int NextIndex(int current, int count) => count <= 0 ? 0 : (current + 1) % count;
        private static int PreviousIndex(int current, int count) => count <= 0 ? 0 : (current - 1 + count) % count;
    }
}
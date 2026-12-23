using UnityEngine;
using TMPro;
using System.Collections;

namespace Quadra
{
    public class MatchManager : MonoBehaviour
    {
        [Header("Match")]
        [SerializeField] private float matchLengthSeconds = 180f;
        [SerializeField] private bool useMatchClock = true;
        [Header("UI")]
        [SerializeField] private TMP_Text homeScoreText;
        [SerializeField] private TMP_Text awayScoreText;
        [SerializeField] private TMP_Text clockText;
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultText;
        [Header("Reset")]
        [SerializeField] private Transform[] homeSpawnPoints;
        [SerializeField] private Transform[] awaySpawnPoints;
        [SerializeField] private BallController ball;
        private int homeScore;
        private int awayScore;
        private float timeRemaining;
        private bool running;

        private void Start()
        {
            timeRemaining = matchLengthSeconds;
            running = true;
            RefreshUI();
            if (resultPanel) resultPanel.SetActive(false);
        }

        private void Update()
        {
            if (!running || !useMatchClock) return;
            timeRemaining = Mathf.Max(0f, timeRemaining - Time.deltaTime);
            RefreshClock();
            if (timeRemaining <= 0f) EndMatch();
        }

        public void RegisterGoal(TeamSide scoringSide)
        {
            if (!running) return;
            running = false; // trava imediatamente para impedir gols duplicados no mesmo contato.
            if (scoringSide == TeamSide.Home) homeScore++;
            else awayScore++;
            RefreshUI();
            StartCoroutine(ResetAfterGoal());
        }

        private IEnumerator ResetAfterGoal()
        {
            running = false;
            yield return new WaitForSeconds(1.25f);
            if (ball) ball.ResetBall();
            TeleportTeam(homeSpawnPoints);
            TeleportTeam(awaySpawnPoints);
            running = true;
            if (timeRemaining <= 0f) EndMatch();
        }

        private static void TeleportTeam(Transform[] points)
        {
            if (points == null) return;
            foreach (var point in points)
            {
                if (!point) continue;
                var player = point.GetComponentInChildren<PlayerMotor>();
                if (player) player.ResetTo(point.position, point.rotation);
            }
        }

        public void EndMatch()
        {
            if (!running) return;
            running = false;
            if (resultPanel) resultPanel.SetActive(true);
            if (resultText)
            {
                string outcome = homeScore == awayScore ? "EMPATE" : homeScore > awayScore ? "VITÓRIA DA CASA" : "VITÓRIA VISITANTE";
                resultText.text = outcome + "\n" + homeScore + "  —  " + awayScore;
            }
        }

        public void RestartMatch()
        {
            StopAllCoroutines();
            homeScore = 0;
            awayScore = 0;
            timeRemaining = matchLengthSeconds;
            if (resultPanel) resultPanel.SetActive(false);
            if (ball) ball.ResetBall();
            TeleportTeam(homeSpawnPoints);
            TeleportTeam(awaySpawnPoints);
            running = true;
            RefreshUI();
        }

        private void RefreshUI()
        {
            if (homeScoreText) homeScoreText.text = homeScore.ToString();
            if (awayScoreText) awayScoreText.text = awayScore.ToString();
            RefreshClock();
        }

        private void RefreshClock()
        {
            if (!clockText) return;
            int total = Mathf.CeilToInt(timeRemaining);
            clockText.text = (total / 60).ToString("00") + ":" + (total % 60).ToString("00");
        }
    }
}
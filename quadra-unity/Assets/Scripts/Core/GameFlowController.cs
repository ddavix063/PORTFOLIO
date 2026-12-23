using UnityEngine;
using UnityEngine.SceneManagement;

namespace Quadra
{
    /// <summary>Small scene-level controller for the initial menu, pause and match panels.</summary>
    public class GameFlowController : MonoBehaviour
    {
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private string arenaSceneName = "Arena_01";

        private bool isPaused;

        private void Start()
        {
            Time.timeScale = 1f;
            SetActive(mainMenuPanel, true);
            SetActive(pausePanel, false);
            SetActive(settingsPanel, false);
        }

        public void StartMatch()
        {
            Time.timeScale = 1f;
            if (string.IsNullOrWhiteSpace(arenaSceneName))
            {
                Debug.LogError("QUADRA: defina o nome da cena da arena.", this);
                return;
            }
            SceneManager.LoadScene(arenaSceneName);
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
            Time.timeScale = isPaused ? 0f : 1f;
            SetActive(pausePanel, isPaused);
        }

        public void Resume()
        {
            isPaused = false;
            Time.timeScale = 1f;
            SetActive(pausePanel, false);
        }

        public void OpenSettings()
        {
            SetActive(mainMenuPanel, false);
            SetActive(settingsPanel, true);
        }

        public void BackToMainMenu()
        {
            isPaused = false;
            Time.timeScale = 1f;
            SetActive(settingsPanel, false);
            SetActive(pausePanel, false);
            SetActive(mainMenuPanel, true);
        }

        public void LoadMainMenu(string sceneName)
        {
            Time.timeScale = 1f;
            if (!string.IsNullOrWhiteSpace(sceneName))
                SceneManager.LoadScene(sceneName);
        }

        public void QuitGame()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            Debug.Log("QUADRA: QuitGame chamado no Editor.");
#else
            Application.Quit();
#endif
        }

        private static void SetActive(GameObject target, bool value)
        {
            if (target) target.SetActive(value);
        }
    }
}
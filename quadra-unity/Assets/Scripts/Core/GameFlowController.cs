using UnityEngine;
using UnityEngine.SceneManagement;

namespace Quadra
{
    /// <summary>Scene-level controller for the main menu, pause and scene flow.</summary>
    public class GameFlowController : MonoBehaviour
    {
        [SerializeField] private GameObject mainMenuPanel;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject settingsPanel;
        [SerializeField] private string arenaSceneName = "Arena_01";
        [SerializeField] private string mainMenuSceneName = "MainMenu";
        [SerializeField] private bool showMainMenuOnStart = true;

        private bool isPaused;

        private void Start()
        {
            Time.timeScale = 1f;
            if (showMainMenuOnStart) SetActive(mainMenuPanel, true);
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

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            isPaused = false;
            if (!string.IsNullOrWhiteSpace(mainMenuSceneName))
                SceneManager.LoadScene(mainMenuSceneName);
        }

        public void OpenSettings()
        {
            SetActive(mainMenuPanel, false);
            SetActive(settingsPanel, true);
        }

        public void BackToMainMenu()
        {
            SetActive(settingsPanel, false);
            SetActive(mainMenuPanel, true);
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

        private void OnDisable()
        {
            // Scene changes or controller shutdown must never leave global time paused.
            Time.timeScale = 1f;
            isPaused = false;
        }

        private static void SetActive(GameObject target, bool value)
        {
            if (target) target.SetActive(value);
        }
    }
}
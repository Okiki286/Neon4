using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Pause Menu Manager
/// FIXED: Uses centralized GameManager.RestartGame() instead of direct scene reload
/// </summary>
public class PauseMenuManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject pauseMenuPanel;

    [Header("Scene Names")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    private bool isPaused = false;

    void Start()
    {
        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }

        Debug.Log("[PauseMenuManager] Initialized");
    }

    void Update()
    {
        // ESC to toggle pause
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }

        // P key to pause (optional)
        if (Input.GetKeyDown(KeyCode.P))
        {
            if (isPaused)
                ResumeGame();
            else
                PauseGame();
        }
    }

    public void PauseGame()
    {
        // Don't pause if game is over
        if (GameManagerTest.Instance != null && GameManagerTest.Instance.IsGameOver())
        {
            Debug.Log("[PauseMenuManager] Can't pause - game is over");
            return;
        }

        isPaused = true;

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(true);
        }

        Time.timeScale = 0f;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySwipe();
        }

        Debug.Log("[PauseMenuManager] Game paused");
    }

    public void ResumeGame()
    {
        isPaused = false;

        if (pauseMenuPanel != null)
        {
            pauseMenuPanel.SetActive(false);
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySwipe();
        }

        Debug.Log("[PauseMenuManager] Game resuming...");

        StartCoroutine(UnfreezeGameDelayed());
    }

    private System.Collections.IEnumerator UnfreezeGameDelayed()
    {
        yield return new WaitForSecondsRealtime(0.15f);
        Time.timeScale = 1f;
        Debug.Log("[PauseMenuManager] Game resumed");
    }

    /// <summary>
    /// Restart button - CALLS CENTRALIZED RESTART
    /// </summary>
    public void RestartGame()
    {
        Debug.Log("[PauseMenuManager] Restart button clicked");

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySwipe();
        }

        // ✅ CALL CENTRALIZED RESTART
        if (GameManagerTest.Instance != null)
        {
            GameManagerTest.Instance.RestartGame();
        }
        else
        {
            Debug.LogError("[PauseMenuManager] GameManager.Instance is NULL!");
        }
    }

    public void ReturnToMainMenu()
    {
        Debug.Log("[PauseMenuManager] Returning to main menu");

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySwipe();
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }

    public bool IsPaused() => isPaused;

    public void ForceUnpause()
    {
        if (isPaused)
        {
            ResumeGame();
        }
    }
}
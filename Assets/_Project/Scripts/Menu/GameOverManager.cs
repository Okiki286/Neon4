using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// GameOver UI Manager
/// FIXED: Uses centralized GameManager.RestartGame() instead of direct scene reload
/// </summary>
public class GameOverManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TextMeshProUGUI finalScoreText;
    [SerializeField] private TextMeshProUGUI highScoreText;
    [SerializeField] private GameObject newRecordBadge;

    [Header("Scene Names")]
    [SerializeField] private string mainMenuSceneName = "MainMenu";

    [Header("Animation Settings")]
    [SerializeField] private float delayBeforeShow = 1f;

    void Start()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        if (newRecordBadge != null)
        {
            newRecordBadge.SetActive(false);
        }

        // Subscribe to game over event
        if (GameManagerTest.Instance != null)
        {
            GameManagerTest.Instance.OnGameOver += ShowGameOver;
            Debug.Log("[GameOverManager] Subscribed to OnGameOver event");
        }
    }

    void OnDestroy()
    {
        if (GameManagerTest.Instance != null)
        {
            GameManagerTest.Instance.OnGameOver -= ShowGameOver;
        }
    }

    private void ShowGameOver()
    {
        int finalScore = GameManagerTest.Instance.GetScore();
        int highScore = GameManagerTest.Instance.GetHighScore();
        bool isNewRecord = GameManagerTest.Instance.IsNewRecord();

        Debug.Log($"[GameOverManager] Showing game over - Score: {finalScore}");

        UpdateScoreDisplay(finalScore, highScore, isNewRecord);
        Invoke(nameof(ActivateGameOverPanel), delayBeforeShow);
    }

    private void UpdateScoreDisplay(int finalScore, int highScore, bool isNewRecord)
    {
        if (finalScoreText != null)
        {
            finalScoreText.text = $"FINAL SCORE\n{finalScore}";
        }

        if (highScoreText != null)
        {
            highScoreText.text = $"HIGH SCORE: {highScore}";
        }

        if (newRecordBadge != null)
        {
            newRecordBadge.SetActive(isNewRecord);
        }
    }

    private void ActivateGameOverPanel()
    {
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(true);
            Debug.Log("[GameOverManager] Game Over panel shown");
        }
    }

    /// <summary>
    /// Retry button - CALLS CENTRALIZED RESTART
    /// </summary>
    public void OnRetryButtonClicked()
    {
        Debug.Log("[GameOverManager] Retry button clicked");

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
            Debug.LogError("[GameOverManager] GameManager.Instance is NULL!");
        }
    }

    /// <summary>
    /// Main Menu button
    /// </summary>
    public void OnMainMenuButtonClicked()
    {
        Debug.Log("[GameOverManager] Main Menu button clicked");

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySwipe();
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuSceneName);
    }
}
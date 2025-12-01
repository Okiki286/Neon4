using UnityEngine;
using TMPro;

/// <summary>
/// Manages all UI elements in the game
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("HUD Elements")]
    [SerializeField] private TextMeshProUGUI livesText;
    [SerializeField] private TextMeshProUGUI scoreText;
    [SerializeField] private TextMeshProUGUI highScoreText;

    [Header("Game Over Screen")]
    [SerializeField] private GameObject gameOverPanel;
    [SerializeField] private TextMeshProUGUI finalScoreText;
    [SerializeField] private TextMeshProUGUI gameOverHighScoreText;
    [SerializeField] private TextMeshProUGUI restartPromptText;

    void Start()
    {
        // Subscribe to GameManager events
        if (GameManagerTest.Instance != null)
        {
            GameManagerTest.Instance.OnLivesChanged += UpdateLivesDisplay;
            GameManagerTest.Instance.OnScoreChanged += UpdateScoreDisplay;
            GameManagerTest.Instance.OnGameOver += ShowGameOver;
        }

        // Initialize displays
        UpdateLivesDisplay(GameManagerTest.Instance.GetLives());
        UpdateScoreDisplay(0);
        UpdateHighScoreDisplay();

        // Hide game over screen
        if (gameOverPanel != null)
        {
            gameOverPanel.SetActive(false);
        }

        Debug.Log("[UIManager] Initialized and subscribed to GameManager events");
    }

    void OnDestroy()
    {
        // Unsubscribe from events
        if (GameManagerTest.Instance != null)
        {
            GameManagerTest.Instance.OnLivesChanged -= UpdateLivesDisplay;
            GameManagerTest.Instance.OnScoreChanged -= UpdateScoreDisplay;
            GameManagerTest.Instance.OnGameOver -= ShowGameOver;
        }
    }

    /// <summary>
    /// Update lives display with hearts
    /// </summary>
    private void UpdateLivesDisplay(int lives)
    {
        if (livesText == null) return;

        // Simple text display (no emoji issues)
        livesText.text = "LIVES: " + lives.ToString();
    }

    /// <summary>
    /// Update score display
    /// </summary>
    private void UpdateScoreDisplay(int score)
    {
        if (scoreText == null) return;
        scoreText.text = "SCORE: " + score.ToString();
    }

    /// <summary>
    /// Update high score display
    /// </summary>
    private void UpdateHighScoreDisplay()
    {
        if (highScoreText == null) return;

        int highScore = GameManagerTest.Instance.GetHighScore();
        highScoreText.text = "HIGH: " + highScore.ToString();
    }

    /// <summary>
    /// Show game over screen
    /// </summary>
    private void ShowGameOver()
    {
        if (gameOverPanel == null) return;

        gameOverPanel.SetActive(true);

        // Update final score
        if (finalScoreText != null)
        {
            int finalScore = GameManagerTest.Instance.GetScore();
            finalScoreText.text = "FINAL SCORE\n" + finalScore.ToString();
        }

        // Update high score
        if (gameOverHighScoreText != null)
        {
            int highScore = GameManagerTest.Instance.GetHighScore();
            gameOverHighScoreText.text = "HIGH SCORE: " + highScore.ToString();

            // Add trophy if new record
            if (GameManagerTest.Instance.GetScore() >= highScore)
            {
                gameOverHighScoreText.text = "🏆 NEW HIGH SCORE! 🏆\n" + highScore.ToString();
            }
        }

        // Show restart prompt
        if (restartPromptText != null)
        {
            restartPromptText.text = "Press R to Restart";
        }

        Debug.Log("[UIManager] Game Over screen shown");
    }
}
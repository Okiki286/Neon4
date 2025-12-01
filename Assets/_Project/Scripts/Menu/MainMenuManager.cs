using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// Manages main menu UI and navigation
/// </summary>
public class MainMenuManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI highScoreText;

    [Header("Managers")]
    [SerializeField] private SettingsManager settingsManager;

    [Header("Scene Names")]
    [SerializeField] private string gameSceneName = "Game";

    void Start()
    {
        // Load and display high score
        UpdateHighScoreDisplay();

        // Play background music if AudioManager exists
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayBackgroundMusic();
        }

        Debug.Log("[MainMenu] Menu loaded");
    }

    /// <summary>
    /// Update high score display
    /// </summary>
    private void UpdateHighScoreDisplay()
    {
        int highScore = PlayerPrefs.GetInt("HighScore", 0);

        if (highScoreText != null)
        {
            highScoreText.text = "HIGH SCORE: " + highScore;
        }
    }

    /// <summary>
    /// Start game - called by Play button
    /// </summary>
    public void OnPlayButtonClicked()
    {
        Debug.Log("[MainMenu] Play button clicked");

        // Play button sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySwipe(); // Using swipe as button click
        }

        // Load game scene
        SceneManager.LoadScene(gameSceneName);
    }

    /// <summary>
    /// Open settings - called by Settings button
    /// </summary>
    public void OnSettingsButtonClicked()
    {
        Debug.Log("[MainMenu] Settings button clicked");

        // Open settings panel via SettingsManager
        if (settingsManager != null)
        {
            settingsManager.OpenSettings();
        }
        else
        {
            Debug.LogError("[MainMenu] SettingsManager reference not assigned!");
        }
    }

    /// <summary>
    /// Quit game - called by Quit button
    /// </summary>
    public void OnQuitButtonClicked()
    {
        Debug.Log("[MainMenu] Quit button clicked");

        // Play button sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySwipe();
        }

        // Quit application
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
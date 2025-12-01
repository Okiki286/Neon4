using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// CENTRALIZED GameManager - Scene-based singleton (NO DontDestroyOnLoad)
/// SIMPLE APPROACH: Let scene reload naturally, references assigned in Inspector
/// </summary>
public class GameManagerTest : MonoBehaviour
{
    public static GameManagerTest Instance;

    [Header("Spawner References - ASSIGN IN INSPECTOR")]
    [SerializeField] private ObstacleSpawner obstacleSpawner;
    [SerializeField] private EnemySpawner enemySpawner;
    [SerializeField] private PowerUpSpawner powerUpSpawner;

    [Header("Player References - ASSIGN IN INSPECTOR")]
    [SerializeField] private PlayerController playerController;
    [SerializeField] private PlayerShooting playerShooting;

    [Header("Game Settings")]
    [SerializeField] private int startingLives = 3;
    [SerializeField] private int scorePerSecond = 10;
    [SerializeField] private int scorePerObstacle = 50;

    // State
    private int lives = 3;
    private int score = 0;
    private int highScore = 0;
    private float gameTime = 0f;
    private bool isGameOver = false;
    private bool isNewRecord = false;
    private bool isRestarting = false;
    private bool isInitialized = false;

    // Events for UI
    public System.Action<int> OnLivesChanged;
    public System.Action<int> OnScoreChanged;
    public System.Action OnGameOver;

    void Awake()
    {
        Debug.Log(">>> [GameManager] AWAKE - Scene: " + SceneManager.GetActiveScene().name);

        // Simple singleton - NO DontDestroyOnLoad
        if (Instance != null && Instance != this)
        {
            Debug.Log("[GameManager] Destroying duplicate GameManager");
            Destroy(gameObject);
            return;
        }

        Instance = this;

        // Load high score
        highScore = PlayerPrefs.GetInt("HighScore", 0);
        Debug.Log($"[GameManager] High Score: {highScore}");
    }

    void Start()
    {
        Debug.Log(">>> [GameManager] START");

        // Start initialization with delay
        StartCoroutine(InitializeGame());
    }

    void OnDestroy()
    {
        Debug.Log(">>> [GameManager] DESTROYED");

        if (Instance == this)
        {
            Instance = null;
        }
    }

    /// <summary>
    /// Initialize game with proper timing
    /// </summary>
    private IEnumerator InitializeGame()
    {
        Debug.Log("[GameManager] Starting initialization...");

        // Wait for end of frame to ensure all objects are loaded
        yield return new WaitForEndOfFrame();

        // Verify all references are assigned
        if (!VerifyReferences())
        {
            Debug.LogError("[GameManager] ❌ CRITICAL: Missing references!");
            Debug.LogError("[GameManager] ⚠️ Please assign ALL references in GameManager Inspector!");
            yield break;
        }

        // Reset flags
        isRestarting = false;
        isInitialized = true;

        // Reset time scale
        Time.timeScale = 1f;

        // Start the game
        StartGame();
    }

    void Update()
    {
        // R key restart
        if (Input.GetKeyDown(KeyCode.R) && !isRestarting && isInitialized)
        {
            Debug.Log("[GameManager] R Key pressed - Restarting...");
            RestartGame();
            return;
        }

        if (isGameOver || !isInitialized) return;

        // Test lose life (Space key)
        if (Input.GetKeyDown(KeyCode.Space))
        {
            LoseLife();
        }

        // Score over time
        gameTime += Time.deltaTime;
        if (gameTime >= 1f)
        {
            gameTime = 0f;
            AddScore(scorePerSecond);
        }
    }

    /// <summary>
    /// Verify that all critical references are assigned in Inspector
    /// </summary>
    private bool VerifyReferences()
    {
        bool allAssigned = true;

        if (obstacleSpawner == null)
        {
            Debug.LogError("[GameManager] ❌ ObstacleSpawner not assigned in Inspector!");
            allAssigned = false;
        }

        if (enemySpawner == null)
        {
            Debug.LogError("[GameManager] ❌ EnemySpawner not assigned in Inspector!");
            allAssigned = false;
        }

        if (powerUpSpawner == null)
        {
            Debug.LogWarning("[GameManager] ⚠️ PowerUpSpawner not assigned in Inspector!");
        }

        if (playerController == null)
        {
            Debug.LogError("[GameManager] ❌ PlayerController not assigned in Inspector!");
            allAssigned = false;
        }

        if (playerShooting == null)
        {
            Debug.LogError("[GameManager] ❌ PlayerShooting not assigned in Inspector!");
            allAssigned = false;
        }

        if (allAssigned)
        {
            Debug.Log("[GameManager] ✅ All references verified!");
        }

        return allAssigned;
    }

    /// <summary>
    /// Start the game with fresh state
    /// </summary>
    private void StartGame()
    {
        Debug.Log("[GameManager] ===== STARTING GAME =====");

        lives = startingLives;
        score = 0;
        gameTime = 0f;
        isGameOver = false;
        isNewRecord = false;
        Time.timeScale = 1f;

        // Update UI
        OnLivesChanged?.Invoke(lives);
        OnScoreChanged?.Invoke(score);

        // Start all spawners
        StartAllSpawners();

        // Start player shooting
        if (playerShooting != null)
        {
            playerShooting.StartShooting();
            Debug.Log("[GameManager] ✅ Player shooting started");
        }

        Debug.Log("[GameManager] ===== GAME STARTED =====");
    }

    /// <summary>
    /// Start all spawner systems
    /// </summary>
    private void StartAllSpawners()
    {
        if (obstacleSpawner != null)
        {
            obstacleSpawner.StartSpawning();
            Debug.Log("[GameManager] ✅ Obstacle spawner started");
        }

        if (enemySpawner != null)
        {
            enemySpawner.StartSpawning();
            Debug.Log("[GameManager] ✅ Enemy spawner started");
        }

        if (powerUpSpawner != null)
        {
            powerUpSpawner.StartSpawning();
            Debug.Log("[GameManager] ✅ PowerUp spawner started");
        }
    }

    /// <summary>
    /// Stop all spawner systems
    /// </summary>
    private void StopAllSpawners()
    {
        if (obstacleSpawner != null)
        {
            obstacleSpawner.StopSpawning();
            Debug.Log("[GameManager] 🛑 Obstacle spawner stopped");
        }

        if (enemySpawner != null)
        {
            enemySpawner.StopSpawning();
            Debug.Log("[GameManager] 🛑 Enemy spawner stopped");
        }

        if (powerUpSpawner != null)
        {
            powerUpSpawner.StopSpawning();
            Debug.Log("[GameManager] 🛑 PowerUp spawner stopped");
        }
    }

    /// <summary>
    /// Player loses a life (or uses shield)
    /// </summary>
    public void LoseLife()
    {
        // Check Shield
        if (PowerUpManager.Instance != null && PowerUpManager.Instance.HasShield())
        {
            PowerUpManager.Instance.UseShield();
            Debug.Log("[GameManager] 🛡️ Shield blocked!");

            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayScore();
            }
            return;
        }

        // Lose life
        lives--;
        Debug.Log($"[GameManager] 💔 Life lost! Remaining: {lives}");

        // NEW: Play player damage sound (LOUDEST!)
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayPlayerDamage();
        }

        OnLivesChanged?.Invoke(lives);

        if (lives <= 0)
        {
            GameOverSequence();
        }
    }

    /// <summary>
    /// Add score points
    /// </summary>
    public void AddScore(int points)
    {
        if (isGameOver) return;

        score += points;
        OnScoreChanged?.Invoke(score);

        if (score % 100 == 0 && AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayScore();
        }
    }

    /// <summary>
    /// Called when player dodges an obstacle
    /// </summary>
    public void ObstacleDodged()
    {
        AddScore(scorePerObstacle);
    }

    /// <summary>
    /// Trigger game over sequence
    /// </summary>
    private void GameOverSequence()
    {
        isGameOver = true;

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayGameOver();
        }

        Debug.Log("[GameManager] 💀 GAME OVER!");
        Debug.Log($"[GameManager] Final Score: {score}");

        // Stop all game systems
        StopAllSpawners();

        if (playerShooting != null)
        {
            playerShooting.StopShooting();
            Debug.Log("[GameManager] 🛑 Player shooting stopped");
        }

        // Check high score
        if (score > highScore)
        {
            isNewRecord = true;
            highScore = score;
            PlayerPrefs.SetInt("HighScore", highScore);
            PlayerPrefs.Save();
            Debug.Log($"[GameManager] 🏆 NEW HIGH SCORE: {highScore}!");
        }
        else
        {
            isNewRecord = false;
        }

        // Notify UI
        OnGameOver?.Invoke();

        // Freeze game after short delay
        Invoke(nameof(StopGame), 1f);
    }

    /// <summary>
    /// Freeze the game (time scale = 0)
    /// </summary>
    private void StopGame()
    {
        Time.timeScale = 0f;
        Debug.Log("[GameManager] Game stopped. Press R to Restart or use UI buttons");
    }

    /// <summary>
    /// CENTRALIZED RESTART - Simple scene reload
    /// </summary>
    public void RestartGame()
    {
        // Prevent multiple restart calls
        if (isRestarting)
        {
            Debug.LogWarning("[GameManager] ⚠️ Restart already in progress, ignoring");
            return;
        }

        isRestarting = true;
        isInitialized = false;

        Debug.Log("[GameManager] ===== RESTARTING GAME =====");

        // CRITICAL: Unfreeze time BEFORE scene reload
        Time.timeScale = 1f;

        // Cancel any pending invokes
        CancelInvoke();

        // Reload current scene
        string currentScene = SceneManager.GetActiveScene().name;
        Debug.Log($"[GameManager] Reloading scene: {currentScene}");

        SceneManager.LoadScene(currentScene);
    }

    // Public Getters
    public int GetLives() => lives;
    public int GetScore() => score;
    public int GetHighScore() => highScore;
    public bool IsGameOver() => isGameOver;
    public bool IsNewRecord() => isNewRecord;
    public bool IsInitialized() => isInitialized;
}
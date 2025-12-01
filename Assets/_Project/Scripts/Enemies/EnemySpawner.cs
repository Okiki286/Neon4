using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Enemy Spawner System
/// Spawns Safe (70%) and Danger (30%) enemies with progressive difficulty
/// INTEGRATED WITH LANE RESERVATION SYSTEM
/// Prevents spawning behind obstacles (unfair scenarios)
/// 
/// UPDATED: Spawn height changed to Y=1 for proper alignment with player and visuals
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("Enemy Prefabs")]
    [SerializeField] private GameObject safeEnemyPrefab;
    [SerializeField] private GameObject dangerEnemyPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnDistance = 30f;
    [SerializeField] private float spawnHeight = 1f;  // UPDATED: Changed from 0.5f to 1f

    [Header("Timing")]
    [SerializeField] private float initialSpawnInterval = 2.5f;
    [SerializeField] private float minSpawnInterval = 1.2f;
    [SerializeField] private float intervalDecreaseRate = 0.05f;

    [Header("Spawn Rates")]
    [SerializeField] private float safeSpawnChance = 70f;     // 70%
    [SerializeField] private float dangerSpawnChance = 30f;   // 30%

    [Header("Danger Enemy Rules")]
    [SerializeField] private float dangerDelayTime = 10f;     // NO Danger first 10s

    [Header("Speed Progression")]
    [SerializeField] private float initialEnemySpeed = 8f;
    [SerializeField] private float maxEnemySpeed = 16f;
    [SerializeField] private float speedIncreaseRate = 0.5f;
    [SerializeField] private float speedIncreaseInterval = 20f; // Increase every 20s

    [Header("HP Scaling for Danger Enemies")]
    [SerializeField] private int dangerMinHP = 2;
    [SerializeField] private int dangerMaxHP = 3;

    [Header("Lane Settings - 3 LANE SYSTEM")]
    [SerializeField] private int numberOfLanes = 3;
    [SerializeField] private float laneWidth = 2f;

    [Header("Lane Reservation Integration")]
    [SerializeField] private bool enableReservationLogs = true;

    [Header("References")]
    [SerializeField] private PlayerController playerController;

    // State
    private float[] lanePositions;
    private float currentSpawnInterval;
    private float currentEnemySpeed;
    private int lastSpawnedLane = -1;
    private bool isSpawning = false;
    private float gameTime = 0f;
    private bool canSpawnDanger = false;

    void Awake()
    {
        InitializeLanes();

        // Find player controller if not assigned
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
        }
    }

    void Start()
    {
        // Initialize spawn parameters
        currentSpawnInterval = initialSpawnInterval;
        currentEnemySpeed = initialEnemySpeed;

        // Verify Lane Reservation System exists
        if (LaneReservationSystem.Instance == null)
        {
            Debug.LogError("[EnemySpawner] ❌ LaneReservationSystem not found! Please add it to the scene!");
        }

        // Start difficulty progression
        StartCoroutine(IncreaseDifficulty());

        // Enable Danger enemies after delay
        StartCoroutine(EnableDangerEnemiesAfterDelay());

        Debug.Log("[EnemySpawner] Initialized 3-LANE system with Lane Reservation");
        Debug.Log("[EnemySpawner] Danger enemies will spawn after " + dangerDelayTime + "s");
        Debug.Log("[EnemySpawner] Enemy spawn height set to Y=" + spawnHeight);
        Debug.Log("[EnemySpawner] Ready - Waiting for GameManager to start spawning");
    }

    void Update()
    {
        if (isSpawning)
        {
            gameTime += Time.deltaTime;
        }
    }

    /// <summary>
    /// Initialize lane positions for 3 lanes
    /// Lane 0 (Left): X = -2
    /// Lane 1 (Center): X = 0
    /// Lane 2 (Right): X = +2
    /// </summary>
    private void InitializeLanes()
    {
        lanePositions = new float[numberOfLanes];
        float startX = -(numberOfLanes - 1) * laneWidth / 2f;

        for (int i = 0; i < numberOfLanes; i++)
        {
            lanePositions[i] = startX + (i * laneWidth);
        }

        Debug.Log("[EnemySpawner] Initialized " + numberOfLanes + " lanes: " + string.Join(", ", lanePositions));
    }

    /// <summary>
    /// Start spawning enemies
    /// </summary>
    public void StartSpawning()
    {
        if (isSpawning) return;

        isSpawning = true;
        StartCoroutine(SpawnRoutine());
        Debug.Log("[EnemySpawner] Started spawning enemies");
    }

    /// <summary>
    /// Stop spawning enemies
    /// </summary>
    public void StopSpawning()
    {
        isSpawning = false;
        Debug.Log("[EnemySpawner] Stopped spawning");
    }

    /// <summary>
    /// Main spawn coroutine
    /// </summary>
    private IEnumerator SpawnRoutine()
    {
        while (isSpawning)
        {
            SpawnEnemy();

            // Wait for random interval (adds unpredictability)
            float randomOffset = Random.Range(-0.3f, 0.3f);
            float waitTime = Mathf.Max(0.5f, currentSpawnInterval + randomOffset);

            yield return new WaitForSeconds(waitTime);
        }
    }

    /// <summary>
    /// Spawn a single enemy (Safe or Danger based on weighted chance)
    /// NOW WITH LANE RESERVATION SYSTEM INTEGRATION!
    /// Spawns at Y=1 for proper alignment
    /// </summary>
    private void SpawnEnemy()
    {
        // Check prefabs
        if (safeEnemyPrefab == null)
        {
            Debug.LogError("[EnemySpawner] Safe enemy prefab not assigned!");
            return;
        }

        if (LaneReservationSystem.Instance == null)
        {
            Debug.LogError("[EnemySpawner] Lane Reservation System not available!");
            return;
        }

        // STEP 1: Determine enemy type
        EnemyType enemyType = DetermineEnemyType();
        GameObject prefabToSpawn = enemyType == EnemyType.Safe ? safeEnemyPrefab : dangerEnemyPrefab;

        // If Danger not available yet, fallback to Safe
        if (enemyType == EnemyType.Danger && dangerEnemyPrefab == null)
        {
            Debug.LogWarning("[EnemySpawner] Danger enemy prefab not assigned! Spawning Safe instead.");
            prefabToSpawn = safeEnemyPrefab;
            enemyType = EnemyType.Safe;
        }

        // STEP 2: Get available lanes from reservation system
        List<int> availableLanes = LaneReservationSystem.Instance.GetAvailableLanes(ObjectType.Enemy);

        if (availableLanes.Count == 0)
        {
            if (enableReservationLogs)
            {
                Debug.LogWarning("[EnemySpawner] ⚠️ No lanes available for enemy - skipping spawn (obstacles blocking all lanes)");
            }
            return; // No available lanes - skip this spawn (GAME DESIGNER: This is intentional fairness!)
        }

        // STEP 3: Choose best lane (prioritize not last spawned)
        int chosenLane = ChooseBestLane(availableLanes);

        // STEP 4: Calculate spawn position at Y=1
        Vector3 spawnPosition = new Vector3(
            lanePositions[chosenLane],
            spawnHeight,  // Y=1 for proper alignment with player and visual effects
            spawnDistance
        );

        // STEP 5: Instantiate enemy
        GameObject enemyObj = Instantiate(prefabToSpawn, spawnPosition, Quaternion.identity);
        enemyObj.name = enemyType.ToString() + "_Enemy_" + Time.time.ToString("F2");

        // STEP 6: Configure enemy stats
        Enemy enemyScript = enemyObj.GetComponent<Enemy>();
        if (enemyScript != null)
        {
            int hp = CalculateEnemyHP(enemyType);
            enemyScript.SetStats(enemyType, hp, currentEnemySpeed);
        }
        else
        {
            Debug.LogError("[EnemySpawner] Enemy prefab missing Enemy.cs component!");
        }

        // STEP 7: REQUEST LANE RESERVATION
        bool reserved = LaneReservationSystem.Instance.RequestLaneForEnemy(chosenLane, enemyObj);

        if (!reserved)
        {
            // This shouldn't happen since we checked availability, but just in case
            Debug.LogError($"[EnemySpawner] ❌ Failed to reserve lane {chosenLane} - destroying enemy");
            Destroy(enemyObj);
            return;
        }

        lastSpawnedLane = chosenLane;

        if (enableReservationLogs && Random.value < 0.2f) // 20% chance to log
        {
            Debug.Log($"[EnemySpawner] ✅ Spawned {enemyType} at Y={spawnHeight} in lane {chosenLane} (reserved) - HP: {CalculateEnemyHP(enemyType)}, Available lanes: {string.Join(",", availableLanes)}");
        }
    }

    /// <summary>
    /// Choose best lane from available lanes
    /// Prioritizes lanes that aren't the last spawned lane
    /// </summary>
    private int ChooseBestLane(List<int> availableLanes)
    {
        // Filter out last spawned lane if possible
        List<int> preferredLanes = new List<int>();

        foreach (int lane in availableLanes)
        {
            if (lane != lastSpawnedLane)
            {
                preferredLanes.Add(lane);
            }
        }

        // If we have preferred lanes, choose from them
        if (preferredLanes.Count > 0)
        {
            return preferredLanes[Random.Range(0, preferredLanes.Count)];
        }

        // Otherwise, choose from all available lanes
        return availableLanes[Random.Range(0, availableLanes.Count)];
    }

    /// <summary>
    /// Determine which enemy type to spawn based on weighted random
    /// </summary>
    private EnemyType DetermineEnemyType()
    {
        // If Danger enemies not enabled yet, always spawn Safe
        if (!canSpawnDanger)
        {
            return EnemyType.Safe;
        }

        // Weighted random selection
        float randomValue = Random.Range(0f, 100f);

        // Safe: 0-70 (70%)
        if (randomValue < safeSpawnChance)
        {
            return EnemyType.Safe;
        }
        // Danger: 70-100 (30%)
        else
        {
            return EnemyType.Danger;
        }
    }

    /// <summary>
    /// Calculate HP for enemy based on type
    /// </summary>
    private int CalculateEnemyHP(EnemyType type)
    {
        if (type == EnemyType.Safe)
        {
            return 1; // Safe enemies always have 1 HP
        }
        else // Danger
        {
            // Random HP between min and max (2-3)
            return Random.Range(dangerMinHP, dangerMaxHP + 1);
        }
    }

    /// <summary>
    /// Enable Danger enemies after initial delay
    /// </summary>
    private IEnumerator EnableDangerEnemiesAfterDelay()
    {
        yield return new WaitForSeconds(dangerDelayTime);

        canSpawnDanger = true;
        Debug.Log("[EnemySpawner] 🔴 Danger enemies ENABLED!");
    }

    /// <summary>
    /// Gradually increase difficulty over time
    /// </summary>
    private IEnumerator IncreaseDifficulty()
    {
        while (true)
        {
            yield return new WaitForSeconds(speedIncreaseInterval);

            if (!isSpawning) continue;

            // Increase enemy speed
            currentEnemySpeed = Mathf.Min(currentEnemySpeed + speedIncreaseRate, maxEnemySpeed);

            // Decrease spawn interval (spawn faster)
            currentSpawnInterval = Mathf.Max(currentSpawnInterval - intervalDecreaseRate, minSpawnInterval);

            Debug.Log($"[EnemySpawner] Difficulty increased! Speed: {currentEnemySpeed:F1}, Interval: {currentSpawnInterval:F2}s");
        }
    }

    /// <summary>
    /// Stop spawning and clear all enemies (for Game Over)
    /// </summary>
    public void ClearAllEnemies()
    {
        StopSpawning();

        GameObject[] enemies = GameObject.FindGameObjectsWithTag("Enemy");
        foreach (GameObject enemy in enemies)
        {
            // Release lane reservation before destroying
            if (LaneReservationSystem.Instance != null)
            {
                LaneReservationSystem.Instance.ReleaseLane(enemy);
            }

            Destroy(enemy);
        }

        Debug.Log("[EnemySpawner] Cleared " + enemies.Length + " enemies");
    }

    /// <summary>
    /// Reset spawner for new game
    /// </summary>
    public void ResetSpawner()
    {
        StopSpawning();
        ClearAllEnemies();

        // Reset parameters
        currentSpawnInterval = initialSpawnInterval;
        currentEnemySpeed = initialEnemySpeed;
        lastSpawnedLane = -1;
        gameTime = 0f;
        canSpawnDanger = false;

        // Restart danger enemy timer
        StopAllCoroutines(); // Stop existing coroutines
        StartCoroutine(IncreaseDifficulty());
        StartCoroutine(EnableDangerEnemiesAfterDelay());

        Debug.Log("[EnemySpawner] Reset complete");
    }

    // Getters
    public float GetCurrentSpeed() => currentEnemySpeed;
    public float GetCurrentInterval() => currentSpawnInterval;
    public float GetGameTime() => gameTime;
    public bool CanSpawnDanger() => canSpawnDanger;
}
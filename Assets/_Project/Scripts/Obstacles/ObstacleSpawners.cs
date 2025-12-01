using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Spawns obstacles automatically with increasing difficulty
/// INTEGRATED WITH LANE RESERVATION SYSTEM
/// Ensures no unfair spawns behind enemies
/// </summary>
public class ObstacleSpawner : MonoBehaviour
{
    [Header("Spawn Settings")]
    [SerializeField] private GameObject obstaclePrefab;
    [SerializeField] private float spawnDistance = 30f;
    [SerializeField] private float spawnHeight = 0.5f;

    [Header("Timing")]
    [SerializeField] private float initialSpawnInterval = 2.5f;
    [SerializeField] private float minSpawnInterval = 1.0f;
    [SerializeField] private float intervalDecreaseRate = 0.05f;

    [Header("Speed Progression")]
    [SerializeField] private float initialObstacleSpeed = 10f;
    [SerializeField] private float maxObstacleSpeed = 20f;
    [SerializeField] private float speedIncreaseRate = 0.5f;
    [SerializeField] private float speedIncreaseInterval = 10f;

    [Header("Lane Settings - 3 LANE SYSTEM")]
    [SerializeField] private int numberOfLanes = 3;        // 3 LANES (was 5)
    [SerializeField] private float laneWidth = 2f;

    [Header("Lane Reservation Integration")]
    [SerializeField] private int maxLaneAttempts = 5; // How many lanes to try before giving up
    [SerializeField] private bool enableReservationLogs = true;

    // State
    private float[] lanePositions;
    private float currentSpawnInterval;
    private float currentObstacleSpeed;
    private int lastSpawnedLane = -1;
    private bool isSpawning = false;
    private float gameTime = 0f;

    void Awake()
    {
        InitializeLanes();
    }

    void Start()
    {
        // Initialize spawn parameters
        currentSpawnInterval = initialSpawnInterval;
        currentObstacleSpeed = initialObstacleSpeed;

        // Verify Lane Reservation System exists
        if (LaneReservationSystem.Instance == null)
        {
            Debug.LogError("[ObstacleSpawner] ❌ LaneReservationSystem not found! Please add it to the scene!");
        }

        // Start spawning
        StartSpawning();

        // Start difficulty progression
        StartCoroutine(IncreaseDifficulty());

        Debug.Log("[ObstacleSpawner] Initialized 3-LANE system with Lane Reservation");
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

        Debug.Log("[ObstacleSpawner] Initialized " + numberOfLanes + " lanes: " + string.Join(", ", lanePositions));
    }

    /// <summary>
    /// Start spawning obstacles
    /// </summary>
    public void StartSpawning()
    {
        if (isSpawning) return;

        isSpawning = true;
        StartCoroutine(SpawnRoutine());
        Debug.Log("[ObstacleSpawner] Started spawning");
    }

    /// <summary>
    /// Stop spawning obstacles
    /// </summary>
    public void StopSpawning()
    {
        isSpawning = false;
        Debug.Log("[ObstacleSpawner] Stopped spawning");
    }

    /// <summary>
    /// Main spawn coroutine
    /// </summary>
    private IEnumerator SpawnRoutine()
    {
        while (isSpawning)
        {
            SpawnObstacle();

            // Wait for random interval (adds unpredictability)
            float randomOffset = Random.Range(-0.3f, 0.3f);
            float waitTime = Mathf.Max(0.5f, currentSpawnInterval + randomOffset);

            yield return new WaitForSeconds(waitTime);
        }
    }

    /// <summary>
    /// Spawn a single obstacle
    /// NOW WITH LANE RESERVATION SYSTEM INTEGRATION!
    /// </summary>
    private void SpawnObstacle()
    {
        if (obstaclePrefab == null)
        {
            Debug.LogError("[ObstacleSpawner] No obstacle prefab assigned!");
            return;
        }

        if (LaneReservationSystem.Instance == null)
        {
            Debug.LogError("[ObstacleSpawner] Lane Reservation System not available!");
            return;
        }

        // STEP 1: Get available lanes from reservation system
        List<int> availableLanes = LaneReservationSystem.Instance.GetAvailableLanes(ObjectType.Obstacle);

        if (availableLanes.Count == 0)
        {
            if (enableReservationLogs)
            {
                Debug.LogWarning("[ObstacleSpawner] ⚠️ No lanes available for obstacle - skipping spawn");
            }
            return; // No available lanes - skip this spawn
        }

        // STEP 2: Choose preferred lane (prioritize not last spawned)
        int chosenLane = ChooseBestLane(availableLanes);

        // STEP 3: Calculate spawn position
        Vector3 spawnPosition = new Vector3(
            lanePositions[chosenLane],
            spawnHeight,
            spawnDistance
        );

        // STEP 4: Instantiate obstacle
        GameObject obstacle = Instantiate(obstaclePrefab, spawnPosition, Quaternion.identity);
        obstacle.name = "Obstacle_" + Time.time.ToString("F2");

        // STEP 5: Set obstacle speed
        Obstacle obstacleScript = obstacle.GetComponent<Obstacle>();
        if (obstacleScript != null)
        {
            obstacleScript.SetSpeed(currentObstacleSpeed);
        }

        // STEP 6: REQUEST LANE RESERVATION
        bool reserved = LaneReservationSystem.Instance.RequestLaneForObstacle(chosenLane, obstacle);

        if (!reserved)
        {
            // This shouldn't happen since we checked availability, but just in case
            Debug.LogError($"[ObstacleSpawner] ❌ Failed to reserve lane {chosenLane} - destroying obstacle");
            Destroy(obstacle);
            return;
        }

        lastSpawnedLane = chosenLane;

        if (enableReservationLogs && Random.value < 0.2f) // 20% chance to log
        {
            Debug.Log($"[ObstacleSpawner] ✅ Spawned in lane {chosenLane} (reserved) - Available lanes were: {string.Join(",", availableLanes)}");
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
    /// Gradually increase difficulty over time
    /// </summary>
    private IEnumerator IncreaseDifficulty()
    {
        while (true)
        {
            yield return new WaitForSeconds(speedIncreaseInterval);

            if (!isSpawning) continue;

            // Increase obstacle speed
            currentObstacleSpeed = Mathf.Min(currentObstacleSpeed + speedIncreaseRate, maxObstacleSpeed);

            // Decrease spawn interval (spawn faster)
            currentSpawnInterval = Mathf.Max(currentSpawnInterval - intervalDecreaseRate, minSpawnInterval);

            Debug.Log("[ObstacleSpawner] Difficulty increased! Speed: " + currentObstacleSpeed.ToString("F1") + ", Interval: " + currentSpawnInterval.ToString("F2") + "s");
        }
    }

    /// <summary>
    /// Stop spawning and clear all obstacles (for Game Over)
    /// </summary>
    public void ClearAllObstacles()
    {
        StopSpawning();

        GameObject[] obstacles = GameObject.FindGameObjectsWithTag("Obstacle");
        foreach (GameObject obstacle in obstacles)
        {
            // Release lane reservation before destroying
            if (LaneReservationSystem.Instance != null)
            {
                LaneReservationSystem.Instance.ReleaseLane(obstacle);
            }

            Destroy(obstacle);
        }

        Debug.Log("[ObstacleSpawner] Cleared " + obstacles.Length + " obstacles");
    }

    /// <summary>
    /// Reset spawner for new game
    /// </summary>
    public void ResetSpawner()
    {
        StopSpawning();
        ClearAllObstacles();

        // Reset parameters
        currentSpawnInterval = initialSpawnInterval;
        currentObstacleSpeed = initialObstacleSpeed;
        lastSpawnedLane = -1;
        gameTime = 0f;

        Debug.Log("[ObstacleSpawner] Reset complete");
    }

    // Getters
    public float GetCurrentSpeed() => currentObstacleSpeed;
    public float GetCurrentInterval() => currentSpawnInterval;
    public float GetGameTime() => gameTime;
}
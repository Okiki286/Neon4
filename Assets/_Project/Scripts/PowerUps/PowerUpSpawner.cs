using UnityEngine;
using System.Collections;

/// <summary>
/// Spawns power-ups with weighted random selection
/// Launch power-ups: Shield (35%), Overcharge (25%), TimeWarp (20%)
/// Rules: No spawn first 5 seconds, respawn every 3-4 seconds
/// UPDATED: 3 LANE SYSTEM (from 5)
/// </summary>
public class PowerUpSpawner : MonoBehaviour
{
    [Header("Power-Up Prefabs")]
    [SerializeField] private GameObject shieldCorePrefab;
    [SerializeField] private GameObject overchargePrefab;
    [SerializeField] private GameObject timeWarpPrefab;

    [Header("Spawn Settings")]
    [SerializeField] private float spawnDistance = 30f;
    [SerializeField] private float spawnHeight = 0.5f;

    [Header("Timing")]
    [SerializeField] private float initialDelay = 5f; // No spawn first 5 seconds
    [SerializeField] private float minSpawnInterval = 3f;
    [SerializeField] private float maxSpawnInterval = 4f;

    [Header("Spawn Probabilities (Launch Power-Ups)")]
    [SerializeField] private float shieldSpawnChance = 35f;    // 35%
    [SerializeField] private float overchargeSpawnChance = 25f; // 25%
    [SerializeField] private float timeWarpSpawnChance = 20f;   // 20%
    // Total: 80% (20% chance of no spawn for spacing)

    [Header("Lane Settings - 3 LANE SYSTEM")]
    [SerializeField] private int numberOfLanes = 3;        // 3 LANES (was 5)
    [SerializeField] private float laneWidth = 2f;

    [Header("References")]
    [SerializeField] private PlayerController playerController;

    // State
    private float[] lanePositions;
    private bool isSpawning = false;
    private float gameTime = 0f;
    private int lastSpawnedLane = -1;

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
        // Start spawning after initial delay
        StartCoroutine(StartSpawningDelayed());

        Debug.Log("[PowerUpSpawner] Initialized 3-LANE system - Will start spawning after " + initialDelay + "s");
    }

    void Update()
    {
        if (isSpawning)
        {
            gameTime += Time.deltaTime;
        }
    }

    /// <summary>
    /// Initialize lane positions (same as obstacles)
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

        Debug.Log("[PowerUpSpawner] Initialized " + numberOfLanes + " lanes: " + string.Join(", ", lanePositions));
    }

    /// <summary>
    /// Wait for initial delay before starting spawns
    /// </summary>
    private IEnumerator StartSpawningDelayed()
    {
        yield return new WaitForSeconds(initialDelay);
        StartSpawning();
    }

    /// <summary>
    /// Start spawning power-ups
    /// </summary>
    public void StartSpawning()
    {
        if (isSpawning) return;

        isSpawning = true;
        StartCoroutine(SpawnRoutine());
        Debug.Log("[PowerUpSpawner] Started spawning power-ups");
    }

    /// <summary>
    /// Stop spawning power-ups
    /// </summary>
    public void StopSpawning()
    {
        isSpawning = false;
        Debug.Log("[PowerUpSpawner] Stopped spawning");
    }

    /// <summary>
    /// Main spawn coroutine
    /// </summary>
    private IEnumerator SpawnRoutine()
    {
        while (isSpawning)
        {
            // Try to spawn a power-up (weighted random)
            TrySpawnPowerUp();

            // Wait random interval between spawns (3-4 seconds)
            float waitTime = Random.Range(minSpawnInterval, maxSpawnInterval);
            yield return new WaitForSeconds(waitTime);
        }
    }

    /// <summary>
    /// Attempt to spawn a power-up using weighted random selection
    /// </summary>
    private void TrySpawnPowerUp()
    {
        // Weighted random selection
        float randomValue = Random.Range(0f, 100f);
        GameObject prefabToSpawn = null;
        string powerUpName = "";

        // Shield Core: 0-35 (35%)
        if (randomValue < shieldSpawnChance)
        {
            prefabToSpawn = shieldCorePrefab;
            powerUpName = "Shield Core";
        }
        // Overcharge: 35-60 (25%)
        else if (randomValue < shieldSpawnChance + overchargeSpawnChance)
        {
            prefabToSpawn = overchargePrefab;
            powerUpName = "Overcharge";
        }
        // Time Warp: 60-80 (20%)
        else if (randomValue < shieldSpawnChance + overchargeSpawnChance + timeWarpSpawnChance)
        {
            prefabToSpawn = timeWarpPrefab;
            powerUpName = "Time Warp";
        }
        // No spawn: 80-100 (20% chance for spacing)
        else
        {
            Debug.Log("[PowerUpSpawner] Skip spawn cycle (spacing)");
            return;
        }

        // Check if prefab exists
        if (prefabToSpawn == null)
        {
            Debug.LogWarning("[PowerUpSpawner] Prefab not assigned for " + powerUpName);
            return;
        }

        // Spawn the power-up
        SpawnPowerUp(prefabToSpawn, powerUpName);
    }

    /// <summary>
    /// Spawn a specific power-up prefab
    /// </summary>
    private void SpawnPowerUp(GameObject prefab, string powerUpName)
    {
        // Choose random lane (avoid spawning in same lane twice in a row)
        int lane = ChooseRandomLane();

        // Calculate spawn position
        Vector3 spawnPosition = new Vector3(
            lanePositions[lane],
            spawnHeight,
            spawnDistance
        );

        // Instantiate power-up
        GameObject powerUp = Instantiate(prefab, spawnPosition, Quaternion.identity);
        powerUp.name = powerUpName + "_" + Time.time.ToString("F2");

        // Set speed to match current game speed
        PowerUp powerUpScript = powerUp.GetComponent<PowerUp>();
        if (powerUpScript != null && playerController != null)
        {
            float currentSpeed = playerController.GetCurrentSpeed();
            powerUpScript.SetSpeed(currentSpeed);
        }

        lastSpawnedLane = lane;

        Debug.Log($"[PowerUpSpawner] Spawned {powerUpName} in lane {lane}");
    }

    /// <summary>
    /// Choose random lane avoiding last spawned lane
    /// </summary>
    private int ChooseRandomLane()
    {
        int lane;
        int attempts = 0;

        do
        {
            lane = Random.Range(0, numberOfLanes);
            attempts++;

            // After 5 attempts, allow same lane (prevent infinite loop)
            if (attempts > 5) break;

        } while (lane == lastSpawnedLane);

        return lane;
    }

    /// <summary>
    /// Clear all power-ups from scene
    /// </summary>
    public void ClearAllPowerUps()
    {
        GameObject[] powerUps = GameObject.FindGameObjectsWithTag("PowerUp");
        foreach (GameObject powerUp in powerUps)
        {
            Destroy(powerUp);
        }

        Debug.Log("[PowerUpSpawner] Cleared " + powerUps.Length + " power-ups");
    }

    /// <summary>
    /// Reset spawner for new game
    /// </summary>
    public void ResetSpawner()
    {
        StopSpawning();
        ClearAllPowerUps();

        gameTime = 0f;
        lastSpawnedLane = -1;

        Debug.Log("[PowerUpSpawner] Reset complete");
    }

    // Getters
    public bool IsSpawning() => isSpawning;
    public float GetGameTime() => gameTime;
}
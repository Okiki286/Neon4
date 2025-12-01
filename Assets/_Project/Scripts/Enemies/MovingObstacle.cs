using UnityEngine;

/// <summary>
/// Moving Obstacle - moves horizontally between lanes while approaching player
/// More challenging variant that requires timing
/// UPDATED: 3 LANE SYSTEM (from 5)
/// </summary>
public class MovingObstacle : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float forwardSpeed = 10f;
    [SerializeField] private float lateralSpeed = 3f; // Speed of lane switching
    [SerializeField] private float switchInterval = 1.5f; // Time between lane switches

    [Header("Lane Settings - 3 LANE SYSTEM")]
    [SerializeField] private int numberOfLanes = 3;        // 3 LANES (was 5)
    [SerializeField] private float laneWidth = 2f;

    private float[] lanePositions;
    private int currentLane;
    private int targetLane;
    private bool isActive = false;
    private float switchTimer = 0f;

    void Awake()
    {
        InitializeLanes();
    }

    void Start()
    {
        isActive = true;

        // Start in a random lane
        currentLane = Random.Range(0, numberOfLanes);
        transform.position = new Vector3(lanePositions[currentLane], transform.position.y, transform.position.z);

        // Pick first target lane
        PickNewTargetLane();

        Debug.Log("[MovingObstacle] Started in lane " + currentLane + " (3-LANE system)");
    }

    /// <summary>
    /// Initialize lane positions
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
    }

    /// <summary>
    /// Set forward speed (called by spawner)
    /// </summary>
    public void SetSpeed(float speed)
    {
        forwardSpeed = speed;
        Debug.Log("[MovingObstacle] Speed set to " + speed);
    }

    void Update()
    {
        if (!isActive) return;

        // Move forward (toward player)
        transform.position += Vector3.back * forwardSpeed * Time.deltaTime;

        // Move laterally toward target lane
        float targetX = lanePositions[targetLane];
        float currentX = transform.position.x;
        float newX = Mathf.MoveTowards(currentX, targetX, lateralSpeed * Time.deltaTime);

        transform.position = new Vector3(newX, transform.position.y, transform.position.z);

        // Check if reached target lane
        if (Mathf.Abs(newX - targetX) < 0.1f)
        {
            currentLane = targetLane;
        }

        // Timer for switching lanes
        switchTimer += Time.deltaTime;
        if (switchTimer >= switchInterval)
        {
            switchTimer = 0f;
            PickNewTargetLane();
        }

        // Cleanup if passed player
        if (transform.position.z < -20f)
        {
            Debug.Log("[MovingObstacle] Passed cleanup - destroying");
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Pick a new random target lane (different from current)
    /// </summary>
    private void PickNewTargetLane()
    {
        int newLane;
        int attempts = 0;

        do
        {
            newLane = Random.Range(0, numberOfLanes);
            attempts++;

            if (attempts > 10) break; // Safety
        }
        while (newLane == currentLane);

        targetLane = newLane;
        Debug.Log("[MovingObstacle] Switching from lane " + currentLane + " to lane " + targetLane);
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // CHECK: Is Overcharge active?
            if (PowerUpManager.Instance != null && PowerUpManager.Instance.IsOverchargeActive())
            {
                // OVERCHARGE MODE: Destroy obstacle without damage!
                Debug.Log("⚡ [MovingObstacle] DESTROYED BY OVERCHARGE!");

                // Visual effects
                if (ParticleManager.Instance != null)
                {
                    ParticleManager.Instance.SpawnHitExplosion(transform.position);
                }

                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlayHit();
                }

                // Award points
                if (GameManagerTest.Instance != null)
                {
                    GameManagerTest.Instance.ObstacleDodged();
                }

                isActive = false;
                Destroy(gameObject);
                return;
            }

            // NORMAL HIT: Player takes damage
            Debug.Log("💥 [MovingObstacle] HIT PLAYER!");

            // Visual effects
            if (CameraShake.Instance != null)
            {
                CameraShake.Instance.Shake(0.2f, 0.3f);
            }

            if (ScreenFlash.Instance != null)
            {
                ScreenFlash.Instance.Flash();
            }

            if (ParticleManager.Instance != null)
            {
                ParticleManager.Instance.SpawnHitExplosion(transform.position);
            }

            // Audio feedback
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayHit();
            }

            // Tell GameManager
            if (GameManagerTest.Instance != null)
            {
                GameManagerTest.Instance.LoseLife();
            }

            // Destroy this obstacle
            isActive = false;
            Destroy(gameObject);
        }
    }
}
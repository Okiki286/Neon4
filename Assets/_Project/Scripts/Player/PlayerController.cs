using UnityEngine;

/// <summary>
/// Main player controller for lane-based movement system.
/// Player stays at Z=0, world moves toward player (System B)
/// NOW WITH UI INPUT BLOCKING - Won't move when clicking UI buttons!
/// UPDATED: 3 LANE SYSTEM (from 5)
/// UPDATED: Instant lane switching - no need to wait for transition to complete
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement Settings")]
    [SerializeField] private float worldSpeed = 10f; // Speed at which world moves toward player
    [SerializeField] private float laneSpeed = 8f;
    [SerializeField] private float speedIncreaseRate = 0.5f;
    [SerializeField] private float speedIncreaseInterval = 10f;

    [Header("Lane Configuration - 3 LANE SYSTEM")]
    [SerializeField] private int numberOfLanes = 3;        // 3 LANES (was 5)
    [SerializeField] private float laneWidth = 2f;
    [SerializeField] private int startingLane = 1;         // Lane 1 = CENTER (was 2)

    [Header("Input Settings")]
    [SerializeField] private float swipeThreshold = 50f;
    [SerializeField] private float inputCooldown = 0.1f;   // NEW: Minimum time between inputs (prevents spam)

    [Header("References")]
    [SerializeField] private Transform ballModel;

    // Private variables
    private Rigidbody rb;
    private int currentLane;
    private float targetXPosition;
    private Vector2 touchStartPos;
    private float speedTimer = 0f;
    private float currentForwardSpeed;
    private float lastInputTime = 0f;  // NEW: Track last input time

    // Lane positions cache
    private float[] lanePositions;

    // State
    private bool isPlaying = false;

    #region Unity Lifecycle

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true; // We control movement manually

        InitializeLanes();
        currentForwardSpeed = worldSpeed; // World speed, not player speed
    }

    private void Start()
    {
        // Start in middle lane at Z=0
        currentLane = startingLane;
        targetXPosition = lanePositions[currentLane];
        transform.position = new Vector3(targetXPosition, transform.position.y, 0f); // Fixed at Z=0

        // Auto-start for testing (remove when GameManager is ready)
        isPlaying = true;
        Debug.Log("[PlayerController] Auto-started in 3-LANE mode with instant lane switching");
    }

    private void Update()
    {
        if (!isPlaying) return;

        HandleInput();
        UpdateSpeed();
        MoveLane();
        // Player stays at Z=0, world moves toward player
    }

    private void FixedUpdate()
    {
        // No forward movement - player is stationary
        // World objects move toward player instead
    }

    #endregion

    #region Initialization

    /// <summary>
    /// Calculate and cache lane positions based on lane count and width
    /// 3 LANES: Left (-2), Center (0), Right (+2)
    /// </summary>
    private void InitializeLanes()
    {
        lanePositions = new float[numberOfLanes];

        // Calculate lane positions centered around 0
        float totalWidth = (numberOfLanes - 1) * laneWidth;
        float startX = -totalWidth / 2f;

        for (int i = 0; i < numberOfLanes; i++)
        {
            lanePositions[i] = startX + (i * laneWidth);
        }

        Debug.Log($"[PlayerController] 3-LANE SYSTEM initialized. Positions: {string.Join(", ", lanePositions)}");
        Debug.Log($"[PlayerController] Lane 0 (Left): {lanePositions[0]}, Lane 1 (Center): {lanePositions[1]}, Lane 2 (Right): {lanePositions[2]}");
    }

    #endregion

    #region Movement

    /// <summary>
    /// Player stays stationary at Z=0
    /// World moves toward player instead (System B)
    /// </summary>

    /// <summary>
    /// Smooth lane transition using Lerp
    /// NOW INSTANT - Player can switch lanes anytime during transition!
    /// </summary>
    private void MoveLane()
    {
        Vector3 currentPos = transform.position;
        float newX = Mathf.Lerp(currentPos.x, targetXPosition, laneSpeed * Time.deltaTime);

        transform.position = new Vector3(newX, currentPos.y, currentPos.z);

        // No more blocking - player can always switch lanes!
    }

    /// <summary>
    /// Gradually increase world speed over time
    /// This creates the illusion of player accelerating
    /// </summary>
    private void UpdateSpeed()
    {
        speedTimer += Time.deltaTime;

        if (speedTimer >= speedIncreaseInterval)
        {
            speedTimer = 0f;
            currentForwardSpeed += speedIncreaseRate;

            Debug.Log($"[PlayerController] World speed increased to {currentForwardSpeed:F1}");

            // Notify game manager to update world speed
            // GameManager.Instance?.OnSpeedIncrease(currentForwardSpeed);  // TODO: Uncomment when GameManager exists
        }
    }

    #endregion

    #region Input Handling

    /// <summary>
    /// Handle touch input for lane switching
    /// NOW BLOCKS INPUT WHEN TOUCHING UI ELEMENTS OR GAME IS PAUSED!
    /// UPDATED: No longer waits for transition - instant input response!
    /// </summary>
    private void HandleInput()
    {
        // NEW: Cooldown check to prevent input spam
        if (Time.time - lastInputTime < inputCooldown)
        {
            return;
        }

        // CRITICAL: Don't process input if game is paused (Time.timeScale = 0)
        if (Time.timeScale == 0f)
        {
            return;
        }

        // CRITICAL: Don't process input if game is over
        if (GameManagerTest.Instance != null && GameManagerTest.Instance.IsGameOver())
        {
            return;
        }

        // Mobile touch input
        if (Input.touchCount > 0)
        {
            Touch touch = Input.GetTouch(0);

            // IMPORTANT: Ignore touch if it's over UI (like pause button)
            if (touch.phase == TouchPhase.Began)
            {
                // Check if touch started on UI
                if (UnityEngine.EventSystems.EventSystem.current != null &&
                    UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                {
                    return; // Don't process this touch, it's on UI
                }

                touchStartPos = touch.position;
            }
            else if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Ended)
            {
                Vector2 touchEndPos = touch.position;
                Vector2 swipeDelta = touchEndPos - touchStartPos;

                // Swipe detection
                if (Mathf.Abs(swipeDelta.x) > swipeThreshold)
                {
                    if (swipeDelta.x > 0)
                        MoveRight();
                    else
                        MoveLeft();
                }
                // Tap detection (quick tap with minimal movement)
                else if (touch.phase == TouchPhase.Ended && swipeDelta.magnitude < 20f)
                {
                    // Tap left side = move left, tap right side = move right
                    float screenMiddle = Screen.width * 0.5f;

                    if (touch.position.x > screenMiddle)
                        MoveRight();
                    else
                        MoveLeft();
                }
            }
        }
        // Mouse input for desktop/WebGL (simulates touch)
        else if (Input.GetMouseButtonDown(0))
        {
            // Check if mouse is over UI
            if (UnityEngine.EventSystems.EventSystem.current != null &&
                UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            {
                return; // Don't process this click, it's on UI
            }

            touchStartPos = Input.mousePosition;
        }
        else if (Input.GetMouseButtonUp(0))
        {
            Vector2 mouseDelta = (Vector2)Input.mousePosition - touchStartPos;

            // Swipe
            if (Mathf.Abs(mouseDelta.x) > swipeThreshold)
            {
                if (mouseDelta.x > 0)
                    MoveRight();
                else
                    MoveLeft();
            }
            // Tap
            else if (mouseDelta.magnitude < 20f)
            {
                float screenMiddle = Screen.width * 0.5f;

                if (Input.mousePosition.x > screenMiddle)
                    MoveRight();
                else
                    MoveLeft();
            }
        }

        // Keyboard for desktop/WebGL (works everywhere now!)
        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.A))
            MoveLeft();
        else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.D))
            MoveRight();
    }

    #endregion

    #region Lane Switching

    /// <summary>
    /// Move to lane on the right
    /// UPDATED: No longer blocks input - instant response!
    /// </summary>
    private void MoveRight()
    {
        if (currentLane < numberOfLanes - 1)
        {
            currentLane++;
            targetXPosition = lanePositions[currentLane];
            lastInputTime = Time.time;  // NEW: Update last input time

            // Play swipe sound
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySwipe();
            }

            Debug.Log($"[PlayerController] Moving to lane {currentLane} (X: {targetXPosition}) - Instant response!");
        }
    }

    /// <summary>
    /// Move to lane on the left
    /// UPDATED: No longer blocks input - instant response!
    /// </summary>
    private void MoveLeft()
    {
        if (currentLane > 0)
        {
            currentLane--;
            targetXPosition = lanePositions[currentLane];
            lastInputTime = Time.time;  // NEW: Update last input time

            // Play swipe sound
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.PlaySwipe();
            }

            Debug.Log($"[PlayerController] Moving to lane {currentLane} (X: {targetXPosition}) - Instant response!");
        }
    }

    #endregion

    #region Public Methods

    /// <summary>
    /// Start player movement
    /// </summary>
    public void StartPlaying()
    {
        isPlaying = true;
        Debug.Log("[PlayerController] Started playing");
    }

    /// <summary>
    /// Stop player movement
    /// </summary>
    public void StopPlaying()
    {
        isPlaying = false;
        Debug.Log("[PlayerController] Stopped playing");
    }

    /// <summary>
    /// Reset player to starting position and lane
    /// Player always stays at Z=0
    /// </summary>
    public void ResetPlayer()
    {
        currentLane = startingLane;
        targetXPosition = lanePositions[currentLane];
        transform.position = new Vector3(targetXPosition, transform.position.y, 0f); // Z=0
        currentForwardSpeed = worldSpeed;
        speedTimer = 0f;
        lastInputTime = 0f;  // NEW: Reset input timer

        Debug.Log("[PlayerController] Reset to starting position (Z=0)");
    }

    /// <summary>
    /// Get current lane index
    /// </summary>
    public int GetCurrentLane()
    {
        return currentLane;
    }

    /// <summary>
    /// Get current Z position (always 0 in System B)
    /// </summary>
    public float GetCurrentZ()
    {
        return 0f; // Player is always at Z=0
    }

    /// <summary>
    /// Get current world speed
    /// </summary>
    public float GetCurrentSpeed()
    {
        return currentForwardSpeed;
    }

    /// <summary>
    /// Get world speed for spawners to use
    /// </summary>
    public float GetWorldSpeed()
    {
        return currentForwardSpeed;
    }

    /// <summary>
    /// Get lane X position by index
    /// </summary>
    public float GetLanePosition(int laneIndex)
    {
        if (laneIndex >= 0 && laneIndex < numberOfLanes)
            return lanePositions[laneIndex];

        Debug.LogWarning($"[PlayerController] Invalid lane index: {laneIndex}");
        return 0f;
    }

    #endregion

    #region Debug

    private void OnDrawGizmos()
    {
        if (lanePositions == null || lanePositions.Length == 0)
        {
            InitializeLanes();
        }

        // Draw lane lines (3 lanes)
        Gizmos.color = Color.cyan;
        foreach (float laneX in lanePositions)
        {
            Vector3 start = new Vector3(laneX, 0f, -10f);
            Vector3 end = new Vector3(laneX, 0f, 100f);
            Gizmos.DrawLine(start, end);
        }

        // Highlight current lane
        if (Application.isPlaying)
        {
            Gizmos.color = Color.yellow;
            Vector3 currentLaneStart = new Vector3(targetXPosition, 0f, -10f);
            Vector3 currentLaneEnd = new Vector3(targetXPosition, 0f, 100f);
            Gizmos.DrawLine(currentLaneStart, currentLaneEnd);
        }
    }

    #endregion
}
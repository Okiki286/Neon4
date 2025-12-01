using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Lane Reservation System - Prevents unfair scenarios
/// 
/// DESIGN SPEC:
/// - Prevents enemies spawning behind obstacles (impossible to hit)
/// - Each lane tracks: FREE, RESERVED_FOR_ENEMY, RESERVED_FOR_OBSTACLE, BLOCKED
/// - Distance-based reservation (not time-based)
/// - Piercing power-up bypasses obstacle restrictions
/// 
/// GAME DESIGNER: Ensures all encounters are avoidable or defeatable
/// </summary>
public class LaneReservationSystem : MonoBehaviour
{
    public static LaneReservationSystem Instance { get; private set; }

    [Header("Lane Configuration")]
    [SerializeField] private int numberOfLanes = 3; // Must match spawners!

    [Header("Reservation Settings")]
    [SerializeField] private ReservationMode mode = ReservationMode.Distance;
    [SerializeField] private float reservationDistanceEnemy = 15f; // Distance enemy reserves lane
    [SerializeField] private float reservationDistanceObstacle = 15f; // Distance obstacle reserves lane
    [SerializeField] private float minGapBetweenEnemyAndObstacle = 5f; // Minimum Z gap

    [Header("Power-Up Integration")]
    [SerializeField] private bool piercingOverrideEnabled = true; // Piercing bypasses obstacle restrictions

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = true;
    [SerializeField] private bool enableDebugVisuals = true;

    // Lane states
    private LaneState[] lanes;

    // Active objects tracking (for distance-based reservation)
    private Dictionary<GameObject, LaneReservation> activeReservations = new Dictionary<GameObject, LaneReservation>();

    void Awake()
    {
        // Singleton
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        // Initialize lanes
        InitializeLanes();
    }

    void Start()
    {
        if (enableDebugLogs)
        {
            Debug.Log($"[LaneReservation] System initialized with {numberOfLanes} lanes");
            Debug.Log($"[LaneReservation] Mode: {mode}, Enemy Distance: {reservationDistanceEnemy}, Obstacle Distance: {reservationDistanceObstacle}");
        }
    }

    void Update()
    {
        // Distance-based mode: Check if reserved objects have exited zone
        if (mode == ReservationMode.Distance)
        {
            UpdateDistanceBasedReservations();
        }
    }

    /// <summary>
    /// Initialize lane states
    /// </summary>
    private void InitializeLanes()
    {
        lanes = new LaneState[numberOfLanes];

        for (int i = 0; i < numberOfLanes; i++)
        {
            lanes[i] = new LaneState
            {
                laneIndex = i,
                state = LaneStateType.Free,
                reservedObject = null
            };
        }

        if (enableDebugLogs)
        {
            Debug.Log($"[LaneReservation] Initialized {numberOfLanes} lanes as FREE");
        }
    }

    /// <summary>
    /// Request lane for enemy spawn
    /// Returns true if lane is available
    /// </summary>
    public bool RequestLaneForEnemy(int laneIndex, GameObject enemyObject)
    {
        if (!IsValidLane(laneIndex)) return false;

        // Check if lane is available for enemy
        if (!IsLaneAvailableForEnemy(laneIndex))
        {
            if (enableDebugLogs)
            {
                Debug.LogWarning($"[LaneReservation] ❌ Lane {laneIndex} DENIED for Enemy - {lanes[laneIndex].state}");
            }
            return false;
        }

        // Reserve lane
        lanes[laneIndex].state = LaneStateType.ReservedForEnemy;
        lanes[laneIndex].reservedObject = enemyObject;

        // Track reservation
        activeReservations[enemyObject] = new LaneReservation
        {
            laneIndex = laneIndex,
            objectType = ObjectType.Enemy,
            spawnZ = enemyObject.transform.position.z,
            reservationDistance = reservationDistanceEnemy
        };

        if (enableDebugLogs)
        {
            Debug.Log($"[LaneReservation] ✅ Lane {laneIndex} RESERVED for Enemy at Z={enemyObject.transform.position.z:F1}");
        }

        return true;
    }

    /// <summary>
    /// Request lane for obstacle spawn
    /// Returns true if lane is available
    /// </summary>
    public bool RequestLaneForObstacle(int laneIndex, GameObject obstacleObject)
    {
        if (!IsValidLane(laneIndex)) return false;

        // Check if lane is available for obstacle
        if (!IsLaneAvailableForObstacle(laneIndex))
        {
            if (enableDebugLogs)
            {
                Debug.LogWarning($"[LaneReservation] ❌ Lane {laneIndex} DENIED for Obstacle - {lanes[laneIndex].state}");
            }
            return false;
        }

        // Reserve lane
        lanes[laneIndex].state = LaneStateType.ReservedForObstacle;
        lanes[laneIndex].reservedObject = obstacleObject;

        // Track reservation
        activeReservations[obstacleObject] = new LaneReservation
        {
            laneIndex = laneIndex,
            objectType = ObjectType.Obstacle,
            spawnZ = obstacleObject.transform.position.z,
            reservationDistance = reservationDistanceObstacle
        };

        if (enableDebugLogs)
        {
            Debug.Log($"[LaneReservation] ✅ Lane {laneIndex} RESERVED for Obstacle at Z={obstacleObject.transform.position.z:F1}");
        }

        return true;
    }

    /// <summary>
    /// Manually release lane (if object is destroyed early)
    /// </summary>
    public void ReleaseLane(GameObject obj)
    {
        if (obj == null) return;

        if (activeReservations.ContainsKey(obj))
        {
            LaneReservation reservation = activeReservations[obj];
            int laneIndex = reservation.laneIndex;

            // Free the lane
            if (lanes[laneIndex].reservedObject == obj)
            {
                lanes[laneIndex].state = LaneStateType.Free;
                lanes[laneIndex].reservedObject = null;

                if (enableDebugLogs)
                {
                    Debug.Log($"[LaneReservation] 🔓 Lane {laneIndex} RELEASED ({reservation.objectType})");
                }
            }

            activeReservations.Remove(obj);
        }
    }

    /// <summary>
    /// Check if lane is available for enemy
    /// </summary>
    private bool IsLaneAvailableForEnemy(int laneIndex)
    {
        LaneStateType state = lanes[laneIndex].state;

        // Free = OK
        if (state == LaneStateType.Free)
            return true;

        // Already reserved for enemy = OK (can stack enemies)
        if (state == LaneStateType.ReservedForEnemy)
            return true;

        // Reserved for obstacle = NOT OK (unless piercing active)
        if (state == LaneStateType.ReservedForObstacle)
        {
            // Check piercing power-up
            if (piercingOverrideEnabled && PowerUpManager.Instance != null && PowerUpManager.Instance.IsPiercingActive())
            {
                if (enableDebugLogs)
                {
                    Debug.Log($"[LaneReservation] ⚡ Piercing active - allowing enemy in obstacle lane {laneIndex}");
                }
                return true;
            }

            return false; // BLOCKED - obstacle in lane
        }

        // Blocked = NOT OK
        if (state == LaneStateType.Blocked)
            return false;

        return true;
    }

    /// <summary>
    /// Check if lane is available for obstacle
    /// </summary>
    private bool IsLaneAvailableForObstacle(int laneIndex)
    {
        LaneStateType state = lanes[laneIndex].state;

        // Free = OK
        if (state == LaneStateType.Free)
            return true;

        // Already reserved for obstacle = OK (can stack obstacles with gap)
        if (state == LaneStateType.ReservedForObstacle)
        {
            // Check if there's enough gap between obstacles
            GameObject existingObstacle = lanes[laneIndex].reservedObject;
            if (existingObstacle != null)
            {
                // TODO: Implement gap checking if needed
                return true; // For now, allow stacking
            }
            return true;
        }

        // Reserved for enemy = NOT OK (CRITICAL RULE!)
        if (state == LaneStateType.ReservedForEnemy)
        {
            if (enableDebugLogs)
            {
                Debug.LogWarning($"[LaneReservation] 🚫 Cannot spawn obstacle in lane {laneIndex} - Enemy present!");
            }
            return false; // BLOCKED - enemy in lane
        }

        // Blocked = NOT OK
        if (state == LaneStateType.Blocked)
            return false;

        return true;
    }

    /// <summary>
    /// Update distance-based reservations
    /// Release lanes when objects exit gameplay zone
    /// </summary>
    private void UpdateDistanceBasedReservations()
    {
        List<GameObject> toRemove = new List<GameObject>();

        foreach (var kvp in activeReservations)
        {
            GameObject obj = kvp.Key;
            LaneReservation reservation = kvp.Value;

            // Check if object still exists
            if (obj == null)
            {
                toRemove.Add(obj);
                continue;
            }

            // Check if object has traveled beyond reservation distance
            float currentZ = obj.transform.position.z;
            float traveledDistance = reservation.spawnZ - currentZ; // How far it moved toward player

            if (traveledDistance >= reservation.reservationDistance)
            {
                // Object has exited reservation zone - free the lane
                if (enableDebugLogs)
                {
                    Debug.Log($"[LaneReservation] 🔓 Lane {reservation.laneIndex} AUTO-RELEASED ({reservation.objectType}) - Traveled {traveledDistance:F1}m");
                }

                lanes[reservation.laneIndex].state = LaneStateType.Free;
                lanes[reservation.laneIndex].reservedObject = null;
                toRemove.Add(obj);
            }
        }

        // Cleanup
        foreach (GameObject obj in toRemove)
        {
            activeReservations.Remove(obj);
        }
    }

    /// <summary>
    /// Get available lanes for specific object type
    /// Returns list of lane indices
    /// </summary>
    public List<int> GetAvailableLanes(ObjectType objectType)
    {
        List<int> availableLanes = new List<int>();

        for (int i = 0; i < numberOfLanes; i++)
        {
            bool available = objectType == ObjectType.Enemy
                ? IsLaneAvailableForEnemy(i)
                : IsLaneAvailableForObstacle(i);

            if (available)
            {
                availableLanes.Add(i);
            }
        }

        return availableLanes;
    }

    /// <summary>
    /// Get current state of a lane
    /// </summary>
    public LaneStateType GetLaneState(int laneIndex)
    {
        if (!IsValidLane(laneIndex)) return LaneStateType.Free;
        return lanes[laneIndex].state;
    }

    /// <summary>
    /// Validate lane index
    /// </summary>
    private bool IsValidLane(int laneIndex)
    {
        if (laneIndex < 0 || laneIndex >= numberOfLanes)
        {
            Debug.LogError($"[LaneReservation] Invalid lane index: {laneIndex}");
            return false;
        }
        return true;
    }

    /// <summary>
    /// Debug visualization
    /// </summary>
    void OnDrawGizmos()
    {
        if (!enableDebugVisuals || lanes == null) return;

        // Draw lane states
        for (int i = 0; i < lanes.Length; i++)
        {
            Color laneColor = GetLaneDebugColor(lanes[i].state);
            Gizmos.color = laneColor;

            // Calculate lane X position (assuming -2, 0, 2 for 3 lanes)
            float laneX = (i - 1) * 2f;

            // Draw reservation zone
            Vector3 start = new Vector3(laneX, 0.1f, 30f);
            Vector3 end = new Vector3(laneX, 0.1f, 30f - 15f); // 15m reservation zone
            Gizmos.DrawLine(start, end);

            // Draw lane state indicator
            Vector3 indicatorPos = new Vector3(laneX, 2f, 30f);
            Gizmos.DrawWireSphere(indicatorPos, 0.5f);
        }
    }

    private Color GetLaneDebugColor(LaneStateType state)
    {
        switch (state)
        {
            case LaneStateType.Free: return Color.green;
            case LaneStateType.ReservedForEnemy: return Color.red;
            case LaneStateType.ReservedForObstacle: return Color.yellow;
            case LaneStateType.Blocked: return Color.black;
            default: return Color.white;
        }
    }

    // Reset system (for game restart)
    public void ResetSystem()
    {
        activeReservations.Clear();
        InitializeLanes();

        if (enableDebugLogs)
        {
            Debug.Log("[LaneReservation] System RESET");
        }
    }
}

// ============================================
// DATA STRUCTURES
// ============================================

/// <summary>
/// Lane state types
/// </summary>
public enum LaneStateType
{
    Free,
    ReservedForEnemy,
    ReservedForObstacle,
    Blocked // For special events (future)
}

/// <summary>
/// Object types that can reserve lanes
/// </summary>
public enum ObjectType
{
    Enemy,
    Obstacle,
    PowerUp // Future
}

/// <summary>
/// Reservation mode
/// </summary>
public enum ReservationMode
{
    Time,     // Time-based (simpler, less accurate)
    Distance  // Distance-based (recommended by game designer)
}

/// <summary>
/// Lane state data
/// </summary>
[System.Serializable]
public class LaneState
{
    public int laneIndex;
    public LaneStateType state;
    public GameObject reservedObject; // Reference to object holding reservation
}

/// <summary>
/// Reservation tracking data
/// </summary>
public class LaneReservation
{
    public int laneIndex;
    public ObjectType objectType;
    public float spawnZ; // Z position where object spawned
    public float reservationDistance; // How far it reserves the lane
}
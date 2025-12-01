using UnityEngine;

/// <summary>
/// Single projectile bullet
/// Uses Raycast for collision detection
/// TAG-BASED FILTERING: Only hits enemies, ignores PowerUps and obstacles
/// 
/// UPDATED: Projectile Y position forced to 1 for proper alignment with enemies
/// UPDATED: Lifetime 5s, Distance Z=70 for extended range
/// UPDATED: Trail time configurable in Inspector for easy adjustment
/// </summary>
public class Projectile : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float speed = 30f;

    [Header("Collision")]
    [SerializeField] private float raycastDistance = 2f;
    [SerializeField] private LayerMask hitLayers = 1; // Default layer

    [Header("Lifetime")]
    [SerializeField] private float maxLifetime = 5f;

    [Header("Position")]
    [SerializeField] private float projectileHeight = 1f;  // Force Y position

    [Header("Visual")]
    [SerializeField] private TrailRenderer trail;
    [SerializeField] private float trailTime = 0.25f;  // NEW: Configurable trail duration (half of original)
    [SerializeField] private bool updateTrailOnStart = true;  // NEW: Auto-apply trail time

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = false;
    [SerializeField] private bool drawRaycastGizmo = false;

    // State
    private float lifetimeTimer = 0f;
    private bool isActive = false;
    private bool isPiercing = false;

    void Awake()
    {
        // Ensure hit layers is set
        if (hitLayers.value == 0)
        {
            hitLayers = 1; // Default layer
            Debug.LogWarning("[Projectile] Hit Layers was ZERO! Auto-set to Default layer.");
        }

        // NEW: Apply trail time setting
        if (updateTrailOnStart && trail != null)
        {
            trail.time = trailTime;

            if (enableDebugLogs)
            {
                Debug.Log($"[Projectile] Trail time set to {trailTime}s");
            }
        }
    }

    /// <summary>
    /// Activate projectile at given position
    /// Forces Y to projectileHeight (1) for alignment with enemies at Y=1
    /// </summary>
    public void Activate(Vector3 position)
    {
        // FORCE Y position to match enemy height
        position.y = projectileHeight;  // Always spawn at Y=1

        transform.position = position;
        lifetimeTimer = 0f;
        isActive = true;
        gameObject.SetActive(true);

        if (trail != null)
        {
            trail.Clear();

            // Ensure trail time is correct (in case it was changed)
            if (updateTrailOnStart)
            {
                trail.time = trailTime;
            }
        }

        // Check piercing power-up
        isPiercing = PowerUpManager.Instance != null && PowerUpManager.Instance.IsPiercingActive();

        if (enableDebugLogs)
        {
            Debug.Log($"[Projectile] Activated at {position} (Y forced to {projectileHeight}, Trail: {trailTime}s)");
        }
    }

    public void Deactivate()
    {
        isActive = false;
        gameObject.SetActive(false);

        if (ProjectilePool.Instance != null)
        {
            ProjectilePool.Instance.ReturnToPool(this);
        }
    }

    void Update()
    {
        if (!isActive) return;

        // Move forward
        transform.position += Vector3.forward * speed * Time.deltaTime;

        // Debug ray
        if (drawRaycastGizmo)
        {
            Debug.DrawRay(transform.position, Vector3.forward * raycastDistance, Color.cyan, 0.1f);
        }

        // Raycast for hits
        RaycastHit hit;
        bool didHit = Physics.Raycast(transform.position, Vector3.forward, out hit, raycastDistance, hitLayers);

        if (didHit)
        {
            HandleHit(hit);
        }

        // Lifetime check
        lifetimeTimer += Time.deltaTime;
        if (lifetimeTimer >= maxLifetime)
        {
            Deactivate();
            return;
        }

        // Distance cleanup
        if (transform.position.z > 70f)
        {
            Deactivate();
        }
    }

    /// <summary>
    /// Handle raycast hit with TAG-BASED FILTERING
    /// </summary>
    private void HandleHit(RaycastHit hit)
    {
        GameObject hitObject = hit.collider.gameObject;
        string hitTag = hitObject.tag;

        if (enableDebugLogs)
        {
            Debug.Log($"[Projectile] Raycast hit: {hitObject.name}, Tag: '{hitTag}'");
        }

        // ===== TAG FILTERING =====

        // IGNORE Projectiles (bullets don't hit bullets!)
        if (hitTag == "Projectile")
        {
            return; // Continue flying, don't stop
        }

        // IGNORE PowerUps (they should NOT block bullets!)
        if (hitTag == "PowerUp")
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[Projectile] Ignoring PowerUp: {hitObject.name}");
            }
            return; // Continue flying, don't stop
        }

        // IGNORE Player (bullets don't hit own player!)
        if (hitTag == "Player")
        {
            return; // Continue flying, don't stop
        }

        // IGNORE Untagged and other random objects
        if (hitTag == "Untagged" || hitTag == "DefenseLine")
        {
            return; // Continue flying, don't stop
        }

        // ENEMY HIT
        if (hitTag == "Enemy")
        {
            Enemy enemy = hitObject.GetComponent<Enemy>();

            if (enemy != null)
            {
                enemy.TakeDamage(1);

                if (enableDebugLogs)
                {
                    Debug.Log($"[Projectile] ✅ Hit enemy {hitObject.name}");
                }
            }
            else
            {
                Debug.LogWarning($"[Projectile] Hit {hitObject.name} with tag 'Enemy' but NO Enemy component found!");
            }

            // Destroy bullet (unless piercing)
            if (!isPiercing)
            {
                Deactivate();
            }
            return;
        }

        // OBSTACLE HIT
        if (hitTag == "Obstacle")
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[Projectile] Hit obstacle {hitObject.name} - Destroyed");
            }

            // Obstacles BLOCK bullets (unless piercing)
            if (!isPiercing)
            {
                Deactivate();
            }
            return;
        }

        // UNTAGGED or OTHER
        if (enableDebugLogs)
        {
            Debug.LogWarning($"[Projectile] Hit untagged/unknown object: {hitObject.name} (Tag: '{hitTag}')");
        }
    }

    public void SetPiercing(bool piercing)
    {
        isPiercing = piercing;
    }

    /// <summary>
    /// NEW: Set trail time at runtime
    /// </summary>
    public void SetTrailTime(float time)
    {
        trailTime = time;

        if (trail != null)
        {
            trail.time = trailTime;
        }
    }

    /// <summary>
    /// NEW: Get current trail time
    /// </summary>
    public float GetTrailTime()
    {
        return trailTime;
    }

    void OnDrawGizmos()
    {
        if (!Application.isPlaying || !isActive) return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(transform.position, Vector3.forward * raycastDistance);
    }

#if UNITY_EDITOR
    // NEW: Validate trail time changes in Inspector
    private void OnValidate()
    {
        if (trail != null && updateTrailOnStart)
        {
            trail.time = trailTime;
        }
    }
#endif
}
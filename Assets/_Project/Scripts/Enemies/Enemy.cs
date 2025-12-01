using Dangerenemyshaderconfig;
using System.Collections;
using UnityEngine;

/// <summary>
/// Enemy behavior - HYBRID VERSION (Game Designer Approved)
/// 
/// SAFE ENEMY (Blue):
/// - Optional bonus targets
/// - Move straight, pass through without damage
/// - +10 points if killed (+20 with Overcharge)
/// 
/// DANGER ENEMY (Red):
/// - MUST KILL threat with AGGRESSIVE HOMING ATTACK
/// - Advances to Z=1, then continuously tracks and charges at player
/// - UPDATED: Continuous tracking - cannot be dodged, only destroyed!
/// - Collision → Player loses 1 life
/// - +25 points if killed (+50 with Overcharge)
/// </summary>
public class Enemy : MonoBehaviour
{
    [Header("Enemy Type")]
    [SerializeField] private EnemyType enemyType = EnemyType.Safe;

    [Header("Stats")]
    [SerializeField] private int maxHP = 1;
    [SerializeField] private float moveSpeed = 8f;

    [Header("Homing Attack - Danger Only")]
    [SerializeField] private float attackTriggerZ = 1f;     // Where Danger enemy stops to prepare
    [SerializeField] private float prepareAttackDuration = 0.3f; // Pause duration (reduced)
    [SerializeField] private float chargeSpeed = 25f;       // Attack speed (increased)
    [SerializeField] private float trackingUpdateRate = 0.05f;  // NEW: How often to update direction (20x per second)
    [SerializeField] private float trackingStrength = 0.8f;     // NEW: How aggressively it tracks (0-1)
    [SerializeField] private Color chargingColor = new Color(1f, 0.8f, 0f); // Orange

    [Header("Debug")]
    [SerializeField] private bool enableDebugLogs = false;
    [SerializeField] private bool showTrackingGizmo = false;

    // State
    private int currentHP;
    private bool isDead = false;
    private bool hasCollidedWithPlayer = false;
    private Renderer rend;
    private GameObject player;

    // Homing attack state (Danger only)
    private enum AttackState { Advancing, Preparing, Charging }
    private AttackState attackState = AttackState.Advancing;
    private Vector3 chargeDirection;
    private bool hasChargedAtPlayer = false;
    private float trackingTimer = 0f;

    void Awake()
    {
        rend = GetComponent<Renderer>();
    }

    void Start()
    {
        Initialize();
        FindPlayer();
    }

    /// <summary>
    /// Initialize enemy with type and stats
    /// </summary>
    private void Initialize()
    {
        currentHP = maxHP;
        isDead = false;
        hasCollidedWithPlayer = false;
        hasChargedAtPlayer = false;
        attackState = AttackState.Advancing;

        // NOTE: Base visual colors handled by SafeEnemyShaderConfig / DangerEnemyShaderConfig
        // This script only changes color to orange warning before charge

        if (enableDebugLogs)
        {
            Debug.Log($"[Enemy] {enemyType} initialized - HP: {currentHP}, Speed: {moveSpeed}");
        }
    }

    /// <summary>
    /// Find player reference
    /// </summary>
    private void FindPlayer()
    {
        player = GameObject.FindGameObjectWithTag("Player");
        if (player == null && enableDebugLogs)
        {
            Debug.LogWarning("[Enemy] Player not found!");
        }
    }

    /// <summary>
    /// Set enemy stats from spawner
    /// </summary>
    public void SetStats(EnemyType type, int hp, float speed)
    {
        enemyType = type;
        maxHP = hp;
        currentHP = hp;
        moveSpeed = speed;

        // NOTE: Visual colors handled by shader config components

        if (enableDebugLogs)
        {
            Debug.Log($"[Enemy] {enemyType} stats set - HP: {currentHP}/{maxHP}, Speed: {moveSpeed}");
        }
    }

    void Update()
    {
        if (isDead) return;

        // Different behavior based on enemy type
        if (enemyType == EnemyType.Safe)
        {
            UpdateSafeBehavior();
        }
        else // Danger
        {
            UpdateDangerBehavior();
        }
    }

    /// <summary>
    /// Safe enemy: Move straight, pass through
    /// </summary>
    private void UpdateSafeBehavior()
    {
        // Move forward
        transform.position += Vector3.back * moveSpeed * Time.deltaTime;

        // Cleanup if passed player
        if (transform.position.z < -20f)
        {
            if (enableDebugLogs)
            {
                Debug.Log($"[Enemy] Safe enemy passed (no damage) at Z={transform.position.z:F1}");
            }

            // Release lane reservation
            if (LaneReservationSystem.Instance != null)
            {
                LaneReservationSystem.Instance.ReleaseLane(gameObject);
            }

            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Danger enemy: Aggressive homing attack behavior with continuous tracking
    /// </summary>
    private void UpdateDangerBehavior()
    {
        switch (attackState)
        {
            case AttackState.Advancing:
                UpdateAdvancing();
                break;
            case AttackState.Preparing:
                // Paused - coroutine handles this
                break;
            case AttackState.Charging:
                UpdateChargingWithTracking();  // NEW: Continuous tracking!
                break;
        }
    }

    /// <summary>
    /// Advancing phase: Move toward attack trigger point
    /// </summary>
    private void UpdateAdvancing()
    {
        transform.position += Vector3.back * moveSpeed * Time.deltaTime;

        // Check if reached attack trigger
        if (transform.position.z <= attackTriggerZ && !hasChargedAtPlayer)
        {
            PrepareAttack();
        }

        // Cleanup if somehow passed without attacking
        if (transform.position.z < -20f)
        {
            if (enableDebugLogs)
            {
                Debug.LogWarning($"[Enemy] Danger enemy passed without attacking at Z={transform.position.z:F1}");
            }

            // Release lane reservation
            if (LaneReservationSystem.Instance != null)
            {
                LaneReservationSystem.Instance.ReleaseLane(gameObject);
            }

            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Prepare to attack: Stop and aim at player
    /// </summary>
    private void PrepareAttack()
    {
        attackState = AttackState.Preparing;
        hasChargedAtPlayer = true;

        // ⚠️ Change to ORANGE warning color before charging
        if (rend != null && rend.material != null)
        {
            rend.material.color = chargingColor; // Orange warning
        }

        // Calculate initial charge direction toward player
        UpdateChargeDirection();

        if (enableDebugLogs)
        {
            Debug.Log($"[Enemy] Danger preparing AGGRESSIVE TRACKING attack at Z={transform.position.z:F1}");
        }

        // Wait, then charge
        StartCoroutine(DelayedCharge());
    }

    /// <summary>
    /// Wait before charging
    /// </summary>
    private IEnumerator DelayedCharge()
    {
        yield return new WaitForSeconds(prepareAttackDuration);

        if (!isDead)
        {
            attackState = AttackState.Charging;

            if (enableDebugLogs)
            {
                Debug.Log($"[Enemy] Danger CHARGING with CONTINUOUS TRACKING!");
            }
        }
    }

    /// <summary>
    /// NEW: Charging phase with continuous tracking
    /// Enemy constantly updates direction to follow player - CANNOT BE DODGED!
    /// </summary>
    private void UpdateChargingWithTracking()
    {
        // Update tracking direction regularly
        trackingTimer += Time.deltaTime;
        if (trackingTimer >= trackingUpdateRate)
        {
            trackingTimer = 0f;
            UpdateChargeDirection();
        }

        // Move toward player with updated direction
        transform.position += chargeDirection * chargeSpeed * Time.deltaTime;

        // Optional: Rotate to face direction (visual feedback)
        if (chargeDirection != Vector3.zero)
        {
            Quaternion targetRotation = Quaternion.LookRotation(chargeDirection);
            transform.rotation = Quaternion.Lerp(transform.rotation, targetRotation, trackingStrength);
        }

        // Cleanup if somehow missed player (safety check - should rarely happen now)
        if (transform.position.z < -20f || transform.position.magnitude > 50f)
        {
            if (enableDebugLogs)
            {
                Debug.LogWarning($"[Enemy] Danger exceeded bounds despite tracking - cleaning up");
            }

            // Release lane reservation
            if (LaneReservationSystem.Instance != null)
            {
                LaneReservationSystem.Instance.ReleaseLane(gameObject);
            }

            Destroy(gameObject);
        }
    }

    /// <summary>
    /// NEW: Update charge direction to always point at player
    /// </summary>
    private void UpdateChargeDirection()
    {
        if (player != null)
        {
            // Calculate direction from enemy to player
            Vector3 directionToPlayer = (player.transform.position - transform.position).normalized;

            // Blend with current direction for smooth tracking
            if (chargeDirection == Vector3.zero)
            {
                // First time - use full direction
                chargeDirection = directionToPlayer;
            }
            else
            {
                // Blend for smooth tracking
                chargeDirection = Vector3.Lerp(chargeDirection, directionToPlayer, trackingStrength).normalized;
            }

            if (enableDebugLogs && Random.value < 0.05f) // 5% log chance
            {
                Debug.Log($"[Enemy] Tracking player at X={player.transform.position.x:F1}, Direction updated");
            }
        }
        else
        {
            // Fallback if player lost
            chargeDirection = Vector3.back;
        }
    }

    /// <summary>
    /// Take damage from projectile
    /// </summary>
    public void TakeDamage(int damage)
    {
        if (isDead) return;

        currentHP -= damage;

        // Play hit sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEnemyHit();
        }

        // OPTIONAL: Trigger shader flash effect (if DangerEnemyShaderConfig present)
        if (enemyType == EnemyType.Danger)
        {
            TriggerHitFlash();
        }

        if (enableDebugLogs)
        {
            Debug.Log($"[Enemy] {enemyType} took {damage} damage. HP: {currentHP}/{maxHP}");
        }

        if (currentHP <= 0)
        {
            Die();
        }
    }

    /// <summary>
    /// Trigger visual flash on hit (uses DangerEnemyShaderConfig if present)
    /// </summary>
    private void TriggerHitFlash()
    {
        // Try to get DangerEnemyShaderConfig component
        var shaderConfig = GetComponent<DangerEnemyShaderConfig>();
        if (shaderConfig != null)
        {
            shaderConfig.IntensifyGlow(0.2f);
        }
    }

    /// <summary>
    /// Enemy killed by player
    /// </summary>
    private void Die()
    {
        if (isDead) return;
        isDead = true;

        // Award points based on type
        int points = CalculatePoints();

        if (GameManagerTest.Instance != null)
        {
            GameManagerTest.Instance.AddScore(points);
        }

        // Play death sound based on type
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayEnemyDeath(enemyType);
        }

        if (enableDebugLogs)
        {
            Debug.Log($"[Enemy] {enemyType} killed - Awarded {points} points");
        }

        // Visual feedback
        SpawnDeathEffect();

        // Release lane reservation
        if (LaneReservationSystem.Instance != null)
        {
            LaneReservationSystem.Instance.ReleaseLane(gameObject);
        }

        Destroy(gameObject);
    }

    /// <summary>
    /// Calculate points based on enemy type and power-ups
    /// </summary>
    private int CalculatePoints()
    {
        int basePoints = 0;

        // Base points by type
        if (enemyType == EnemyType.Safe)
        {
            basePoints = 10;
        }
        else // Danger
        {
            basePoints = 25;
        }

        // Check for Overcharge multiplier
        if (PowerUpManager.Instance != null && PowerUpManager.Instance.IsOverchargeActive())
        {
            basePoints *= 2; // Double points with Overcharge
        }

        return basePoints;
    }

    /// <summary>
    /// Player collision (Danger homing attack or Overcharge)
    /// </summary>
    void OnTriggerEnter(Collider other)
    {
        if (isDead || hasCollidedWithPlayer) return;

        // Ignore unwanted collisions silently
        string tag = other.gameObject.tag;
        if (tag == "PowerUp" || tag == "Projectile" || tag == "Enemy" ||
            tag == "Obstacle" || tag == "DefenseLine" || tag == "Untagged")
        {
            return;
        }

        // Player collision
        if (other.CompareTag("Player"))
        {
            hasCollidedWithPlayer = true;

            // Check for Overcharge
            if (PowerUpManager.Instance != null && PowerUpManager.Instance.IsOverchargeActive())
            {
                DestroyedByOvercharge();
            }
            else
            {
                // Normal collision - deal damage
                CollidedWithPlayer();
            }
        }
    }

    /// <summary>
    /// Enemy collided with player (Danger homing attack)
    /// </summary>
    private void CollidedWithPlayer()
    {
        if (isDead) return;
        isDead = true;

        // Deal damage to player
        if (GameManagerTest.Instance != null)
        {
            GameManagerTest.Instance.LoseLife();
        }

        if (enableDebugLogs)
        {
            Debug.Log($"[Enemy] 💥 {enemyType} COLLIDED WITH PLAYER! Damage dealt at Z={transform.position.z:F1}");
        }

        // Visual feedback
        SpawnDamageEffect();

        // Release lane reservation
        if (LaneReservationSystem.Instance != null)
        {
            LaneReservationSystem.Instance.ReleaseLane(gameObject);
        }

        Destroy(gameObject);
    }

    /// <summary>
    /// Enemy destroyed by Overcharge
    /// </summary>
    private void DestroyedByOvercharge()
    {
        if (isDead) return;
        isDead = true;

        // Award double points
        int points = CalculatePoints(); // Already includes Overcharge multiplier

        if (GameManagerTest.Instance != null)
        {
            GameManagerTest.Instance.AddScore(points);
        }

        if (enableDebugLogs)
        {
            Debug.Log($"[Enemy] {enemyType} destroyed by OVERCHARGE - Awarded {points} points");
        }

        // Enhanced visual feedback
        SpawnOverchargeEffect();

        // Release lane reservation
        if (LaneReservationSystem.Instance != null)
        {
            LaneReservationSystem.Instance.ReleaseLane(gameObject);
        }

        Destroy(gameObject);
    }

    /// <summary>
    /// Spawn death particle effect
    /// </summary>
    private void SpawnDeathEffect()
    {
        if (ParticleManager.Instance != null)
        {
            ParticleManager.Instance.SpawnHitExplosion(transform.position);
        }
    }

    /// <summary>
    /// Spawn damage effect (when enemy hits player)
    /// </summary>
    private void SpawnDamageEffect()
    {
        if (ParticleManager.Instance != null)
        {
            // Triple burst for emphasis
            for (int i = 0; i < 3; i++)
            {
                ParticleManager.Instance.SpawnHitExplosion(
                    transform.position + Random.insideUnitSphere * 0.3f
                );
            }
        }

        // Camera shake
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.4f, 0.6f);
        }

        // Screen flash
        if (ScreenFlash.Instance != null)
        {
            ScreenFlash.Instance.Flash(Color.red, 0.3f);
        }
    }

    /// <summary>
    /// Spawn Overcharge destruction effect
    /// </summary>
    private void SpawnOverchargeEffect()
    {
        if (ParticleManager.Instance != null)
        {
            // Quadruple burst for emphasis
            for (int i = 0; i < 4; i++)
            {
                ParticleManager.Instance.SpawnHitExplosion(
                    transform.position + Random.insideUnitSphere * 0.5f
                );
            }
        }

        // Camera shake
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.25f, 0.35f);
        }

        // Yellow flash
        if (ScreenFlash.Instance != null)
        {
            ScreenFlash.Instance.Flash(Color.yellow, 0.15f);
        }
    }

    // Getters
    public EnemyType GetEnemyType() => enemyType;
    public int GetCurrentHP() => currentHP;
    public int GetMaxHP() => maxHP;
    public bool IsDead() => isDead;

    // NEW: Debug visualization
    void OnDrawGizmos()
    {
        if (!Application.isPlaying || !showTrackingGizmo) return;
        if (enemyType != EnemyType.Danger || attackState != AttackState.Charging) return;

        // Draw direction line
        Gizmos.color = Color.red;
        Gizmos.DrawRay(transform.position, chargeDirection * 5f);

        // Draw line to player
        if (player != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, player.transform.position);
        }
    }
}
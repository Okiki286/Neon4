using UnityEngine;
using System.Collections;

/// <summary>
/// Player shooting system
/// Auto-fire with adjustable fire rate
/// Attach to Player GameObject
/// UPDATED: Integrated with AudioManager for shot sounds
/// UPDATED: Fire rate easily adjustable with Inspector slider
/// </summary>
public class PlayerShooting : MonoBehaviour
{
    [Header("Fire Rate")]
    [Tooltip("Time between shots. Lower = Faster shooting")]
    [Range(0.1f, 2f)]  // Slider from 0.1s (very fast) to 2s (very slow)
    [SerializeField] private float fireRate = 0.8f;  // Increased from 0.5s (was too fast)

    [Header("Spawn Position")]
    [SerializeField] private Transform firePoint; // Where bullets spawn
    [SerializeField] private float firePointOffset = 1f; // Z offset from player

    [Header("Debug Info")]
    [SerializeField] private bool showFireRateInfo = true;  // Show shots per second in Inspector

    // State
    private bool isShooting = false;
    private float fireTimer = 0f;

    void Start()
    {
        // Create fire point if not assigned
        if (firePoint == null)
        {
            GameObject firePointObj = new GameObject("FirePoint");
            firePoint = firePointObj.transform;
            firePoint.SetParent(transform);
            firePoint.localPosition = new Vector3(0, 0.5f, firePointOffset);
        }

        // Start auto-fire
        // REMOVED auto-start - GameManager will call StartShooting() for centralized control

        if (showFireRateInfo)
        {
            float shotsPerSecond = 1f / fireRate;
            Debug.Log($"[PlayerShooting] Auto-fire initialized - Fire Rate: {fireRate}s ({shotsPerSecond:F1} shots/sec)");
        }

        Debug.Log("[PlayerShooting] Ready - Waiting for GameManager to start shooting");
    }

    void Update()
    {
        if (!isShooting) return;

        // Auto-fire timer
        fireTimer += Time.deltaTime;

        if (fireTimer >= fireRate)
        {
            fireTimer = 0f;
            Fire();
        }
    }

    /// <summary>
    /// Start auto-firing
    /// </summary>
    public void StartShooting()
    {
        isShooting = true;
        fireTimer = 0f; // Immediate first shot

        if (showFireRateInfo)
        {
            Debug.Log($"[PlayerShooting] Started shooting at {1f / fireRate:F1} shots/sec");
        }
    }

    /// <summary>
    /// Stop auto-firing
    /// </summary>
    public void StopShooting()
    {
        isShooting = false;
    }

    /// <summary>
    /// Fire a single projectile
    /// </summary>
    private void Fire()
    {
        // Get projectile from pool
        if (ProjectilePool.Instance == null)
        {
            Debug.LogError("[PlayerShooting] ProjectilePool not found!");
            return;
        }

        Projectile projectile = ProjectilePool.Instance.GetProjectile();
        if (projectile == null)
        {
            Debug.LogWarning("[PlayerShooting] Failed to get projectile from pool!");
            return;
        }

        // Activate at fire point
        Vector3 spawnPosition = firePoint.position;
        projectile.Activate(spawnPosition);

        // Audio feedback
        PlayShootSound();

        // Debug log occasionally
        if (showFireRateInfo && Random.value < 0.05f) // 5% chance
        {
            Debug.Log($"[PlayerShooting] Fired! Pool: {ProjectilePool.Instance.GetActiveCount()}/{ProjectilePool.Instance.GetTotalCount()} active");
        }
    }

    /// <summary>
    /// Play shoot sound effect
    /// Uses AudioManager.PlayShot() with pitch variation
    /// </summary>
    private void PlayShootSound()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayShot();
        }
    }

    /// <summary>
    /// Set custom fire rate (for power-ups or testing)
    /// </summary>
    public void SetFireRate(float newRate)
    {
        fireRate = Mathf.Clamp(newRate, 0.1f, 2f);

        if (showFireRateInfo)
        {
            Debug.Log($"[PlayerShooting] Fire rate changed to {fireRate}s ({1f / fireRate:F1} shots/sec)");
        }
    }

    /// <summary>
    /// Get current fire rate
    /// </summary>
    public float GetFireRate()
    {
        return fireRate;
    }

    /// <summary>
    /// Get shots per second
    /// </summary>
    public float GetShotsPerSecond()
    {
        return 1f / fireRate;
    }

    /// <summary>
    /// Check if currently shooting
    /// </summary>
    public bool IsShooting()
    {
        return isShooting;
    }

    void OnDrawGizmos()
    {
        // Draw fire point in editor
        if (firePoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(firePoint.position, 0.2f);
            Gizmos.DrawRay(firePoint.position, Vector3.forward * 2f);
        }
    }

#if UNITY_EDITOR
    // Show fire rate info in Inspector (custom display)
    private void OnValidate()
    {
        // Clamp fire rate to valid range
        fireRate = Mathf.Clamp(fireRate, 0.1f, 2f);
    }
#endif
}
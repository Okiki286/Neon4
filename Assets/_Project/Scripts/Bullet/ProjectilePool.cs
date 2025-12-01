using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Object pool for projectiles
/// Pool size: 20 (as per Master Document)
/// Singleton pattern for easy access
/// </summary>
public class ProjectilePool : MonoBehaviour
{
    public static ProjectilePool Instance { get; private set; }

    [Header("Pool Settings")]
    [SerializeField] private GameObject projectilePrefab;
    [SerializeField] private int poolSize = 20; // Master Document specification

    [Header("Container")]
    [SerializeField] private Transform poolContainer;

    // Pool
    private Queue<Projectile> availableProjectiles = new Queue<Projectile>();
    private List<Projectile> allProjectiles = new List<Projectile>();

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

        // Create container if not assigned
        if (poolContainer == null)
        {
            GameObject container = new GameObject("ProjectilePool_Container");
            poolContainer = container.transform;
            poolContainer.SetParent(transform);
        }

        InitializePool();
    }

    /// <summary>
    /// Pre-instantiate all projectiles
    /// </summary>
    private void InitializePool()
    {
        if (projectilePrefab == null)
        {
            Debug.LogError("[ProjectilePool] No projectile prefab assigned!");
            return;
        }

        for (int i = 0; i < poolSize; i++)
        {
            CreateProjectile();
        }

        Debug.Log($"[ProjectilePool] Initialized with {poolSize} projectiles");
    }

    /// <summary>
    /// Create a single projectile and add to pool
    /// </summary>
    private void CreateProjectile()
    {
        GameObject obj = Instantiate(projectilePrefab, poolContainer);
        obj.name = $"Projectile_{allProjectiles.Count}";

        Projectile projectile = obj.GetComponent<Projectile>();
        if (projectile == null)
        {
            Debug.LogError("[ProjectilePool] Projectile prefab missing Projectile component!");
            Destroy(obj);
            return;
        }

        projectile.gameObject.SetActive(false);
        allProjectiles.Add(projectile);
        availableProjectiles.Enqueue(projectile);
    }

    /// <summary>
    /// Get a projectile from pool
    /// </summary>
    public Projectile GetProjectile()
    {
        // If pool empty, create new one (expand dynamically)
        if (availableProjectiles.Count == 0)
        {
            Debug.LogWarning("[ProjectilePool] Pool exhausted! Creating additional projectile.");
            CreateProjectile();
        }

        Projectile projectile = availableProjectiles.Dequeue();
        return projectile;
    }

    /// <summary>
    /// Return projectile to pool
    /// </summary>
    public void ReturnToPool(Projectile projectile)
    {
        if (projectile == null) return;

        projectile.gameObject.SetActive(false);
        projectile.transform.SetParent(poolContainer);

        availableProjectiles.Enqueue(projectile);
    }

    /// <summary>
    /// Get pool statistics
    /// </summary>
    public int GetAvailableCount()
    {
        return availableProjectiles.Count;
    }

    public int GetTotalCount()
    {
        return allProjectiles.Count;
    }

    public int GetActiveCount()
    {
        return allProjectiles.Count - availableProjectiles.Count;
    }

    /// <summary>
    /// Clear all active projectiles (for game over or restart)
    /// </summary>
    public void ClearAllActiveProjectiles()
    {
        foreach (Projectile projectile in allProjectiles)
        {
            if (projectile.gameObject.activeSelf)
            {
                projectile.Deactivate();
            }
        }

        Debug.Log("[ProjectilePool] Cleared all active projectiles");
    }

    void OnDestroy()
    {
        // Cleanup
        foreach (Projectile projectile in allProjectiles)
        {
            if (projectile != null)
            {
                Destroy(projectile.gameObject);
            }
        }

        allProjectiles.Clear();
        availableProjectiles.Clear();
    }
}
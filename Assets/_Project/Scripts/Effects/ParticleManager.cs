using UnityEngine;

/// <summary>
/// Simple particle effect spawner
/// </summary>
public class ParticleManager : MonoBehaviour
{
    public static ParticleManager Instance { get; private set; }

    [Header("Prefabs")]
    [SerializeField] private GameObject hitExplosionPrefab;

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Spawn hit explosion effect at position
    /// </summary>
    public void SpawnHitExplosion(Vector3 position)
    {
        if (hitExplosionPrefab != null)
        {
            GameObject explosion = Instantiate(hitExplosionPrefab, position, Quaternion.identity);

            // Auto-destroy after particle lifetime
            ParticleSystem ps = explosion.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                Destroy(explosion, ps.main.duration + ps.main.startLifetime.constantMax);
            }
            else
            {
                Destroy(explosion, 2f); // Fallback
            }
        }
    }
}
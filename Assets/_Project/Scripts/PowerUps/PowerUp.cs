using UnityEngine;

/// <summary>
/// Base power-up class for collectibles
/// Spawns, moves toward player, and triggers effects on collection
/// UPDATED: Auto-destroys particle effects after collection
/// </summary>
public class PowerUp : MonoBehaviour
{
    [Header("Power-Up Type")]
    public PowerUpType powerUpType;

    [Header("Movement")]
    [SerializeField] private float moveSpeed = 10f;
    [SerializeField] private float rotationSpeed = 100f;

    [Header("Effects")]
    [SerializeField] private GameObject collectParticles;

    private bool isCollected = false;

    void Update()
    {
        // Move toward player (like obstacles)
        transform.position += Vector3.back * moveSpeed * Time.deltaTime;

        // Rotate for visual appeal
        transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime);

        // Cleanup if passed player
        if (transform.position.z < -20f)
        {
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (isCollected) return;

        if (other.CompareTag("Player"))
        {
            isCollected = true;

            // Trigger power-up effect
            CollectPowerUp();

            // Destroy power-up
            Destroy(gameObject);
        }
    }

    private void CollectPowerUp()
    {
        // Notify PowerUpManager
        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.ActivatePowerUp(powerUpType);
        }

        Debug.Log($"[PowerUp] Collected {powerUpType}!");

        // Visual/Audio feedback
        if (collectParticles != null)
        {
            GameObject particles = Instantiate(collectParticles, transform.position, Quaternion.identity);

            // AUTO-DESTROY particles after lifetime
            ParticleSystem ps = particles.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                // Calculate total lifetime: duration + max particle lifetime
                float lifetime = ps.main.duration + ps.main.startLifetime.constantMax;
                Destroy(particles, lifetime);

                Debug.Log($"[PowerUp] Particles will auto-destroy after {lifetime:F2}s");
            }
            else
            {
                // Fallback: destroy after 2 seconds if no ParticleSystem found
                Destroy(particles, 2f);
                Debug.LogWarning("[PowerUp] No ParticleSystem found on collectParticles, using 2s fallback");
            }
        }

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayScore(); // Using score sound for now
        }
    }

    /// <summary>
    /// Set power-up speed (called by spawner)
    /// </summary>
    public void SetSpeed(float speed)
    {
        moveSpeed = speed;
    }
}

/// <summary>
/// Types of power-ups available
/// Launch: Shield, Overcharge, TimeWarp
/// Post-launch: ScoreMultiplier, Magnet, Shockwave
/// </summary>
public enum PowerUpType
{
    ShieldCore,      // Launch - 35% spawn
    Overcharge,      // Launch - 25% spawn  
    TimeWarp,        // Launch - 20% spawn
    ScoreMultiplier, // Post-launch - 15% spawn
    Magnet,          // Post-launch - 5% spawn
    Shockwave        // Post-launch - 5% spawn
}
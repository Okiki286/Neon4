using UnityEngine;

/// <summary>
/// Obstacle that moves toward player (System B)
/// NOW WITH OVERCHARGE SUPPORT: Destroyed on contact if Overcharge is active!
/// ENHANCED VFX for Overcharge destruction
/// </summary>
public class Obstacle : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float baseSpeed = 10f;
    [SerializeField] private float currentSpeed = 10f; // Default value, will be overridden by spawner

    [Header("Visual")]
    [SerializeField] private Renderer obstacleRenderer;

    private bool isActive = false;

    void Awake()
    {
        // Initialize currentSpeed with baseSpeed if spawner hasn't set it yet
        // Awake runs before Start, so spawner can override this
        if (currentSpeed == 0)
        {
            currentSpeed = baseSpeed;
        }

        // Get renderer if not assigned
        if (obstacleRenderer == null)
        {
            obstacleRenderer = GetComponentInChildren<Renderer>();
        }
    }

    void Start()
    {
        isActive = true;
        Debug.Log("[Obstacle] Started at Z=" + transform.position.z + " with speed " + currentSpeed);
    }

    /// <summary>
    /// Set obstacle speed (called by spawner IMMEDIATELY after Instantiate)
    /// </summary>
    public void SetSpeed(float speed)
    {
        currentSpeed = speed;
        Debug.Log("[Obstacle] " + gameObject.name + " speed SET to " + speed);
    }

    void Update()
    {
        if (!isActive) return;

        // Move toward player (negative Z direction)
        transform.position += Vector3.back * currentSpeed * Time.deltaTime;

        // Cleanup if passed player
        if (transform.position.z < -20f)
        {
            Debug.Log("[Obstacle] Passed cleanup - destroying");
            Destroy(gameObject);
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            // CHECK: Is Overcharge active?
            if (PowerUpManager.Instance != null && PowerUpManager.Instance.IsOverchargeActive())
            {
                // OVERCHARGE MODE: Player destroys obstacle!
                DestroyedByOvercharge();
                return; // Exit early - no damage!
            }

            // NORMAL HIT: Player takes damage
            HitPlayer();
        }
    }

    /// <summary>
    /// Obstacle destroyed by Overcharge power-up
    /// SPECTACULAR VFX!
    /// </summary>
    private void DestroyedByOvercharge()
    {
        Debug.Log("⚡⚡⚡ [Obstacle] DESTROYED BY OVERCHARGE!");

        // === SPECTACULAR OVERCHARGE VFX ===

        // 1. QUADRUPLE particle explosions (yellow/orange)
        if (ParticleManager.Instance != null)
        {
            ParticleManager.Instance.SpawnHitExplosion(transform.position);
            ParticleManager.Instance.SpawnHitExplosion(transform.position + Vector3.up * 0.5f);
            ParticleManager.Instance.SpawnHitExplosion(transform.position + Vector3.right * 0.4f);
            ParticleManager.Instance.SpawnHitExplosion(transform.position + Vector3.left * 0.4f);
        }

        // 2. Medium camera shake (satisfying but not jarring)
        if (CameraShake.Instance != null)
        {
            CameraShake.Instance.Shake(0.25f, 0.35f);
        }

        // 3. YELLOW screen flash (overcharge color)
        if (ScreenFlash.Instance != null)
        {
            Color overchargeFlash = new Color(1f, 0.9f, 0f, 0.3f); // Bright yellow
            ScreenFlash.Instance.Flash(overchargeFlash, 0.2f);
        }

        // 4. Hit sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayHit();
        }

        // 5. Award BONUS points for overcharge destruction
        if (GameManagerTest.Instance != null)
        {
            GameManagerTest.Instance.ObstacleDodged(); // +50 points
            Debug.Log("[Obstacle] 💰 Player earned 50 points (Overcharge destruction)!");
        }

        // 6. Bright yellow flash on obstacle before destroying
        if (obstacleRenderer != null)
        {
            Material mat = obstacleRenderer.material;
            mat.color = Color.yellow * 4f; // Super bright yellow

            if (mat.HasProperty("_EmissionColor"))
            {
                mat.SetColor("_EmissionColor", Color.yellow * 20f); // ULTRA bright
            }
        }

        // 7. Destroy immediately
        isActive = false;
        Destroy(gameObject, 0.05f); // Tiny delay to see flash
    }

    /// <summary>
    /// Normal collision - player takes damage
    /// </summary>
    private void HitPlayer()
    {
        Debug.Log("💥 [Obstacle] HIT PLAYER!");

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

        // Tell GameManager to lose life (GameManager will check Shield)
        if (GameManagerTest.Instance != null)
        {
            GameManagerTest.Instance.LoseLife();
            Debug.Log("[Obstacle] Called GameManager.LoseLife()");
        }
        else
        {
            Debug.LogError("[Obstacle] GameManager.Instance is NULL!");
        }

        // Destroy this obstacle
        isActive = false;
        Destroy(gameObject);
    }
}
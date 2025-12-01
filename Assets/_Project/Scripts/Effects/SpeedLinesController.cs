using UnityEngine;

/// <summary>
/// Controls speed lines particle emission based on player speed
/// Makes speed lines increase with game difficulty
/// </summary>
[RequireComponent(typeof(ParticleSystem))]
public class SpeedLinesController : MonoBehaviour
{
    [Header("Emission Settings")]
    [SerializeField] private float minEmissionRate = 10f;  // Slow speed
    [SerializeField] private float maxEmissionRate = 50f;  // Fast speed

    [Header("Speed Range")]
    [SerializeField] private float minPlayerSpeed = 10f;   // Starting speed
    [SerializeField] private float maxPlayerSpeed = 20f;   // Max speed

    [Header("References")]
    [SerializeField] private PlayerController playerController;

    private ParticleSystem particles;
    private ParticleSystem.EmissionModule emission;

    void Start()
    {
        // Get particle system
        particles = GetComponent<ParticleSystem>();
        emission = particles.emission;

        // Find player controller if not assigned
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
        }

        Debug.Log("[SpeedLines] Initialized");
    }

    void Update()
    {
        if (playerController == null) return;

        // Get current player speed
        float currentSpeed = playerController.GetCurrentSpeed();

        // Map speed to emission rate
        // Speed 10-20 → Emission 10-50
        float normalizedSpeed = Mathf.InverseLerp(minPlayerSpeed, maxPlayerSpeed, currentSpeed);
        float targetEmissionRate = Mathf.Lerp(minEmissionRate, maxEmissionRate, normalizedSpeed);

        // Apply emission rate
        emission.rateOverTime = targetEmissionRate;
    }

    /// <summary>
    /// Set custom emission range
    /// </summary>
    public void SetEmissionRange(float min, float max)
    {
        minEmissionRate = min;
        maxEmissionRate = max;
    }
}
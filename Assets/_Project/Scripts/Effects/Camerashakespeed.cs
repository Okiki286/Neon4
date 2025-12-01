using UnityEngine;

/// <summary>
/// Continuous subtle camera shake that increases with player speed
/// Creates tension and sense of velocity
/// </summary>
public class CameraShakeSpeed : MonoBehaviour
{
    [Header("Shake Settings")]
    [SerializeField] private float minShakeMagnitude = 0.02f;  // Slow speed shake
    [SerializeField] private float maxShakeMagnitude = 0.1f;   // Fast speed shake
    [SerializeField] private float shakeFrequency = 10f;       // How fast it shakes

    [Header("Speed Range")]
    [SerializeField] private float minPlayerSpeed = 10f;
    [SerializeField] private float maxPlayerSpeed = 20f;

    [Header("References")]
    [SerializeField] private PlayerController playerController;

    private Vector3 originalPosition;
    private float shakeTimer = 0f;

    void Start()
    {
        // Save original camera position
        originalPosition = transform.localPosition;

        // Find player controller if not assigned
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
        }

        Debug.Log("[CameraShakeSpeed] Initialized");
    }

    void Update()
    {
        if (playerController == null) return;

        // Get current speed
        float currentSpeed = playerController.GetCurrentSpeed();

        // Map speed to shake magnitude
        float normalizedSpeed = Mathf.InverseLerp(minPlayerSpeed, maxPlayerSpeed, currentSpeed);
        float currentMagnitude = Mathf.Lerp(minShakeMagnitude, maxShakeMagnitude, normalizedSpeed);

        // Generate shake using Perlin noise for smooth random movement
        shakeTimer += Time.deltaTime * shakeFrequency;

        float shakeX = (Mathf.PerlinNoise(shakeTimer, 0f) - 0.5f) * 2f * currentMagnitude;
        float shakeY = (Mathf.PerlinNoise(0f, shakeTimer) - 0.5f) * 2f * currentMagnitude;

        // Apply shake to camera position
        transform.localPosition = originalPosition + new Vector3(shakeX, shakeY, 0f);
    }

    void OnDisable()
    {
        // Reset camera position when disabled
        transform.localPosition = originalPosition;
    }

    /// <summary>
    /// Set shake magnitude range
    /// </summary>
    public void SetShakeRange(float min, float max)
    {
        minShakeMagnitude = min;
        maxShakeMagnitude = max;
    }
}
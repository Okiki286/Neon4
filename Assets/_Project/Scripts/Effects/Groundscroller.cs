using UnityEngine;

/// <summary>
/// Scrolls the ground texture to create illusion of forward movement
/// Attach to the Ground plane in the scene
/// </summary>
[RequireComponent(typeof(Renderer))]
public class GroundScroller : MonoBehaviour
{
    [Header("Scroll Settings")]
    [SerializeField] private float scrollSpeed = 5f;
    [SerializeField] private bool usePlayerSpeed = true;
    [SerializeField][Range(0.01f, 0.5f)] private float speedMultiplier = 0.2f; // Scale down player speed

    [Header("References")]
    [SerializeField] private PlayerController playerController;

    private Material groundMaterial;
    private Vector2 offset;

    void Start()
    {
        // Get the material
        Renderer renderer = GetComponent<Renderer>();
        groundMaterial = renderer.material;

        // If player controller not assigned, find it
        if (playerController == null)
        {
            playerController = FindFirstObjectByType<PlayerController>();
        }

        Debug.Log("[GroundScroller] Initialized");
    }

    void Update()
    {
        // Calculate scroll speed
        float currentSpeed = scrollSpeed;

        if (usePlayerSpeed && playerController != null)
        {
            // Use actual game speed BUT scaled down with multiplier
            // Player speed: 10-20, multiplier: 0.2 = scroll: 2-4 (comfortable!)
            currentSpeed = playerController.GetCurrentSpeed() * speedMultiplier;
        }

        // Scroll the texture by moving UV offset
        // NEGATIVE to scroll away from player (forward movement illusion)
        offset.y -= currentSpeed * Time.deltaTime * 0.05f;

        // Apply to material
        if (groundMaterial != null)
        {
            groundMaterial.mainTextureOffset = offset;
        }
    }

    void OnDestroy()
    {
        // Clean up material instance to prevent memory leak
        if (groundMaterial != null)
        {
            Destroy(groundMaterial);
        }
    }

    /// <summary>
    /// Set scroll speed manually
    /// </summary>
    public void SetScrollSpeed(float speed)
    {
        scrollSpeed = speed;
    }
}
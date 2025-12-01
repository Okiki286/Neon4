using UnityEngine;
using System.Collections;

/// <summary>
/// Visual feedback when player takes damage
/// Small knockback/shake effect to show impact
/// Attach to Player GameObject
/// </summary>
public class PlayerImpactFeedback : MonoBehaviour
{
    [Header("Impact Settings")]
    [SerializeField] private float knockbackDistance = 0.15f;
    [SerializeField] private float knockbackDuration = 0.2f;
    [SerializeField] private AnimationCurve knockbackCurve = AnimationCurve.EaseInOut(0, 1, 1, 0);

    [Header("Visual Effects")]
    [SerializeField] private Renderer playerRenderer;
    [SerializeField] private float flashDuration = 0.15f;
    [SerializeField] private int flashCount = 2;

    private Vector3 originalPosition;
    private Coroutine impactCoroutine;
    private Coroutine flashCoroutine;

    void Start()
    {
        originalPosition = transform.position;

        // Get renderer if not assigned
        if (playerRenderer == null)
        {
            playerRenderer = GetComponentInChildren<Renderer>();
        }
    }

    /// <summary>
    /// Trigger impact feedback when player takes damage
    /// Call this from GameManager when losing a life
    /// </summary>
    public void TriggerImpact()
    {
        // Stop current effects if running
        if (impactCoroutine != null)
        {
            StopCoroutine(impactCoroutine);
        }
        if (flashCoroutine != null)
        {
            StopCoroutine(flashCoroutine);
        }

        // Start new impact effects
        impactCoroutine = StartCoroutine(KnockbackEffect());
        flashCoroutine = StartCoroutine(FlashEffect());

        Debug.Log("[PlayerImpactFeedback] Impact triggered!");
    }

    /// <summary>
    /// Small knockback effect - player moves back slightly
    /// </summary>
    private IEnumerator KnockbackEffect()
    {
        Vector3 startPosition = transform.position;
        Vector3 knockbackPosition = startPosition - Vector3.forward * knockbackDistance;

        float elapsed = 0f;

        // Move back
        while (elapsed < knockbackDuration / 2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (knockbackDuration / 2f);
            transform.position = Vector3.Lerp(startPosition, knockbackPosition, knockbackCurve.Evaluate(t));
            yield return null;
        }

        // Return to original position
        elapsed = 0f;
        while (elapsed < knockbackDuration / 2f)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / (knockbackDuration / 2f);
            transform.position = Vector3.Lerp(knockbackPosition, startPosition, t);
            yield return null;
        }

        // Ensure exact position
        transform.position = startPosition;
        impactCoroutine = null;
    }

    /// <summary>
    /// Flash player material red when taking damage
    /// </summary>
    private IEnumerator FlashEffect()
    {
        if (playerRenderer == null)
        {
            yield break;
        }

        Material mat = playerRenderer.material;
        Color originalColor = mat.color;
        Color flashColor = Color.red;

        for (int i = 0; i < flashCount; i++)
        {
            // Flash to red
            mat.color = flashColor;
            yield return new WaitForSeconds(flashDuration / (flashCount * 2));

            // Back to original
            mat.color = originalColor;
            yield return new WaitForSeconds(flashDuration / (flashCount * 2));
        }

        // Ensure original color
        mat.color = originalColor;
        flashCoroutine = null;
    }
}
using UnityEngine;
using UnityEngine.UI;
using System.Collections;

/// <summary>
/// Screen flash effect for impact feedback
/// UPDATED: Backward compatible with original + new color overload
/// </summary>
public class ScreenFlash : MonoBehaviour
{
    public static ScreenFlash Instance { get; private set; }

    [Header("Flash Settings")]
    [SerializeField] private Image flashImage;
    [SerializeField] private Color flashColor = new Color(1f, 0.3f, 0.3f, 0.5f); // Red tint
    [SerializeField] private float flashDuration = 0.1f;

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

        // Make sure flash starts invisible
        if (flashImage != null)
        {
            Color c = flashImage.color;
            c.a = 0;
            flashImage.color = c;
        }
    }

    /// <summary>
    /// Trigger screen flash (ORIGINAL METHOD - backward compatible)
    /// </summary>
    public void Flash()
    {
        if (flashImage != null)
        {
            StartCoroutine(FlashCoroutine());
        }
    }

    /// <summary>
    /// Trigger screen flash with CUSTOM color and duration (NEW OVERLOAD)
    /// </summary>
    public void Flash(Color customColor, float customDuration)
    {
        if (flashImage != null)
        {
            StartCoroutine(FlashCoroutineCustom(customColor, customDuration));
        }
    }

    /// <summary>
    /// Original flash coroutine (uses default settings)
    /// </summary>
    private IEnumerator FlashCoroutine()
    {
        // Flash in
        flashImage.color = flashColor;

        // Fade out
        float elapsed = 0f;
        Color startColor = flashColor;
        Color endColor = flashColor;
        endColor.a = 0;

        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / flashDuration;
            flashImage.color = Color.Lerp(startColor, endColor, t);
            yield return null;
        }

        flashImage.color = endColor;
    }

    /// <summary>
    /// Custom flash coroutine (uses custom color and duration)
    /// </summary>
    private IEnumerator FlashCoroutineCustom(Color customColor, float customDuration)
    {
        // Flash in
        flashImage.color = customColor;

        // Fade out
        float elapsed = 0f;
        Color startColor = customColor;
        Color endColor = customColor;
        endColor.a = 0;

        while (elapsed < customDuration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / customDuration;
            flashImage.color = Color.Lerp(startColor, endColor, t);
            yield return null;
        }

        flashImage.color = endColor;
    }
}
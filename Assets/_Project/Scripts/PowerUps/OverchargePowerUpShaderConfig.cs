using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Auto-configurator for Overcharge Power-Up AllIn1Shader effect
/// Creates an intense yellow/orange glow with strong pulsing effect
/// </summary>
[ExecuteInEditMode]
[RequireComponent(typeof(Renderer))]
[AddComponentMenu("NeonCoreDefense/OverchargePowerUpShaderConfig")]
public class OverchargePowerUpShaderConfig : MonoBehaviour
{
    [Header("Overcharge Power-Up Neon Effect - Yellow/Orange")]
    [Tooltip("Auto-apply shader effect on start")]
    [SerializeField] private bool autoApplyOnStart = true;

    [Header("Glow Settings")]
    [Range(0f, 10f)]
    [Tooltip("Intensity of the yellow/orange glow")]
    [SerializeField] private float glowIntensity = 5f;

    [Tooltip("Yellow/Orange energy glow color")]
    [SerializeField] private Color glowColor = new Color(1f, 0.8f, 0.2f, 1f); // Bright yellow-orange

    [Range(0f, 1f)]
    [Tooltip("How transparent the glow is")]
    [SerializeField] private float glowAlpha = 0.9f;

    [Header("Brightness")]
    [Range(0.5f, 2f)]
    [Tooltip("Overall brightness of the sprite")]
    [SerializeField] private float brightness = 1.5f;

    [Header("Outline")]
    [SerializeField] private bool enableOutline = true;

    [Range(0f, 10f)]
    [Tooltip("Width of the outline")]
    [SerializeField] private float outlineWidth = 3f;

    [Tooltip("Outline color (bright orange)")]
    [SerializeField] private Color outlineColor = new Color(1f, 0.6f, 0f, 1f);

    [Header("Pulsing Effect (Strong)")]
    [SerializeField] private bool enablePulsing = true;

    [Range(0.5f, 5f)]
    [Tooltip("Speed of the pulsing effect")]
    [SerializeField] private float pulseSpeed = 2.5f;

    [Range(0.1f, 1f)]
    [Tooltip("How much the glow intensity varies")]
    [SerializeField] private float pulseAmount = 0.4f;

    [Header("Debug")]
    [SerializeField] private bool showDebugLogs = false;

    private Material currentMaterial;
    private Renderer powerUpRenderer;
    private bool isConfigured = false;
    private float baseGlowIntensity;

    private void Start()
    {
        baseGlowIntensity = glowIntensity;

        if (autoApplyOnStart)
        {
            ApplyOverchargeEffect();
        }
    }

    private void Update()
    {
        // Apply pulsing effect in runtime
        if (Application.isPlaying && enablePulsing && isConfigured)
        {
            ApplyPulsingEffect();
        }
    }

    void OnDestroy()
    {
        // Cleanup: Destroy material instance when power-up is collected/destroyed
        if (currentMaterial != null && Application.isPlaying)
        {
            // Only destroy if it's an instance (not the shared material)
            if (powerUpRenderer != null && powerUpRenderer.material != powerUpRenderer.sharedMaterial)
            {
                Destroy(currentMaterial);
            }
        }
    }

    /// <summary>
    /// Applies the Overcharge power-up intense yellow/orange glow effect
    /// </summary>
    [ContextMenu("Apply Overcharge Effect")]
    public void ApplyOverchargeEffect()
    {
        if (!InitializeComponents())
        {
            LogError("Failed to initialize components. Make sure AllIn1Shader is properly set up.");
            return;
        }

        ConfigureGlowEffect();
        ConfigureOutlineEffect();
        ConfigureBrightness();

        isConfigured = true;
        LogSuccess("Overcharge power-up shader effect applied successfully!");
    }

    /// <summary>
    /// Initialize renderer and material
    /// </summary>
    private bool InitializeComponents()
    {
        powerUpRenderer = GetComponent<Renderer>();
        if (powerUpRenderer == null)
        {
            LogError("No Renderer component found!");
            return false;
        }

        // Use material (instance) in Play Mode, sharedMaterial in Edit Mode
        currentMaterial = Application.isPlaying ? powerUpRenderer.material : powerUpRenderer.sharedMaterial;
        if (currentMaterial == null)
        {
            LogError("No material assigned to Renderer!");
            return false;
        }

        // Check if material uses AllIn1Shader
        if (!currentMaterial.shader.name.Contains("AllIn1"))
        {
            LogWarning("Material doesn't use AllIn1Shader. Effect may not work correctly.");
        }

        return true;
    }

    /// <summary>
    /// Configure the intense energy glow effect
    /// </summary>
    private void ConfigureGlowEffect()
    {
        if (currentMaterial == null) return;

        // Enable GLOW keyword
        currentMaterial.EnableKeyword("GLOW_ON");

        // Set glow color with alpha
        Color finalGlowColor = glowColor;
        finalGlowColor.a = glowAlpha;
        currentMaterial.SetColor("_GlowColor", finalGlowColor);

        // Set glow intensity (highest of the 3 power-ups)
        currentMaterial.SetFloat("_Glow", glowIntensity);

        // Optional: Set glow global
        if (currentMaterial.HasProperty("_GlowGlobal"))
        {
            currentMaterial.SetFloat("_GlowGlobal", 1f);
        }

        // IMPORTANT: Keep main sprite opaque and fully visible
        if (currentMaterial.HasProperty("_Color"))
        {
            // Force FULL WHITE to avoid grey tint darkening the sprite
            currentMaterial.SetColor("_Color", Color.white);
        }

        LogDebug($"Glow configured - Color: {glowColor}, Intensity: {glowIntensity}, Alpha: {glowAlpha}");
    }

    /// <summary>
    /// Configure the outline effect
    /// </summary>
    private void ConfigureOutlineEffect()
    {
        if (currentMaterial == null) return;

        if (enableOutline)
        {
            // Enable OUTBASE keyword for outline
            currentMaterial.EnableKeyword("OUTBASE_ON");

            // Set outline color
            currentMaterial.SetColor("_OutlineColor", outlineColor);

            // Set outline width (thickest outline)
            if (currentMaterial.HasProperty("_OutlineWidth"))
            {
                currentMaterial.SetFloat("_OutlineWidth", outlineWidth);
            }

            // Set outline alpha
            if (currentMaterial.HasProperty("_OutlineAlpha"))
            {
                currentMaterial.SetFloat("_OutlineAlpha", 1f);
            }

            LogDebug($"Outline configured - Color: {outlineColor}, Width: {outlineWidth}");
        }
        else
        {
            currentMaterial.DisableKeyword("OUTBASE_ON");
            LogDebug("Outline disabled");
        }
    }

    /// <summary>
    /// Configure overall brightness (brightest of the 3)
    /// </summary>
    private void ConfigureBrightness()
    {
        if (currentMaterial == null) return;

        // Enable contrast adjustment for brightness control
        currentMaterial.EnableKeyword("CONTRAST_ON");

        if (currentMaterial.HasProperty("_Brightness"))
        {
            currentMaterial.SetFloat("_Brightness", brightness);
        }

        LogDebug($"Brightness set to: {brightness}");
    }

    /// <summary>
    /// Apply strong pulsing effect to glow intensity
    /// </summary>
    private void ApplyPulsingEffect()
    {
        if (currentMaterial == null) return;

        // Calculate pulsing intensity using sine wave (stronger pulse than other power-ups)
        float pulse = Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        float currentIntensity = baseGlowIntensity + (baseGlowIntensity * pulse);

        // Apply to material
        currentMaterial.SetFloat("_Glow", currentIntensity);
    }

    /// <summary>
    /// Reset shader to default state
    /// </summary>
    [ContextMenu("Reset Shader")]
    public void ResetShader()
    {
        if (currentMaterial == null)
        {
            InitializeComponents();
        }

        if (currentMaterial != null)
        {
            currentMaterial.DisableKeyword("GLOW_ON");
            currentMaterial.DisableKeyword("OUTBASE_ON");
            currentMaterial.DisableKeyword("CONTRAST_ON");

            isConfigured = false;
            LogSuccess("Shader reset to default state");
        }
    }

    /// <summary>
    /// Update effect in real-time (for testing in editor)
    /// </summary>
    [ContextMenu("Update Effect")]
    public void UpdateEffect()
    {
        if (isConfigured)
        {
            baseGlowIntensity = glowIntensity;
            ApplyOverchargeEffect();
        }
    }

    /// <summary>
    /// Enable/disable pulsing effect at runtime
    /// </summary>
    public void SetPulsing(bool enabled)
    {
        enablePulsing = enabled;
        if (!enabled && currentMaterial != null)
        {
            // Reset to base intensity when disabling
            currentMaterial.SetFloat("_Glow", baseGlowIntensity);
        }
    }

    // Debug logging methods
    private void LogDebug(string message)
    {
        if (showDebugLogs)
        {
            Debug.Log($"[OverchargePowerUpShader] {message}");
        }
    }

    private void LogSuccess(string message)
    {
        Debug.Log($"<color=yellow>[OverchargePowerUpShader] ✓ {message}</color>");
    }

    private void LogWarning(string message)
    {
        Debug.LogWarning($"[OverchargePowerUpShader] ⚠ {message}");
    }

    private void LogError(string message)
    {
        Debug.LogError($"[OverchargePowerUpShader] ✗ {message}");
    }

    // Editor validation
#if UNITY_EDITOR
    private void OnValidate()
    {
        // Auto-update effect when values change in inspector
        if (Application.isPlaying && isConfigured)
        {
            baseGlowIntensity = glowIntensity;
            ApplyOverchargeEffect();
        }
    }
#endif
}
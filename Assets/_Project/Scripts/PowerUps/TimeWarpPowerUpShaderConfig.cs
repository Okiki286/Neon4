using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Auto-configurator for Time Warp Power-Up AllIn1Shader effect
/// Creates a mystical purple/cyan glow with smooth pulsing effect
/// </summary>
[ExecuteInEditMode]
[RequireComponent(typeof(Renderer))]
[AddComponentMenu("NeonCoreDefense/TimeWarpPowerUpShaderConfig")]
public class TimeWarpPowerUpShaderConfig : MonoBehaviour
{
    [Header("Time Warp Power-Up Neon Effect - Purple/Cyan")]
    [Tooltip("Auto-apply shader effect on start")]
    [SerializeField] private bool autoApplyOnStart = true;

    [Header("Glow Settings")]
    [Range(0f, 10f)]
    [Tooltip("Intensity of the purple/cyan glow")]
    [SerializeField] private float glowIntensity = 4.5f;

    [Tooltip("Purple/Cyan mystical glow color")]
    [SerializeField] private Color glowColor = new Color(0.6f, 0.3f, 1f, 1f); // Purple-cyan

    [Range(0f, 1f)]
    [Tooltip("How transparent the glow is")]
    [SerializeField] private float glowAlpha = 0.85f;

    [Header("Brightness")]
    [Range(0.5f, 2f)]
    [Tooltip("Overall brightness of the sprite")]
    [SerializeField] private float brightness = 1.35f;

    [Header("Outline")]
    [SerializeField] private bool enableOutline = true;

    [Range(0f, 10f)]
    [Tooltip("Width of the outline")]
    [SerializeField] private float outlineWidth = 2f;

    [Tooltip("Outline color (bright purple-cyan)")]
    [SerializeField] private Color outlineColor = new Color(0.7f, 0.5f, 1f, 1f);

    [Header("Pulsing Effect (Smooth)")]
    [SerializeField] private bool enablePulsing = true;

    [Range(0.5f, 5f)]
    [Tooltip("Speed of the pulsing effect")]
    [SerializeField] private float pulseSpeed = 1.2f;

    [Range(0.1f, 1f)]
    [Tooltip("How much the glow intensity varies")]
    [SerializeField] private float pulseAmount = 0.3f;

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
            ApplyTimeWarpEffect();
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
    /// Applies the Time Warp power-up mystical purple/cyan glow effect
    /// </summary>
    [ContextMenu("Apply Time Warp Effect")]
    public void ApplyTimeWarpEffect()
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
        LogSuccess("Time Warp power-up shader effect applied successfully!");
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
    /// Configure the mystical glow effect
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

        // Set glow intensity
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

            // Set outline width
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
    /// Configure overall brightness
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
    /// Apply smooth pulsing effect to glow intensity
    /// </summary>
    private void ApplyPulsingEffect()
    {
        if (currentMaterial == null) return;

        // Calculate pulsing intensity using sine wave (smooth pulse for time effect)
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
            ApplyTimeWarpEffect();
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
            Debug.Log($"[TimeWarpPowerUpShader] {message}");
        }
    }

    private void LogSuccess(string message)
    {
        Debug.Log($"<color=purple>[TimeWarpPowerUpShader] ✓ {message}</color>");
    }

    private void LogWarning(string message)
    {
        Debug.LogWarning($"[TimeWarpPowerUpShader] ⚠ {message}");
    }

    private void LogError(string message)
    {
        Debug.LogError($"[TimeWarpPowerUpShader] ✗ {message}");
    }

    // Editor validation
#if UNITY_EDITOR
    private void OnValidate()
    {
        // Auto-update effect when values change in inspector
        if (Application.isPlaying && isConfigured)
        {
            baseGlowIntensity = glowIntensity;
            ApplyTimeWarpEffect();
        }
    }
#endif
}
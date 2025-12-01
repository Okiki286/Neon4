using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace SafeEnemyShaderConfig
{
    /// <summary>
    /// Auto-configurator for Safe Enemy AllIn1Shader effect
    /// Creates a neon blue/cyan glow effect for Safe enemies
    /// </summary>
    [ExecuteInEditMode]
    [RequireComponent(typeof(Renderer))]
    [AddComponentMenu("NeonCoreDefense/SafeEnemyShaderConfig")]
    public class SafeEnemyShaderConfig : MonoBehaviour
    {
        [Header("Safe Enemy Neon Effect - Blue/Cyan")]
        [Tooltip("Auto-apply shader effect on start")]
        [SerializeField] private bool autoApplyOnStart = true;

        [Header("Glow Settings")]
        [Range(0f, 10f)]
        [Tooltip("Intensity of the blue glow")]
        [SerializeField] private float glowIntensity = 3.5f;

        [Tooltip("Blue/Cyan glow color")]
        [SerializeField] private Color glowColor = new Color(0.3f, 0.7f, 1f, 1f); // Cyan

        [Range(0f, 1f)]
        [Tooltip("How transparent the glow is")]
        [SerializeField] private float glowAlpha = 0.8f;

        [Header("Brightness")]
        [Range(0.5f, 2f)]
        [Tooltip("Overall brightness of the sprite")]
        [SerializeField] private float brightness = 1.2f;

        [Header("Outline (Optional)")]
        [SerializeField] private bool enableOutline = true;

        [Range(0f, 10f)]
        [Tooltip("Width of the outline")]
        [SerializeField] private float outlineWidth = 1.5f;

        [Tooltip("Outline color (slightly brighter cyan)")]
        [SerializeField] private Color outlineColor = new Color(0.5f, 0.9f, 1f, 1f);

        [Header("Debug")]
        [SerializeField] private bool showDebugLogs = false;

        private Material currentMaterial;
        private Renderer enemyRenderer;
        private bool isConfigured = false;

        private void Start()
        {
            if (autoApplyOnStart)
            {
                ApplySafeEnemyEffect();
            }
        }

        /// <summary>
        /// Applies the Safe Enemy neon blue glow effect
        /// </summary>
        [ContextMenu("Apply Safe Enemy Effect")]
        public void ApplySafeEnemyEffect()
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
            LogSuccess("Safe Enemy shader effect applied successfully!");
        }

        /// <summary>
        /// Initialize renderer and material
        /// </summary>
        private bool InitializeComponents()
        {
            enemyRenderer = GetComponent<Renderer>();
            if (enemyRenderer == null)
            {
                LogError("No Renderer component found!");
                return false;
            }

            currentMaterial = enemyRenderer.sharedMaterial;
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
        /// Configure the glow effect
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

            // Optional: Set glow global (makes it more uniform)
            if (currentMaterial.HasProperty("_GlowGlobal"))
            {
                currentMaterial.SetFloat("_GlowGlobal", 1f);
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
                // Disable outline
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
                ApplySafeEnemyEffect();
            }
        }

        // Debug logging methods
        private void LogDebug(string message)
        {
            if (showDebugLogs)
            {
                Debug.Log($"[SafeEnemyShader] {message}");
            }
        }

        private void LogSuccess(string message)
        {
            Debug.Log($"<color=cyan>[SafeEnemyShader] ✓ {message}</color>");
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"[SafeEnemyShader] ⚠ {message}");
        }

        private void LogError(string message)
        {
            Debug.LogError($"[SafeEnemyShader] ✗ {message}");
        }

        // Editor validation
#if UNITY_EDITOR
        private void OnValidate()
        {
            // Auto-update effect when values change in inspector
            if (Application.isPlaying && isConfigured)
            {
                ApplySafeEnemyEffect();
            }
        }
#endif
    }
}
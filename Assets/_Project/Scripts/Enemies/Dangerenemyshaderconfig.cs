using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Dangerenemyshaderconfig
{
    /// <summary>
    /// Auto-configurator for Danger Enemy AllIn1Shader effect
    /// Creates an intense neon red/orange glow effect for Danger enemies
    /// More aggressive and threatening than Safe enemy
    /// </summary>
    [ExecuteInEditMode]
    [RequireComponent(typeof(Renderer))]
    [AddComponentMenu("NeonCoreDefense/DangerEnemyShaderConfig")]
    public class DangerEnemyShaderConfig : MonoBehaviour
    {
        [Header("Danger Enemy Neon Effect - Red/Orange")]
        [Tooltip("Auto-apply shader effect on start")]
        [SerializeField] private bool autoApplyOnStart = true;

        [Header("Glow Settings")]
        [Range(0f, 10f)]
        [Tooltip("Intensity of the red glow (higher than Safe)")]
        [SerializeField] private float glowIntensity = 5f;

        [Tooltip("Red/Orange glow color (threatening)")]
        [SerializeField] private Color glowColor = new Color(1f, 0.3f, 0.2f, 1f); // Red-Orange

        [Range(0f, 1f)]
        [Tooltip("How transparent the glow is")]
        [SerializeField] private float glowAlpha = 0.9f;

        [Header("Brightness")]
        [Range(0.5f, 2f)]
        [Tooltip("Overall brightness of the sprite (brighter than Safe)")]
        [SerializeField] private float brightness = 1.4f;

        [Header("Outline (Optional)")]
        [SerializeField] private bool enableOutline = true;

        [Range(0f, 10f)]
        [Tooltip("Width of the outline (thicker than Safe)")]
        [SerializeField] private float outlineWidth = 2f;

        [Tooltip("Outline color (bright red-orange)")]
        [SerializeField] private Color outlineColor = new Color(1f, 0.4f, 0f, 1f); // Bright orange-red

        [Header("Pulsing Effect (Optional)")]
        [SerializeField] private bool enablePulsing = false;

        [Range(0.5f, 5f)]
        [Tooltip("Speed of the pulsing effect")]
        [SerializeField] private float pulseSpeed = 2f;

        [Range(0.1f, 1f)]
        [Tooltip("How much the glow intensity varies")]
        [SerializeField] private float pulseAmount = 0.3f;

        [Header("Debug")]
        [SerializeField] private bool showDebugLogs = false;

        private Material currentMaterial;
        private Renderer enemyRenderer;
        private bool isConfigured = false;
        private float baseGlowIntensity;

        private void Start()
        {
            baseGlowIntensity = glowIntensity;

            if (autoApplyOnStart)
            {
                ApplyDangerEnemyEffect();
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

        /// <summary>
        /// Applies the Danger Enemy intense red/orange glow effect
        /// </summary>
        [ContextMenu("Apply Danger Enemy Effect")]
        public void ApplyDangerEnemyEffect()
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
            LogSuccess("Danger Enemy shader effect applied successfully!");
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
        /// Configure the intense glow effect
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

            // Set glow intensity (higher than Safe enemy)
            currentMaterial.SetFloat("_Glow", glowIntensity);

            // Optional: Set glow global (makes it more uniform)
            if (currentMaterial.HasProperty("_GlowGlobal"))
            {
                currentMaterial.SetFloat("_GlowGlobal", 1f);
            }

            LogDebug($"Glow configured - Color: {glowColor}, Intensity: {glowIntensity}, Alpha: {glowAlpha}");
        }

        /// <summary>
        /// Configure the outline effect (thicker and brighter than Safe)
        /// </summary>
        private void ConfigureOutlineEffect()
        {
            if (currentMaterial == null) return;

            if (enableOutline)
            {
                // Enable OUTBASE keyword for outline
                currentMaterial.EnableKeyword("OUTBASE_ON");

                // Set outline color (bright and threatening)
                currentMaterial.SetColor("_OutlineColor", outlineColor);

                // Set outline width (thicker than Safe)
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
        /// Configure overall brightness (higher than Safe)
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
        /// Apply pulsing effect to glow intensity
        /// </summary>
        private void ApplyPulsingEffect()
        {
            if (currentMaterial == null) return;

            // Calculate pulsing intensity using sine wave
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
                ApplyDangerEnemyEffect();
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

        /// <summary>
        /// Temporarily intensify the glow (for hit reactions, etc.)
        /// </summary>
        public void IntensifyGlow(float duration = 0.2f)
        {
            if (currentMaterial != null && !enablePulsing)
            {
                StartCoroutine(IntensifyGlowCoroutine(duration));
            }
        }

        private System.Collections.IEnumerator IntensifyGlowCoroutine(float duration)
        {
            float intensifiedGlow = baseGlowIntensity * 1.5f;
            currentMaterial.SetFloat("_Glow", intensifiedGlow);

            yield return new WaitForSeconds(duration);

            currentMaterial.SetFloat("_Glow", baseGlowIntensity);
        }

        // Debug logging methods
        private void LogDebug(string message)
        {
            if (showDebugLogs)
            {
                Debug.Log($"[DangerEnemyShader] {message}");
            }
        }

        private void LogSuccess(string message)
        {
            Debug.Log($"<color=red>[DangerEnemyShader] ✓ {message}</color>");
        }

        private void LogWarning(string message)
        {
            Debug.LogWarning($"[DangerEnemyShader] ⚠ {message}");
        }

        private void LogError(string message)
        {
            Debug.LogError($"[DangerEnemyShader] ✗ {message}");
        }

        // Editor validation
#if UNITY_EDITOR
        private void OnValidate()
        {
            // Auto-update effect when values change in inspector
            if (Application.isPlaying && isConfigured)
            {
                baseGlowIntensity = glowIntensity;
                ApplyDangerEnemyEffect();
            }
        }
#endif
    }
}
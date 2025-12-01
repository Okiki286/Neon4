using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages settings menu functionality
/// Handles volume sliders for music and SFX with real-time preview and persistence
/// </summary>
public class SettingsManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private GameObject settingsPanel;
    [SerializeField] private GameObject mainMenuPanel; // The main menu UI to hide
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;

    [Header("Default Values")]
    [SerializeField] private float defaultMusicVolume = 0.3f;
    [SerializeField] private float defaultSFXVolume = 0.7f;

    void Start()
    {
        // Make sure settings panel starts hidden
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        // Load saved volumes and update sliders
        // This method will add the listeners after loading
        LoadVolumeSettings();

        Debug.Log("[SettingsManager] Initialized");
    }

    void OnDestroy()
    {
        // Remove listeners to prevent memory leaks
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.onValueChanged.RemoveListener(OnSFXVolumeChanged);
        }
    }

    /// <summary>
    /// Load saved volume settings from PlayerPrefs
    /// </summary>
    private void LoadVolumeSettings()
    {
        // Temporarily remove listeners to avoid triggering them during load
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.onValueChanged.RemoveListener(OnMusicVolumeChanged);
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.onValueChanged.RemoveListener(OnSFXVolumeChanged);
        }

        // Load music volume
        float savedMusicVolume = PlayerPrefs.GetFloat("MusicVolume", defaultMusicVolume);
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.value = savedMusicVolume;
        }

        // Also set it in AudioManager directly
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMusicVolume(savedMusicVolume);
        }

        // Load SFX volume
        float savedSFXVolume = PlayerPrefs.GetFloat("SFXVolume", defaultSFXVolume);
        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.value = savedSFXVolume;
        }

        // Also set it in AudioManager directly
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(savedSFXVolume);
        }

        // Re-add listeners after loading
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.onValueChanged.AddListener(OnMusicVolumeChanged);
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.onValueChanged.AddListener(OnSFXVolumeChanged);
        }

        Debug.Log($"[SettingsManager] Loaded volumes - Music: {savedMusicVolume:F2}, SFX: {savedSFXVolume:F2}");
    }

    /// <summary>
    /// Called when music volume slider changes
    /// Updates AudioManager in real-time
    /// </summary>
    private void OnMusicVolumeChanged(float value)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetMusicVolume(value);
            Debug.Log($"[SettingsManager] Music volume changed to {value:F2}");
        }
    }

    /// <summary>
    /// Called when SFX volume slider changes
    /// Updates AudioManager in real-time and plays preview sound
    /// </summary>
    private void OnSFXVolumeChanged(float value)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.SetSFXVolume(value);

            // Play a preview sound (swipe) so user can hear the volume change
            // Only play if value changed significantly (avoid spam)
            if (Mathf.Abs(value - sfxVolumeSlider.value) < 0.01f)
            {
                AudioManager.Instance.PlaySwipe();
            }

            Debug.Log($"[SettingsManager] SFX volume changed to {value:F2}");
        }
    }

    /// <summary>
    /// Open settings menu - called by Settings button
    /// </summary>
    public void OpenSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(true);
        }

        // Hide main menu content
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(false);
        }

        // Play button sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySwipe();
        }

        Debug.Log("[SettingsManager] Settings opened");
    }

    /// <summary>
    /// Close settings menu - called by Back button
    /// </summary>
    public void CloseSettings()
    {
        if (settingsPanel != null)
        {
            settingsPanel.SetActive(false);
        }

        // Show main menu content again
        if (mainMenuPanel != null)
        {
            mainMenuPanel.SetActive(true);
        }

        // Play button sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySwipe();
        }

        Debug.Log("[SettingsManager] Settings closed");
    }

    /// <summary>
    /// Reset volumes to default values
    /// </summary>
    public void ResetToDefaults()
    {
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.value = defaultMusicVolume;
        }

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.value = defaultSFXVolume;
        }

        // Play confirmation sound
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlaySwipe();
        }

        Debug.Log("[SettingsManager] Volumes reset to defaults");
    }

    /// <summary>
    /// Get current music volume (0-1)
    /// </summary>
    public float GetMusicVolume()
    {
        return musicVolumeSlider != null ? musicVolumeSlider.value : defaultMusicVolume;
    }

    /// <summary>
    /// Get current SFX volume (0-1)
    /// </summary>
    public float GetSFXVolume()
    {
        return sfxVolumeSlider != null ? sfxVolumeSlider.value : defaultSFXVolume;
    }
}
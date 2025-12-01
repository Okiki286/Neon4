using UnityEngine;
using UnityEngine.Audio;
using System.Collections.Generic;

/// <summary>
/// Centralized audio management for game sounds
/// ENHANCED VERSION - Based on Audio_Guidelines_For_Dev.pdf
/// Maintains existing API + adds new features
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Header("Audio Sources")]
    [SerializeField] private AudioSource sfxSource;
    [SerializeField] private AudioSource musicSource;
    [SerializeField] private AudioSource uiSource; // NEW: Dedicated UI source

    [Header("Audio Mixer (Optional)")]
    [SerializeField] private AudioMixer masterMixer;

    [Header("Sound Effects - Legacy (keep existing)")]
    [SerializeField] private AudioClip swipeSound;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip scoreSound;
    [SerializeField] private AudioClip gameOverSound;

    [Header("NEW: Shot Sounds (Auto-Fire)")]
    [SerializeField] private AudioClip[] shotSounds; // 2 variations
    [SerializeField] private float shotVolume = 0.2f;
    [SerializeField] private float shotPitchVariation = 0.05f;

    [Header("NEW: Enemy Sounds")]
    [SerializeField] private AudioClip[] enemyHitSounds; // 3-4 variations
    [SerializeField] private AudioClip[] enemyDeathSafeSounds;
    [SerializeField] private AudioClip[] enemyDeathDangerSounds;
    [SerializeField] private float enemyHitVolume = 0.5f;
    [SerializeField] private float enemyDeathSafeVolume = 0.6f;
    [SerializeField] private float enemyDeathDangerVolume = 0.8f;

    [Header("NEW: Obstacle Sounds")]
    [SerializeField] private AudioClip obstacleHitSound;
    [SerializeField] private float obstacleHitVolume = 0.7f;

    [Header("NEW: Player Sounds")]
    [SerializeField] private AudioClip playerDamageSound;
    [SerializeField] private float playerDamageVolume = 0.9f;

    [Header("NEW: Power-Up Pickup")]
    [SerializeField] private AudioClip shieldPickupSound;
    [SerializeField] private AudioClip overchargePickupSound;
    [SerializeField] private AudioClip timewarpPickupSound;
    [SerializeField] private float powerupPickupVolume = 0.7f;

    [Header("NEW: Power-Up Activation")]
    [SerializeField] private AudioClip shieldActivateSound;
    [SerializeField] private AudioClip overchargeActivateSound;
    [SerializeField] private AudioClip timewarpActivateSound;
    [SerializeField] private float powerupActivateVolume = 0.7f;

    [Header("NEW: UI Sounds")]
    [SerializeField] private AudioClip uiClickSound;
    [SerializeField] private AudioClip uiSelectSound;
    [SerializeField] private AudioClip uiBackSound;
    [SerializeField] private float uiVolume = 0.35f;

    [Header("Music")]
    [SerializeField] private AudioClip backgroundMusic;

    [Header("Volume Settings")]
    [SerializeField] private float sfxVolume = 0.7f;
    [SerializeField] private float musicVolume = 0.3f;

    [Header("NEW: Audio Source Pooling")]
    [SerializeField] private int poolSize = 8;

    // Pooled sources for SFX (to avoid clipping)
    private List<AudioSource> sfxPool;
    private int currentPoolIndex = 0;

    // Spam prevention
    private Dictionary<string, float> lastPlayedTime;
    private float minTimeBetweenSameSFX = 0.05f;

    void Awake()
    {
        // Singleton pattern
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAudioSystem();
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        LoadVolumeSettings();
    }

    void Start()
    {
        PlayBackgroundMusic();
    }

    /// <summary>
    /// Initialize audio system with pooling
    /// </summary>
    private void InitializeAudioSystem()
    {
        // Create UI source if not assigned
        if (uiSource == null)
        {
            uiSource = gameObject.AddComponent<AudioSource>();
            uiSource.playOnAwake = false;
            uiSource.volume = uiVolume;
        }

        // Create pooled sources for SFX
        sfxPool = new List<AudioSource>();
        for (int i = 0; i < poolSize; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            sfxPool.Add(source);
        }

        // Initialize spam prevention
        lastPlayedTime = new Dictionary<string, float>();

        // Set volumes
        if (sfxSource != null)
        {
            sfxSource.volume = sfxVolume;
        }

        if (musicSource != null)
        {
            musicSource.volume = musicVolume;
        }

        Debug.Log($"[AudioManager] Initialized with {poolSize} pooled sources");
    }

    /// <summary>
    /// Get next available pooled audio source
    /// </summary>
    private AudioSource GetPooledSource()
    {
        AudioSource source = sfxPool[currentPoolIndex];
        currentPoolIndex = (currentPoolIndex + 1) % poolSize;
        return source;
    }

    /// <summary>
    /// Check spam prevention
    /// </summary>
    private bool CanPlaySound(string soundName)
    {
        if (!lastPlayedTime.ContainsKey(soundName))
        {
            lastPlayedTime[soundName] = Time.time;
            return true;
        }

        float timeSince = Time.time - lastPlayedTime[soundName];
        if (timeSince >= minTimeBetweenSameSFX)
        {
            lastPlayedTime[soundName] = Time.time;
            return true;
        }

        return false;
    }

    // ==================== LEGACY API (KEEP FOR COMPATIBILITY) ====================

    /// <summary>
    /// Play swipe sound when player moves
    /// </summary>
    public void PlaySwipe()
    {
        PlaySFX(swipeSound);
    }

    /// <summary>
    /// Play hit sound when player gets hit by obstacle
    /// </summary>
    public void PlayHit()
    {
        PlaySFX(hitSound);
    }

    /// <summary>
    /// Play score sound when reaching milestone
    /// </summary>
    public void PlayScore()
    {
        PlaySFX(scoreSound);
    }

    /// <summary>
    /// Play game over sound
    /// </summary>
    public void PlayGameOver()
    {
        if (gameOverSound != null)
        {
            AudioSource source = GetPooledSource();
            source.pitch = 1f;
            source.PlayOneShot(gameOverSound, 0.8f);
        }
        StopBackgroundMusic();
    }

    /// <summary>
    /// Play a sound effect (legacy method)
    /// </summary>
    private void PlaySFX(AudioClip clip)
    {
        if (sfxSource != null && clip != null)
        {
            sfxSource.PlayOneShot(clip);
        }
    }

    // ==================== NEW API (GAME DESIGNER SPECS) ====================

    /// <summary>
    /// NEW: Play shot sound with pitch variation
    /// </summary>
    public void PlayShot()
    {
        if (shotSounds == null || shotSounds.Length == 0) return;
        if (!CanPlaySound("Shot")) return;

        AudioClip clip = shotSounds[Random.Range(0, shotSounds.Length)];
        float pitch = 1f + Random.Range(-shotPitchVariation, shotPitchVariation);

        if (sfxSource != null)
        {
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, shotVolume);
            sfxSource.pitch = 1f; // Reset
        }
    }

    /// <summary>
    /// NEW: Play enemy hit sound
    /// </summary>
    public void PlayEnemyHit()
    {
        if (enemyHitSounds == null || enemyHitSounds.Length == 0) return;

        AudioClip clip = enemyHitSounds[Random.Range(0, enemyHitSounds.Length)];
        float pitch = 1f + Random.Range(-0.08f, 0.08f); // ±8%

        AudioSource source = GetPooledSource();
        source.pitch = pitch;
        source.PlayOneShot(clip, enemyHitVolume);
    }

    /// <summary>
    /// NEW: Play enemy death sound
    /// </summary>
    public void PlayEnemyDeath(EnemyType type)
    {
        AudioClip[] clips = type == EnemyType.Safe ? enemyDeathSafeSounds : enemyDeathDangerSounds;
        float volume = type == EnemyType.Safe ? enemyDeathSafeVolume : enemyDeathDangerVolume;

        if (clips == null || clips.Length == 0) return;

        AudioClip clip = clips[Random.Range(0, clips.Length)];
        AudioSource source = GetPooledSource();
        source.pitch = 1f;
        source.PlayOneShot(clip, volume);
    }

    /// <summary>
    /// NEW: Play obstacle hit sound
    /// </summary>
    public void PlayObstacleHit()
    {
        if (obstacleHitSound == null) return;

        AudioSource source = GetPooledSource();
        source.pitch = 1f;
        source.PlayOneShot(obstacleHitSound, obstacleHitVolume);
    }

    /// <summary>
    /// NEW: Play player damage sound (NO pitch randomization)
    /// </summary>
    public void PlayPlayerDamage()
    {
        if (playerDamageSound == null) return;

        AudioSource source = GetPooledSource();
        source.pitch = 1f; // NO randomization
        source.PlayOneShot(playerDamageSound, playerDamageVolume);
    }

    /// <summary>
    /// NEW: Play power-up pickup sound
    /// </summary>
    public void PlayPowerUpPickup(string powerUpType)
    {
        AudioClip clip = null;

        switch (powerUpType.ToLower())
        {
            case "shield":
                clip = shieldPickupSound;
                break;
            case "overcharge":
                clip = overchargePickupSound;
                break;
            case "timewarp":
                clip = timewarpPickupSound;
                break;
        }

        if (clip == null) return;

        AudioSource source = GetPooledSource();
        source.pitch = 1f;
        source.PlayOneShot(clip, powerupPickupVolume);
    }

    /// <summary>
    /// NEW: Play power-up activation sound
    /// </summary>
    public void PlayPowerUpActivate(string powerUpType)
    {
        AudioClip clip = null;

        switch (powerUpType.ToLower())
        {
            case "shield":
                clip = shieldActivateSound;
                break;
            case "overcharge":
                clip = overchargeActivateSound;
                break;
            case "timewarp":
                clip = timewarpActivateSound;
                break;
        }

        if (clip == null) return;

        AudioSource source = GetPooledSource();
        source.pitch = 1f;
        source.PlayOneShot(clip, powerupActivateVolume);
    }

    /// <summary>
    /// NEW: Play UI sound
    /// </summary>
    public void PlayUI(string uiType)
    {
        AudioClip clip = null;

        switch (uiType.ToLower())
        {
            case "click":
                clip = uiClickSound;
                break;
            case "select":
                clip = uiSelectSound;
                break;
            case "back":
                clip = uiBackSound;
                break;
        }

        if (clip == null || uiSource == null) return;

        uiSource.pitch = 1f;
        uiSource.PlayOneShot(clip, uiVolume);
    }

    // ==================== MUSIC CONTROL ====================

    /// <summary>
    /// Start background music
    /// </summary>
    public void PlayBackgroundMusic()
    {
        if (musicSource != null && backgroundMusic != null && !musicSource.isPlaying)
        {
            musicSource.clip = backgroundMusic;
            musicSource.loop = true;
            musicSource.Play();
            Debug.Log("[AudioManager] Background music started");
        }
    }

    /// <summary>
    /// Stop background music
    /// </summary>
    public void StopBackgroundMusic()
    {
        if (musicSource != null && musicSource.isPlaying)
        {
            musicSource.Stop();
        }
    }

    // ==================== VOLUME CONTROL ====================

    /// <summary>
    /// Set SFX volume (0-1)
    /// </summary>
    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);

        if (sfxSource != null)
        {
            sfxSource.volume = sfxVolume;
        }

        // Update pooled sources
        foreach (AudioSource source in sfxPool)
        {
            source.volume = sfxVolume;
        }

        // Update mixer if available
        if (masterMixer != null)
        {
            float dB = volume > 0 ? Mathf.Log10(volume) * 20 : -80f;
            masterMixer.SetFloat("SFXVolume", dB);
        }

        PlayerPrefs.SetFloat("SFXVolume", sfxVolume);
    }

    /// <summary>
    /// Set Music volume (0-1)
    /// </summary>
    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);

        if (musicSource != null)
        {
            musicSource.volume = musicVolume;
        }

        // Update mixer if available
        if (masterMixer != null)
        {
            float dB = volume > 0 ? Mathf.Log10(volume) * 20 : -80f;
            masterMixer.SetFloat("MusicVolume", dB);
        }

        PlayerPrefs.SetFloat("MusicVolume", musicVolume);
    }

    /// <summary>
    /// NEW: Set UI volume (0-1)
    /// </summary>
    public void SetUIVolume(float volume)
    {
        float uiVol = Mathf.Clamp01(volume);

        if (uiSource != null)
        {
            uiSource.volume = uiVol;
        }

        // Update mixer if available
        if (masterMixer != null)
        {
            float dB = volume > 0 ? Mathf.Log10(volume) * 20 : -80f;
            masterMixer.SetFloat("UIVolume", dB);
        }

        PlayerPrefs.SetFloat("UIVolume", uiVol);
    }

    /// <summary>
    /// Load saved volume settings
    /// </summary>
    private void LoadVolumeSettings()
    {
        if (PlayerPrefs.HasKey("SFXVolume"))
        {
            SetSFXVolume(PlayerPrefs.GetFloat("SFXVolume"));
        }

        if (PlayerPrefs.HasKey("MusicVolume"))
        {
            SetMusicVolume(PlayerPrefs.GetFloat("MusicVolume"));
        }

        if (PlayerPrefs.HasKey("UIVolume"))
        {
            SetUIVolume(PlayerPrefs.GetFloat("UIVolume"));
        }
    }
}
using UnityEngine;
using System.Collections;

/// <summary>
/// Manages active power-ups and their effects
/// Singleton pattern for easy access
/// UPDATED: Added IsPiercingActive() for projectile system compatibility
/// </summary>
public class PowerUpManager : MonoBehaviour
{
    public static PowerUpManager Instance { get; private set; }

    [Header("Power-Up Durations")]
    [SerializeField] private float overchargeDuration = 2f;       // Destroy mode
    [SerializeField] private float timeWarpDuration = 2f;         // Slow motion
    [SerializeField] private float scoreMultiplierDuration = 5f;  // Post-launch
    [SerializeField] private float magnetDuration = 3f;           // Post-launch
    [SerializeField] private float shockwaveCooldown = 0.5f;      // Post-launch

    [Header("Effects")]
    [SerializeField] private float timeWarpTimeScale = 0.6f;  // 40% slower (0.6 = 60% speed)
    [SerializeField] private int scoreMultiplier = 2;

    // Active states
    private bool hasShield = false;
    private bool overchargeActive = false;
    private bool timeWarpActive = false;
    private bool scoreMultiplierActive = false;
    private bool magnetActive = false;

    // Events
    public System.Action<PowerUpType, float> OnPowerUpActivated;  // Type, Duration
    public System.Action<PowerUpType> OnPowerUpEnded;
    public System.Action OnShieldUsed;

    void Awake()
    {
        // Singleton
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// Activate a collected power-up
    /// </summary>
    public void ActivatePowerUp(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.ShieldCore:
                ActivateShield();
                break;
            case PowerUpType.Overcharge:
                ActivateOvercharge();
                break;
            case PowerUpType.TimeWarp:
                ActivateTimeWarp();
                break;
            case PowerUpType.ScoreMultiplier:
                ActivateScoreMultiplier();
                break;
            case PowerUpType.Magnet:
                ActivateMagnet();
                break;
            case PowerUpType.Shockwave:
                ActivateShockwave();
                break;
        }
    }

    #region Shield

    private void ActivateShield()
    {
        hasShield = true;
        OnPowerUpActivated?.Invoke(PowerUpType.ShieldCore, 0f); // Permanent until used
        Debug.Log("[PowerUpManager] Shield Core activated!");
    }

    public bool HasShield()
    {
        return hasShield;
    }

    public void UseShield()
    {
        if (hasShield)
        {
            hasShield = false;
            OnShieldUsed?.Invoke();
            OnPowerUpEnded?.Invoke(PowerUpType.ShieldCore);
            Debug.Log("[PowerUpManager] Shield Core used!");
        }
    }

    #endregion

    #region Overcharge (Destroy Mode)

    private void ActivateOvercharge()
    {
        if (overchargeActive)
        {
            StopCoroutine(nameof(OverchargeCoroutine));
        }

        StartCoroutine(OverchargeCoroutine());
    }

    private IEnumerator OverchargeCoroutine()
    {
        overchargeActive = true;
        OnPowerUpActivated?.Invoke(PowerUpType.Overcharge, overchargeDuration);

        Debug.Log("[PowerUpManager] OVERCHARGE! Destroy anything you touch!");

        yield return new WaitForSeconds(overchargeDuration);

        overchargeActive = false;
        OnPowerUpEnded?.Invoke(PowerUpType.Overcharge);

        Debug.Log("[PowerUpManager] Overcharge ended");
    }

    public bool IsOverchargeActive()
    {
        return overchargeActive;
    }

    #endregion

    #region Time Warp

    private void ActivateTimeWarp()
    {
        if (timeWarpActive)
        {
            StopCoroutine(nameof(TimeWarpCoroutine));
        }

        StartCoroutine(TimeWarpCoroutine());
    }

    private IEnumerator TimeWarpCoroutine()
    {
        timeWarpActive = true;
        Time.timeScale = timeWarpTimeScale;
        OnPowerUpActivated?.Invoke(PowerUpType.TimeWarp, timeWarpDuration);

        Debug.Log("[PowerUpManager] Time Warp activated! World slowed 40%");

        // Wait in REAL time (not affected by timeScale)
        yield return new WaitForSecondsRealtime(timeWarpDuration);

        Time.timeScale = 1f;
        timeWarpActive = false;
        OnPowerUpEnded?.Invoke(PowerUpType.TimeWarp);

        Debug.Log("[PowerUpManager] Time Warp ended");
    }

    public bool IsTimeWarpActive()
    {
        return timeWarpActive;
    }

    #endregion

    #region Score Multiplier

    private void ActivateScoreMultiplier()
    {
        if (scoreMultiplierActive)
        {
            StopCoroutine(nameof(ScoreMultiplierCoroutine));
        }

        StartCoroutine(ScoreMultiplierCoroutine());
    }

    private IEnumerator ScoreMultiplierCoroutine()
    {
        scoreMultiplierActive = true;
        OnPowerUpActivated?.Invoke(PowerUpType.ScoreMultiplier, scoreMultiplierDuration);

        Debug.Log("[PowerUpManager] Score Multiplier x2 activated!");

        yield return new WaitForSeconds(scoreMultiplierDuration);

        scoreMultiplierActive = false;
        OnPowerUpEnded?.Invoke(PowerUpType.ScoreMultiplier);

        Debug.Log("[PowerUpManager] Score Multiplier ended");
    }

    public int GetScoreMultiplier()
    {
        return scoreMultiplierActive ? scoreMultiplier : 1;
    }

    #endregion

    #region Magnet

    private void ActivateMagnet()
    {
        if (magnetActive)
        {
            StopCoroutine(nameof(MagnetCoroutine));
        }

        StartCoroutine(MagnetCoroutine());
    }

    private IEnumerator MagnetCoroutine()
    {
        magnetActive = true;
        OnPowerUpActivated?.Invoke(PowerUpType.Magnet, magnetDuration);

        Debug.Log("[PowerUpManager] Magnet activated!");

        yield return new WaitForSeconds(magnetDuration);

        magnetActive = false;
        OnPowerUpEnded?.Invoke(PowerUpType.Magnet);

        Debug.Log("[PowerUpManager] Magnet ended");
    }

    public bool IsMagnetActive()
    {
        return magnetActive;
    }

    #endregion

    #region Shockwave (Post-Launch)

    private void ActivateShockwave()
    {
        // Immediate effect - destroys obstacles in side lanes
        Debug.Log("[PowerUpManager] SHOCKWAVE! Destroying side obstacles!");

        OnPowerUpActivated?.Invoke(PowerUpType.Shockwave, shockwaveCooldown);

        // Find and destroy obstacles in side lanes (not center)
        GameObject[] obstacles = GameObject.FindGameObjectsWithTag("Obstacle");
        foreach (GameObject obstacle in obstacles)
        {
            // Check if obstacle is in side lanes (X position != 0)
            if (Mathf.Abs(obstacle.transform.position.x) > 1f)
            {
                // Spawn explosion effect
                if (ParticleManager.Instance != null)
                {
                    ParticleManager.Instance.SpawnHitExplosion(obstacle.transform.position);
                }

                Destroy(obstacle);
            }
        }

        // Immediate end (it's a pulse, not duration)
        OnPowerUpEnded?.Invoke(PowerUpType.Shockwave);
    }

    #endregion

    #region Piercing (Placeholder for future)

    /// <summary>
    /// Check if Piercing is active
    /// Placeholder - will be implemented with post-launch power-ups
    /// For now always returns false
    /// </summary>
    public bool IsPiercingActive()
    {
        // TODO: Implement full Piercing power-up system
        // This will allow bullets to pass through enemies
        return false;
    }

    #endregion
}
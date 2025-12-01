using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;

/// <summary>
/// Manages UI display for active power-ups
/// Shows icons, timers, and activation feedback
/// </summary>
public class PowerUpUIManager : MonoBehaviour
{
    [Header("UI Panels")]
    [SerializeField] private GameObject shieldPanel;
    [SerializeField] private GameObject overchargePanel;
    [SerializeField] private GameObject timeWarpPanel;

    [Header("Timer Texts")]
    [SerializeField] private TextMeshProUGUI overchargeTimerText;
    [SerializeField] private TextMeshProUGUI timeWarpTimerText;

    [Header("Shield Badge (no timer)")]
    [SerializeField] private GameObject shieldBadge; // Just icon, no timer

    // Active timers
    private Coroutine overchargeTimerCoroutine;
    private Coroutine timeWarpTimerCoroutine;

    void Start()
    {
        // Hide all panels at start
        HideAllPanels();

        // Subscribe to PowerUpManager events
        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.OnPowerUpActivated += ShowPowerUpUI;
            PowerUpManager.Instance.OnPowerUpEnded += HidePowerUpUI;
            PowerUpManager.Instance.OnShieldUsed += OnShieldUsed;
        }

        Debug.Log("[PowerUpUI] Initialized and subscribed to PowerUpManager events");
    }

    void OnDestroy()
    {
        // Unsubscribe from events
        if (PowerUpManager.Instance != null)
        {
            PowerUpManager.Instance.OnPowerUpActivated -= ShowPowerUpUI;
            PowerUpManager.Instance.OnPowerUpEnded -= HidePowerUpUI;
            PowerUpManager.Instance.OnShieldUsed -= OnShieldUsed;
        }
    }

    /// <summary>
    /// Hide all power-up UI panels at start
    /// </summary>
    private void HideAllPanels()
    {
        if (shieldPanel != null) shieldPanel.SetActive(false);
        if (overchargePanel != null) overchargePanel.SetActive(false);
        if (timeWarpPanel != null) timeWarpPanel.SetActive(false);
        if (shieldBadge != null) shieldBadge.SetActive(false);
    }

    /// <summary>
    /// Show UI for activated power-up
    /// Called by PowerUpManager.OnPowerUpActivated event
    /// </summary>
    private void ShowPowerUpUI(PowerUpType type, float duration)
    {
        switch (type)
        {
            case PowerUpType.ShieldCore:
                ShowShield();
                break;

            case PowerUpType.Overcharge:
                ShowOvercharge(duration);
                break;

            case PowerUpType.TimeWarp:
                ShowTimeWarp(duration);
                break;

            // Post-launch power-ups (for future)
            case PowerUpType.ScoreMultiplier:
            case PowerUpType.Magnet:
            case PowerUpType.Shockwave:
                Debug.Log($"[PowerUpUI] {type} UI not implemented yet (post-launch)");
                break;
        }
    }

    /// <summary>
    /// Hide UI for ended power-up
    /// Called by PowerUpManager.OnPowerUpEnded event
    /// </summary>
    private void HidePowerUpUI(PowerUpType type)
    {
        switch (type)
        {
            case PowerUpType.ShieldCore:
                HideShield();
                break;

            case PowerUpType.Overcharge:
                HideOvercharge();
                break;

            case PowerUpType.TimeWarp:
                HideTimeWarp();
                break;
        }
    }

    #region Shield UI

    /// <summary>
    /// Show Shield badge (no timer - permanent until used)
    /// </summary>
    private void ShowShield()
    {
        if (shieldPanel != null)
        {
            shieldPanel.SetActive(true);
        }

        if (shieldBadge != null)
        {
            shieldBadge.SetActive(true);
        }

        Debug.Log("[PowerUpUI] 🛡️ Shield UI shown");
    }

    /// <summary>
    /// Hide Shield badge
    /// </summary>
    private void HideShield()
    {
        if (shieldPanel != null)
        {
            shieldPanel.SetActive(false);
        }

        if (shieldBadge != null)
        {
            shieldBadge.SetActive(false);
        }

        Debug.Log("[PowerUpUI] Shield UI hidden");
    }

    /// <summary>
    /// Called when Shield is used (consumed)
    /// </summary>
    private void OnShieldUsed()
    {
        // Add visual feedback (flash or animation)
        StartCoroutine(ShieldUsedFlash());
    }

    /// <summary>
    /// Flash effect when Shield is used
    /// </summary>
    private IEnumerator ShieldUsedFlash()
    {
        if (shieldBadge == null) yield break;

        // Flash 3 times before hiding
        for (int i = 0; i < 3; i++)
        {
            shieldBadge.SetActive(false);
            yield return new WaitForSeconds(0.1f);
            shieldBadge.SetActive(true);
            yield return new WaitForSeconds(0.1f);
        }

        // Then hide
        HideShield();
    }

    #endregion

    #region Overcharge UI

    /// <summary>
    /// Show Overcharge panel with countdown timer
    /// </summary>
    private void ShowOvercharge(float duration)
    {
        if (overchargePanel != null)
        {
            overchargePanel.SetActive(true);
        }

        // Start countdown timer
        if (overchargeTimerCoroutine != null)
        {
            StopCoroutine(overchargeTimerCoroutine);
        }
        overchargeTimerCoroutine = StartCoroutine(UpdateTimer(overchargeTimerText, duration));

        Debug.Log("[PowerUpUI] ⚡ Overcharge UI shown");
    }

    /// <summary>
    /// Hide Overcharge panel
    /// </summary>
    private void HideOvercharge()
    {
        if (overchargePanel != null)
        {
            overchargePanel.SetActive(false);
        }

        if (overchargeTimerCoroutine != null)
        {
            StopCoroutine(overchargeTimerCoroutine);
        }

        Debug.Log("[PowerUpUI] Overcharge UI hidden");
    }

    #endregion

    #region TimeWarp UI

    /// <summary>
    /// Show TimeWarp panel with countdown timer
    /// </summary>
    private void ShowTimeWarp(float duration)
    {
        if (timeWarpPanel != null)
        {
            timeWarpPanel.SetActive(true);
        }

        // Start countdown timer
        if (timeWarpTimerCoroutine != null)
        {
            StopCoroutine(timeWarpTimerCoroutine);
        }
        timeWarpTimerCoroutine = StartCoroutine(UpdateTimerRealtime(timeWarpTimerText, duration));

        Debug.Log("[PowerUpUI] ⏱️ TimeWarp UI shown");
    }

    /// <summary>
    /// Hide TimeWarp panel
    /// </summary>
    private void HideTimeWarp()
    {
        if (timeWarpPanel != null)
        {
            timeWarpPanel.SetActive(false);
        }

        if (timeWarpTimerCoroutine != null)
        {
            StopCoroutine(timeWarpTimerCoroutine);
        }

        Debug.Log("[PowerUpUI] TimeWarp UI hidden");
    }

    #endregion

    #region Timer Coroutines

    /// <summary>
    /// Update countdown timer (normal time)
    /// </summary>
    private IEnumerator UpdateTimer(TextMeshProUGUI timerText, float duration)
    {
        if (timerText == null) yield break;

        float timeRemaining = duration;

        while (timeRemaining > 0)
        {
            timerText.text = timeRemaining.ToString("F1") + "s";
            yield return null;
            timeRemaining -= Time.deltaTime;
        }

        timerText.text = "0.0s";
    }

    /// <summary>
    /// Update countdown timer (real time - for TimeWarp which affects timeScale)
    /// </summary>
    private IEnumerator UpdateTimerRealtime(TextMeshProUGUI timerText, float duration)
    {
        if (timerText == null) yield break;

        float timeRemaining = duration;

        while (timeRemaining > 0)
        {
            timerText.text = timeRemaining.ToString("F1") + "s";
            yield return null;
            timeRemaining -= Time.unscaledDeltaTime; // Use unscaled time!
        }

        timerText.text = "0.0s";
    }

    #endregion

    /// <summary>
    /// Force hide all (useful for game over or restart)
    /// </summary>
    public void HideAll()
    {
        HideAllPanels();

        if (overchargeTimerCoroutine != null)
        {
            StopCoroutine(overchargeTimerCoroutine);
        }

        if (timeWarpTimerCoroutine != null)
        {
            StopCoroutine(timeWarpTimerCoroutine);
        }
    }
}
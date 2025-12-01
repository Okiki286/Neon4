/// <summary>
/// Enemy type definition
/// Used to differentiate between Safe and Danger enemies
/// </summary>
public enum EnemyType
{
    /// <summary>
    /// Safe enemies (Blue)
    /// - Optional bonus targets
    /// - Pass through without dealing damage
    /// - Award points when killed
    /// - Low HP (typically 1)
    /// </summary>
    Safe,

    /// <summary>
    /// Danger enemies (Red)
    /// - Must-kill threats
    /// - Deal damage to player if they reach Z <= 0
    /// - Award more points when killed
    /// - Higher HP (typically 2-3)
    /// </summary>
    Danger
}
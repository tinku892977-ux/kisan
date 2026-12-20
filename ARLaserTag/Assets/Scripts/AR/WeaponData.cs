/// <summary>
/// Data structure for weapon properties.
/// Holds damage, fire rate, ammo, range, and unlock requirements.
/// </summary>
[CreateAssetMenu(fileName = "NewWeaponData", menuName = "Kisan's Light Arena/Weapon Data")]
public class WeaponData : ScriptableObject
{
    [Header("Weapon Identity")]
    [Tooltip("Display name of the weapon")]
    public string weaponName;

    [Tooltip("Enum value mapping to weapon type")]
    public WeaponType weaponType;

    [Header("Combat Properties")]
    [Tooltip("Damage dealt per hit (base value, before headshot multiplier)")]
    public int damage;

    [Tooltip("Shots per minute - determines fire rate")]
    public float fireRate; // In rounds per minute (RPM)

    [Tooltip("Ammo capacity per magazine/clip")]
    public int ammo;

    [Tooltip("Maximum effective engagement range in meters")]
    public float range;

    [Tooltip("Multiplier for headshot damage (e.g., 2.5 = 250% headshot damage)")]
    public float headshotMultiplier = 2.0f;

    [Tooltip("Minimum player level required to unlock this weapon")]
    public int unlockLevel = 1; // 1 = starts unlocked (Pistol)

    [Header("Visual/Audio")]
    [Tooltip("Optional: muzzle flash prefab reference")]
    public GameObject muzzleFlashPrefab;

    [Tooltip("Optional: shell casing prefab")]
    public GameObject shellCasingPrefab;

    // Cached fire rate in shots per second
    private float fireRatePerSecond;

    // Awake calculates fire rate per second from RPM
    private void OnEnable()
    {
        if (fireRate > 0)
        {
            fireRatePerSecond = fireRate / 60f;
        }
    }

    /// <summary>
    /// Get fire rate in shots per second
    /// </summary>
    /// <returns>Shots per second</returns>
    public float GetFireRatePerSecond()
    {
        return fireRatePerSecond > 0 ? fireRatePerSecond : 0f;
    }

    /// <summary>
    /// Calculate damage after headshot multiplier
    /// </summary>
    /// <param name="isHeadshot">Whether the hit was a headshot</param>
    /// <returns>Final damage value</returns>
    public int GetDamage(bool isHeadshot = false)
    {
        if (isHeadshot && headshotMultiplier > 1f)
        {
            return Mathf.RoundToInt(damage * headshotMultiplier);
        }
        return damage;
    }

    /// <summary>
    /// Check if player meets level requirement to unlock this weapon
    /// </summary>
    /// <param name="playerLevel">Current player level</param>
    /// <returns>true if unlocked or level requirement met</returns>
    public bool IsUnlockedAtLevel(int playerLevel)
    {
        return playerLevel >= unlockLevel;
    }
}
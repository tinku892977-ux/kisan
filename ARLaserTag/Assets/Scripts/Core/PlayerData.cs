/// <summary>
/// Data structure for player state replication.
/// Keeps track of health, ammo, weapon, progression, and items.
/// </summary>
[System.Serializable]
public class PlayerData
{
    // Unique identifier for this player (phone/device ID)
    public string playerId;

    // Display name shown in UI
    public string playerName;

    // Current health points (0-100)
    public int currentHealth;

    // Maximum health points
    public int maxHealth = 100;

    // Current ammo count (varies by weapon type)
    public int currentAmmo;

    // Currently equipped weapon
    public WeaponType currentWeapon;

    // Player level (determines unlocked weapons)
    public int level;

    // Current XP toward next level
    public int xp;

    // Inhalers remaining (2 max, 25 HP each)
    public int inhalersRemaining;

    // Health packs collected (not consumed, spawn on arena)
    public int healthPacksCollected;

    // Weapon unlock status
    public bool isPistolUnlocked = true; // Start with pistol
    public bool isAk47Unlocked = false;
    public bool isShotgunUnlocked = false;
    public bool isSniperUnlocked = false;

    // AI/Behavior flags
    public bool isAlive = true;
    public bool isFrozen = false; // During respawn timer

    // Constructor for easy initialization
    public PlayerData(string id, string name)
    {
        playerId = id;
        playerName = name;
        currentHealth = maxHealth;
        currentAmmo = 15; // Pistol default
        currentWeapon = WeaponType.Pistol;
        level = 1;
        xp = 0;
        inhalersRemaining = 2;
        healthPacksCollected = 0;
    }
}

/// <summary>
/// Enum for weapon types - maps to unlock progression
/// </summary>
public enum WeaponType
{
    Pistol = 0,
    AK47 = 1,
    Shotgun = 2,
    Sniper = 3
}

/// <summary>
/// Enum for item types
/// </summary>
public enum ItemType
{
    HealthPack = 0,
    Inhaler = 1
}
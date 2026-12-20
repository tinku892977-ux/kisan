using UnityEngine;
using System.Collections;

/// <summary>
/// AR Player Controller for Kisan's Light Arena.
/// Handles AR shooting mechanics, weapon switching, and hit effects.
/// Runs locally on each phone; shot validation is authoritative from host (GameManager).
/// Integrates with PlayerData for progression, weapon unlocks, and item management.
/// Optimized for low-end devices - minimal raycasts, 30 FPS cap.
/// </summary>
public class PlayerController : MonoBehaviour
{
    [Header("AR References")]
    [Tooltip("AR Camera reference for raycasting")]
    public Camera arCamera;

    [Tooltip("Maximum engagement range for shooting")]
    public float maxShootRange = 30f;

    [Tooltip("Line of sight raycast mask")]
    public LayerMask shootableLayers = ~0; // Shoot everything by default

    [Tooltip("Prevent shooting while frozen/dead")]
    public bool canShoot = true;

    [Header("Muzzle and Effects")]
    [Tooltip("Muzzle transform for shot origin")]
    public Transform muzzleTransform;

    [Tooltip("Hit effect prefab (impact marker)")
    public GameObject hitEffectPrefab;

    [Tooltip("Muzzle flash effect prefab")]
    public GameObject muzzleFlashPrefab;

    // Player identity
    private string playerId;
    private string playerName;

    // Health state - in sync with GameManager PlayerData
    private int currentHealth;
    private int maxHealth = 100;

    // Item state - in sync with GameManager PlayerData
    private int inhalersRemaining = 2;
    private int healthPacksCollected = 0;

    // Reference to game manager for authoritative operations
    private GameManager gameManager;

    // UI reference
    private UIManager uiManager;

    // Weapon data - initialized from GameManager weapon configuration
    private WeaponData currentWeaponData;

    void Awake()
    {
        // Ensure crosshair is active
        Transform crosshair = transform.Find("Crosshair");
        if (crosshair != null) crosshair.gameObject.SetActive(true);

        // Apply frame rate cap for low-end optimization
        Application.targetFrameRate = 30;
    }

    void Start()
    {
        // Find game manager (singleton)
        gameManager = GameManager.Instance;
        if (gameManager == null)
        {
            Debug.LogError("GameManager not found in scene!");

            // Fallback: initialize with defaults
            gameManager = new GameManager();
        }

        // Find UI manager
        uiManager = FindObjectOfType<UIManager>();
        if (uiManager == null)
        {
            Debug.LogWarning("UIManager not found - using default UI values");
        }

        // Set player identity if not already set (e.g., when joining room later)
        if (string.IsNullOrEmpty(playerId))
        {
            // PlayerId will be set when joining a room via NetworkManager
            // For now, use a default based on this game object
            playerId = "player_" + Time.frameCount;
            playerName = "Player";
        }

        // Initialize health from game manager defaults or player data
        if (gameManager.playerDataDictionary.ContainsKey(playerId))
        {
            PlayerData playerData = gameManager.playerDataDictionary[playerId];
            currentHealth = playerData.currentHealth;
            inhalersRemaining = playerData.inhalerCount;
            healthPacksCollected = playerData.healthPackCount;
        }
        else
        {
            // Default initialization
            currentHealth = maxHealth;
            inhalersRemaining = 2;
            healthPacksCollected = 0;

            // Register player with game manager
            gameManager.InitializePlayer(playerId, playerName);
        }

        // Initialize weapon data from current weapon
        InitializeWeaponData();

        // Update UI
        uiManager?.UpdateHealth(currentHealth, maxHealth);
        uiManager?.UpdateInhalerCount(inhalersRemaining);
        uiManager?.UpdateHealthPackCount(healthPacksCollected);
        uiManager?.UpdateWeaponIcon(currentWeaponIndex);
        uiManager?.UpdateAmmoCount(currentAmmo);
    }

    /// <summary>
    /// Initialize weapon data based on current weapon index from GameManager.
    /// </summary>
    private void InitializeWeaponData()
    {
        // Get current weapon index from player data, default to pistol (0)
        int weaponIndex = 0;
        if (gameManager != null && gameManager.playerDataDictionary.ContainsKey(playerId))
        {
            PlayerData pd = gameManager.playerDataDictionary[playerId];
            weaponIndex = pd.GetCurrentWeaponIndex();
        }

        // Set weapon data based on index
        SetWeaponDataByIndex(weaponIndex);
    }

    /// <summary>
    /// Set weapon data based on weapon index.
    /// </summary>
    /// <param name="weaponIndex">Weapon index (0=Pistol, 1=AK47, 2=Shotgun, 3=Sniper)</param>
    private void SetWeaponDataByIndex(int weaponIndex)
    {
        // Get weapon data from GameManager's progression system
        // Use GameManager's weapon unlock levels configuration
        float damage = 10f;      // Pistol default
        float fireRate = 15f;    // Pistol fire rate (shots per second)
        float range = 50f;       // Pistol range
        float headshotMultiplier = 1.5f; // Default headshot multiplier

        switch (weaponIndex)
        {
            case 0: // Pistol - always unlocked
                damage = 10f;
                fireRate = 15f;
                range = 50f;
                headshotMultiplier = 1.5f;
                currentWeaponData = new WeaponData
                {
                    weaponName = "Pistol",
                    weaponType = WeaponType.Pistol,
                    damage = damage,
                    fireRate = fireRate,
                    range = range,
                    headshotMultiplier = headshotMultiplier,
                    isUnlocked = true
                };
                break;

            case 1: // AK47
                // Check if AK47 is unlocked for this player
                bool ak47Unlocked = false;
                if (gameManager != null && gameManager.playerDataDictionary.ContainsKey(playerId))
                {
                    PlayerData pd = gameManager.playerDataDictionary[playerId];
                    ak47Unlocked = pd.HasWeaponUnlocked(1); // WeaponType.AK47 = 1
                }

                if (ak47Unlocked)
                {
                    damage = 20f;
                    fireRate = 8f;
                    range = 80f;
                    headshotMultiplier = 2.0f;
                }
                else
                {
                    // Fallback to pistol stats if not unlocked
                    damage = 10f;
                    fireRate = 15f;
                    range = 50f;
                    headshotMultiplier = 1.5f;
                }

                currentWeaponData = new WeaponData
                {
                    weaponName = "AK47",
                    weaponType = WeaponType.AK47,
                    damage = damage,
                    fireRate = fireRate,
                    range = range,
                    headshotMultiplier = headshotMultiplier,
                    isUnlocked = ak47Unlocked
                };
                break;

            case 2: // Shotgun
                // Check if Shotgun is unlocked for this player
                bool shotgunUnlocked = false;
                if (gameManager != null && gameManager.playerDataDictionary.ContainsKey(playerId))
                {
                    PlayerData pd = gameManager.playerDataDictionary[playerId];
                    shotgunUnlocked = pd.HasWeaponUnlocked(2); // WeaponType.Shotgun = 2
                }

                if (shotgunUnlocked)
                {
                    damage = 40f; // High damage, close range
                    fireRate = 3f; // Slow fire rate
                    range = 20f; // Short range
                    headshotMultiplier = 1.2f;
                }
                else
                {
                    // Fallback to pistol stats if not unlocked
                    damage = 10f;
                    fireRate = 15f;
                    range = 50f;
                    headshotMultiplier = 1.5f;
                }

                currentWeaponData = new WeaponData
                {
                    weaponName = "Shotgun",
                    weaponType = WeaponType.Shotgun,
                    damage = damage,
                    fireRate = fireRate,
                    range = range,
                    headshotMultiplier = headshotMultiplier,
                    isUnlocked = shotgunUnlocked
                };
                break;

            case 3: // Sniper
                // Check if Sniper is unlocked for this player
                bool sniperUnlocked = false;
                if (gameManager != null && gameManager.playerDataDictionary.ContainsKey(playerId))
                {
                    PlayerData pd = gameManager.playerDataDictionary[playerId];
                    sniperUnlocked = pd.HasWeaponUnlocked(3); // WeaponType.Sniper = 3
                }

                if (sniperUnlocked)
                {
                    damage = 80f; // Very high damage, long range
                    fireRate = 1.5f; // Very slow fire rate
                    range = 200f; // Long range
                    headshotMultiplier = 2.5f;
                }
                else
                {
                    // Fallback to pistol stats if not unlocked
                    damage = 10f;
                    fireRate = 15f;
                    range = 50f;
                    headshotMultiplier = 1.5f;
                }

                currentWeaponData = new WeaponData
                {
                    weaponName = "Sniper",
                    weaponType = WeaponType.Sniper,
                    damage = damage,
                    fireRate = fireRate,
                    range = range,
                    headshotMultiplier = headshotMultiplier,
                    isUnlocked = sniperUnlocked
                };
                break;

            default: // Pistol fallback
                damage = 10f;
                fireRate = 15f;
                range = 50f;
                headshotMultiplier = 1.5f;
                currentWeaponData = new WeaponData
                {
                    weaponName = "Pistol",
                    weaponType = WeaponType.Pistol,
                    damage = damage,
                    fireRate = fireRate,
                    range = range,
                    headshotMultiplier = headshotMultiplier,
                    isUnlocked = true
                };
                break;
        }

        // Update fire rate cooldown based on weapon
        currentFireRate = fireRate;
        shotCooldown = 1f / fireRate;
    }

    /// <summary>
    /// Get current weapon data.
    /// </summary>
    public WeaponData GetCurrentWeaponData()
    {
        return currentWeaponData;
    }

    /// <summary>
    /// Get current weapon index.
    /// </summary>
    public int GetCurrentWeaponIndex()
    {
        if (gameManager != null && gameManager.playerDataDictionary.ContainsKey(playerId))
        {
            PlayerData pd = gameManager.playerDataDictionary[playerId];
            return pd.GetCurrentWeaponIndex();
        }
        return 0; // Default to pistol
    }

    /// <summary>
    /// Switch to a different weapon.
    /// Validates unlock level against player level via GameManager.
    /// </summary>
    /// <param name="weaponIndex">Weapon index to switch to</param>
    /// <returns>true if switch successful, false if weapon locked</returns>
    public bool SwitchWeapon(int weaponIndex)
    {
        // Use GameManager's authoritative switch method
        if (gameManager != null)
        {
            bool success = gameManager.SwitchWeapon(playerId, weaponIndex);
            if (success)
            {
                // Update local state
                SetWeaponDataByIndex(weaponIndex);
                currentWeaponIndex = weaponIndex;

                // Update UI
                uiManager?.UpdateWeaponIcon(weaponIndex);

                Debug.Log($"Switched to weapon index {weaponIndex} ({(weaponIndex == 0 ? "Pistol" : weaponIndex == 1 ? "AK47" : weaponIndex == 2 ? "Shotgun" : "Sniper")})");
                return true;
            }
            else
            {
                // Weapon is locked - could show UI feedback
                Debug.Log($"Weapon locked at index {weaponIndex} - player needs higher level");
                return false;
            }
        }

        return false;
    }

    /// <summary>
    /// Fire the current weapon.
    /// Handles raycast shooting, muzzle flash, and hit detection.
    /// Rate-limited by current weapon's fire rate.
    /// </summary>
    public void Fire()
    {
        if (!canShoot) return;
        if (Time.time < lastFireTime + shotCooldown) return;

        // Get current weapon data
        if (currentWeaponData == null)
        {
            InitializeWeaponData();
        }

        // Check ammo - weapon data has ammo count
        if (currentWeaponData.ammo <= 0) return;

        // Update last fire time for rate limiting
        lastFireTime = Time.time;

        // Decrease ammo
        currentWeaponData.ammo--;
        uiManager?.UpdateAmmoCount(currentWeaponData.ammo);

        // Muzzle flash effect
        if (muzzleFlashPrefab != null)
        {
            GameObject flash = Instantiate(muzzleFlashPrefab, muzzleTransform.position, muzzleTransform.rotation);
            Destroy(flash, 0.1f);
        }

        // Perform the shot (raycast hit detection)
        ProcessShot();

        // Update UI ammo
        uiManager?.UpdateAmmoCount(currentWeaponData.ammo);
    }

    /// <summary>
    /// Execute the shot raycast and handle hit detection.
    /// Server-authoritative damage is applied via GameManager.ApplyDamage().
    /// </summary>
    private void ProcessShot()
    {
        // Perform raycast from muzzle forward
        Ray ray = new Ray(muzzleTransform.position, muzzleTransform.forward);
        RaycastHit hitInfo;

        // Debug ray for editor
        #if UNITY_EDITOR
        Debug.DrawRay(ray.origin, muzzleTransform.forward * maxShootRange, Color.cyan, 0.1f);
        #endif

        // Shoot ray and check for hits
        if (Physics.Raycast(ray, out hitInfo, maxShootRange, shootableLayers))
        {
            // We hit something - check if it's a player
            PlayerHealth targetHealth = hitInfo.collider.GetComponent<PlayerHealth>();
            if (targetHealth != null)
            {
                // Determine if this was a headshot
                bool isHeadshot = IsHeadshot(hitInfo);

                // Apply damage through GameManager (server-authoritative)
                int damage = currentWeaponData.damage;
                if (isHeadshot && currentWeaponData.headshotMultiplier > 1f)
                {
                    damage = Mathf.RoundToInt(currentWeaponData.damage * currentWeaponData.headshotMultiplier);
                }

                // GameManager applies damage authoritatively
                if (gameManager != null)
                {
                    gameManager.ApplyDamage(playerId, damage, isHeadshot);
                }
                else
                {
                    // Fallback: apply damage directly
                    ApplyDamageDirect(playerId, damage, isHeadshot);
                }

                // Show hit effects at impact point
                ShowHitEffects(hitInfo.point, hitInfo.normal);

                // Log the hit
                // Debug.Log($"Player hit! Damage: {damage}, Health: {targetHealth.currentHealth}/{targetHealth.maxHealth}");
            }
            else
            {
                // Hit environment/wall - just show effect, no damage
                ShowHitEffects(hitInfo.point, hitInfo.normal);
                // Debug.Log("Shot hit environment - no player affected");
            }
        }
        else
        {
            // Shot missed everything - just show muzzle flash
            // Debug.Log("Shot missed - no target hit");
        }
    }

    /// <summary>
    /// Simple headshot detection: if hit point is significantly higher than player's center.
    /// </summary>
    /// <param name="hitInfo">The raycast hit information</param>
    /// <returns>true if headshot, false otherwise</returns>
    private bool IsHeadshot(RaycastHit hitInfo)
    {
        // Basic height check - if hit point is above player's y position by a threshold
        if (hitInfo.transform != null)
        {
            float headshotThreshold = 1.5f; // Approximate head height above center
            if (hitInfo.point.y > hitInfo.transform.position.y + headshotThreshold)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Apply damage directly (fallback when GameManager not available).
    /// </summary>
    private void ApplyDamageDirect(string playerId, int damage, bool headshot)
    {
        if (gameManager != null && gameManager.playerDataDictionary.ContainsKey(playerId))
        {
            PlayerData player = gameManager.playerDataDictionary[playerId];

            // Calculate final damage with headshot multiplier
            float multiplier = headshot ? player.headshotMultiplier : 1f;
            int finalDamage = Mathf.RoundToInt(damage * multiplier);

            // Apply damage
            player.currentHealth = Mathf.Max(0, player.currentHealth - finalDamage);

            // Update UI
            uiManager?.UpdateHealth(player.currentHealth, player.maxHealth);

            // Check elimination
            if (player.currentHealth <= 0)
            {
                gameManager.OnPlayerEliminated(playerId);
            }

            Debug.Log($"Direct damage: {finalDamage} to {player.playerName}. Health: {player.currentHealth}");
        }
    }

    /// <summary>
    /// Show hit effects at the impact point.
    /// </summary>
    /// <param name="hitPoint">Position where hit occurred</param>
    /// <param name="hitNormal">Normal direction at hit point</param>
    private void ShowHitEffects(Vector3 hitPoint, Vector3 hitNormal)
    {
        // Instantiate hit effect prefab at impact point
        if (hitEffectPrefab != null)
        {
            GameObject effect = Instantiate(hitEffectPrefab, hitPoint + hitNormal * 0.1f, Quaternion.LookRotation(hitNormal));
            // Auto-destroy after short duration
            Destroy(effect, 0.5f);
        }

        // Could also add impact decal, particle system, etc.
        // For low-end optimization, keeping this minimal
    }

    /// <summary>
    /// Handle inhaler effect (25 HP instant restore).
    /// Called from UIManager or ItemPickup when inhaler is collected.
    /// </summary>
    /// <param name="playerId">Player ID to apply effect to</param>
    public void ApplyInhalerEffect(string playerId)
    {
        if (gameManager != null && gameManager.playerDataDictionary.ContainsKey(playerId))
        {
            PlayerData player = gameManager.playerDataDictionary[playerId];

            // Apply 25 HP restore, cap at maxHealth
            int healAmount = 25;
            player.currentHealth = Mathf.Min(player.maxHealth, player.currentHealth + healAmount);
            player.inhalerCount--;

            // Update UI
            uiManager?.UpdateHealth(player.currentHealth, player.maxHealth);
            uiManager?.UpdateInhalerCount(player.inhalerCount);

            Debug.Log($"Player {player.playerName} used inhaler. Healed +{healAmount} HP. Health: {player.currentHealth}, Inhalers: {player.inhalerCount}");
        }
    }

    /// <summary>
    /// Apply health pack effect (25 HP restore).
    /// Called from UIManager or ItemPickup when health pack is collected.
    /// </summary>
    /// <param name="playerId">Player ID to apply effect to</param>
    public void ApplyHealthPackEffect(string playerId)
    {
        if (gameManager != null && gameManager.playerDataDictionary.ContainsKey(playerId))
        {
            PlayerData player = gameManager.playerDataDictionary[playerId];

            // Apply 25 HP restore, cap at maxHealth
            int healAmount = 25;
            player.currentHealth = Mathf.Min(player.maxHealth, player.currentHealth + healAmount);
            player.healthPackCount--;

            // Update UI
            uiManager?.UpdateHealth(player.currentHealth, player.maxHealth);
            uiManager?.UpdateHealthPackCount(player.healthPackCount);

            Debug.Log($"Player {player.playerName} collected health pack. Healed +{healAmount} HP. Health: {player.currentHealth}, Packs: {player.healthPackCount}");
        }
    }

    // Fire rate management
    [Header("Fire Rate Settings")]
    [Tooltip("Next shot time for rate limiting")]
    private float lastFireTime = 0f;

    [Tooltip("Minimum time between shots")]
    private float shotCooldown = 0.1f;

    // Current ammo count (synced with weapon data)
    [Tooltip("Current ammo count")]
    public int currentAmmo = 30;

    // Current weapon index (local tracking)
    [Tooltip("Current weapon index: 0=Pistol, 1=AK47, 2=Shotgun, 3=Sniper")]
    public int currentWeaponIndex = 0;
}

/// <summary>
/// Weapon data structure storing weapon properties.
/// Used for fire rate, damage, range, and ammo tracking.
/// </summary>
[System.Serializable]
public class WeaponData
{
    [Tooltip("Weapon display name")]
    public string weaponName;

    [Tooltip("Weapon type - maps to unlock progression")]
    public WeaponType weaponType;

    [Tooltip("Damage per shot")]
    public float damage;

    [Tooltip("Fire rate in shots per second")]
    public float fireRate;

    [Tooltip("Maximum engagement range in meters")]
    public float range;

    [Tooltip("Headshot damage multiplier (1.0 = normal, 2.0 = 2x damage)")]
    public float headshotMultiplier = 1.5f;

    [Tooltip("Current ammo count in magazine")]
    public int ammo = 30;

    [Tooltip("Whether this weapon is unlocked for the player")]
    public bool isUnlocked = false;
}
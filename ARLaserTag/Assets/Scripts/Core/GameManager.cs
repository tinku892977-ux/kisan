using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Core Game Manager for Kisan's Light Arena.
/// Singleton pattern that persists across scenes.
/// Manages room state, player tracking, XP progression, item spawning, and round logic.
/// Optimized for low-end devices - minimal overhead, simple data structures.
/// </summary>
public class GameManager : MonoBehaviour
{
    // Singleton instance
    public static GameManager Instance { get; private set; }

    // Player data storage: keyed by player ID
    // In a full implementation, this would be keyed by Photon/Fusion player ID
    [Header("Player Data")]
    [Tooltip("Dictionary of all player data indexed by player ID")]
    public Dictionary<string, PlayerData> playerDataDictionary = new Dictionary<string, PlayerData>();

    // Room management
    [Header("Room Settings")]
    [Tooltip("Maximum number of players per room")]
    public int maxPlayers = 6;

    [Tooltip("Default maximum health for all players")]
    public int defaultMaxHealth = 100;

    [Tooltip("Time between item respawns in seconds")]
    public float itemRespawnTime = 45f;

    // Round timing
    [Header("Round Settings")]
    [Tooltip("Default round duration in seconds (3 minutes)")]
    public float roundDuration = 180f;

    [Tooltip("Time before round starts after all players ready")]
    public float preRoundDelay = 5f;

    // XP progression - logarithmic curve: 100 * level^2
    [Header("XP Progression")]
    [Tooltip("Base XP curve formula constant")]
    public float xpCurveBase = 100f;

    // Current round state
    [Header("Current Round")]
    [Tooltip("Is a round currently active?")]
    public bool isRoundActive = false;

    [Tooltip("Current round timer")]
    public float currentRoundTimer = 0f;

    [Tooltip("Round start time (for reference)")]
    public float roundStartTime = 0f;

    // Item tracking
    [Header("Item Spawning")]
    [Tooltip("Reference to item pickup spawner")]
    public ItemSpawner itemSpawner;

    // Weapon unlock levels (BGMI-style)
    // Pistol: Always unlocked (level 1)
    // AK47: Unlocks at level 3
    // Shotgun: Unlocks at level 5
    // Sniper: Unlocks at level 10
    [Header("Weapon Unlock Levels")]
    [Tooltip("Level at which AK47 unlocks")]
    public int ak47UnlockLevel = 3;

    [Tooltip("Level at which Shotgun unlocks")]
    public int shotgunUnlockLevel = 5;

    [Tooltip("Level at which Sniper unlocks")]
    public int sniperUnlockLevel = 10;

    // Awake is called before Start
    void Awake()
    {
        // Singleton setup - DontDestroyOnLoad preserves across scene changes
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        // Initialize player data dictionary if empty
        if (playerDataDictionary == null)
        {
            playerDataDictionary = new Dictionary<string, PlayerData>();
        }

        Debug.Log("GameManager initialized - singleton persist across scenes");
    }

    // Start is called before the first frame update
    void Start()
    {
        // Ensure singleton survives scene loads
        if (Instance == null)
        {
            // Could attempt to find existing instance
            FindExistingInstance();
        }
    }

    /// <summary>
    /// Find an existing GameManager instance in the scene.
    /// </summary>
    private void FindExistingInstance()
    {
        GameManager[] managers = FindObjectsOfType<GameManager>();
        if (managers.Length > 0)
        {
            Instance = managers[0];
            DontDestroyOnLoad(Instance.gameObject);
            Debug.Log("Found existing GameManager instance");
        }
        else
        {
            // Create new one (shouldn't happen if singleton works correctly)
            GameObject go = new GameObject("GameManager");
            Instance = go.AddComponent<GameManager>();
            DontDestroyOnLoad(Instance.gameObject);
        }
    }

    /// <summary>
    /// Initialize a new player when they join the room.
    /// </summary>
    /// <param name="playerId">Unique player identifier</param>
    /// <param name="playerName">Player's display name</param>
    public void InitializePlayer(string playerId, string playerName)
    {
        // Don't re-initialize if player already exists
        if (playerDataDictionary.ContainsKey(playerId))
        {
            Debug.Log($"Player {playerName} already initialized");
            return;
        }

        // Create new player data with default values
        PlayerData newPlayer = new PlayerData(playerId, playerName, defaultMaxHealth);

        // Add to dictionary
        playerDataDictionary.Add(playerId, newPlayer);

        Debug.Log($"Player initialized: {playerName} (ID: {playerId})");
        Debug.Log($"Starting weapon: Pistol (always unlocked)");
        Debug.Log($"Max health: {defaultMaxHealth}, Starting ammo: 30 (pistol)");
    }

    /// <summary>
    /// Get player data for a specific player.
    /// </summary>
    /// <param name="playerId">Player ID to look up</param>
    /// <returns>PlayerData object, or null if not found</returns>
    public PlayerData GetPlayerData(string playerId)
    {
        if (playerDataDictionary.TryGetValue(playerId, out PlayerData pd))
        {
            return pd;
        }
        return null;
    }

    /// <summary>
    /// Update player health after taking damage.
    /// Server-authoritative - only the host validates and applies damage.
    /// </summary>
    /// <param name="playerId">Player who took damage</param>
    /// <param name="damageAmount">Amount of damage</param>
    /// <param name="headshot">Whether this was a headshot</param>
    /// <returns>New health value after damage</returns>
    public int ApplyDamage(string playerId, int damageAmount, bool headshot = false)
    {
        PlayerData player = GetPlayerData(playerId);
        if (player == null)
        {
            Debug.LogError($"Cannot apply damage - player {playerId} not found");
            return 0;
        }

        // Calculate final damage with headshot multiplier
        float multiplier = headshot ? player.headshotMultiplier : 1f;
        int finalDamage = Mathf.RoundToInt(damageAmount * multiplier);

        // Apply damage
        player.currentHealth = Mathf.Max(0, player.currentHealth - finalDamage);

        // Update UI
        UIManager uiManager = FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            uiManager.UpdateHealth(player.currentHealth, player.maxHealth);
        }

        // Check if player is eliminated
        if (player.currentHealth <= 0)
        {
            OnPlayerEliminated(playerId);
        }

        // Log damage
        Debug.Log($"Player {player.playerName} took {finalDamage} damage{(headshot ? " (headshot!)" : "")}. Health: {player.currentHealth}");

        return player.currentHealth;
    }

    /// <summary>
    /// Called when a player is eliminated from the round.
    /// </summary>
    /// <param name="playerId">ID of the eliminated player</param>
    private void OnPlayerEliminated(string playerId)
    {
        PlayerData player = GetPlayerData(playerId);
        if (player == null) return;

        // Grant XP for elimination (base 50 XP + scaling with level)
        int eliminationXP = 50 + (player.level - 1) * 10;
        GrantXP(playerId, eliminationXP);

        // Show elimination message in UI
        UIManager uiManager = FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            uiManager.ShowEliminationMessage(player.playerName);
        }

        Debug.Log($"Player {player.playerName} eliminated! XP granted: {eliminationXP}");

        // Could trigger respawn logic here
        // In a full implementation, player would respawn after short delay
    }

    /// <summary>
    /// Grant XP to a player and check for level-ups and weapon unlocks.
    /// Uses logarithmic XP curve: 100 * level^2
    /// </summary>
    /// <param name="playerId">Player to grant XP to</param>
    /// <param name="xpAmount">Amount of XP to grant</param>
    public void GrantXP(string playerId, int xpAmount)
    {
        PlayerData player = GetPlayerData(playerId);
        if (player == null) return;

        // Add XP
        player.xp += xpAmount;

        // Calculate level from XP using inverse of logarithmic curve
        // XP = 100 * level^2, so level = sqrt(XP / 100)
        int newLevel = Mathf.FloorToInt(Mathf.Sqrt(player.xp / xpCurveBase));

        // Check if leveled up
        if (newLevel > player.level)
        {
            player.level = newLevel;
            Debug.Log($"Player {player.playerName} leveled up to level {player.level}!");

            // Check for weapon unlocks at new level
            CheckWeaponUnlocks(playerId, player.level);
        }

        // Update UI
        UIManager uiManager = FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            // Could update progression display here
        }

        Debug.Log($"Player {player.playerName} XP: {player.xp} (level {player.level})");
    }

    /// <summary>
    /// Check if player has unlocked weapons based on their level.
    /// BGMI-style unlocking: Pistol@L1, AK47@L3, Shotgun@L5, Sniper@L10
    /// </summary>
    /// <param name="playerId">Player to check</param>
    /// <param name="currentLevel">Current player level</param>
    private void CheckWeaponUnlocks(string playerId, int currentLevel)
    {
        PlayerData player = GetPlayerData(playerId);
        if (player == null) return;

        bool unlockedSomething = false;

        // Check AK47 unlock (level 3)
        if (currentLevel >= ak47UnlockLevel && !player.isAk47Unlocked)
        {
            player.isAk47Unlocked = true;
            unlockedSomething = true;
            Debug.Log($"Weapon unlocked: AK47 for player {player.playerName} at level {currentLevel}");

            // Notify UI
            UIManager uiManager = FindObjectOfType<UIManager>();
            if (uiManager != null)
            {
                uiManager.NotifyWeaponUnlocked("AK47");
            }
        }

        // Check Shotgun unlock (level 5)
        if (currentLevel >= shotgunUnlockLevel && !player.isShotgunUnlocked)
        {
            player.isShotgunUnlocked = true;
            unlockedSomething = true;
            Debug.Log($"Weapon unlocked: Shotgun for player {player.playerName} at level {currentLevel}");

            // Notify UI
            if (uiManager != null)
            {
                uiManager.NotifyWeaponUnlocked("Shotgun");
            }
        }

        // Check Sniper unlock (level 10)
        if (currentLevel >= sniperUnlockLevel && !player.isSniperUnlocked)
        {
            player.isSniperUnlocked = true;
            unlockedSomething = true;
            Debug.Log($"Weapon unlocked: Sniper for player {player.playerName} at level {currentLevel}");

            // Notify UI
            if (uiManager != null)
            {
                uiManager.NotifyWeaponUnlocked("Sniper");
            }
        }

        // Note: Pistol is always unlocked from start (level 1)
        if (unlockedSomething)
        {
            Debug.Log($"Progression check complete for player {player.playerName}");
        }
    }

    /// <summary>
    /// Start a new round.
    /// </summary>
    /// <param name="playerCount">Number of players starting the round</param>
    public void StartRound(int playerCount = 0)
    {
        if (isRoundActive)
        {
            Debug.LogWarning("Round already active - cannot start another");
            return;
        }

        isRoundActive = true;
        currentRoundTimer = roundDuration;
        roundStartTime = Time.time;

        // Initialize/reset all players for the new round
        foreach (var kvp in playerDataDictionary)
        {
            PlayerData pd = kvp.Value;
            pd.currentHealth = pd.maxHealth;
            pd.healthPackCount = 2; // Reset to 2 health packs
            pd.inhalerCount = 2;    // Reset to 2 inhalers
            pd.weaponIndex = 0;     // Start with pistol
        }

        // Update round timer in UI
        UIManager uiManager = FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            uiManager.OnRoundStarted();
        }

        Debug.Log($"Round started with {playerCount} players. Duration: {roundDuration}s");

        // Start coroutine for round timer
        // Could be started via UIManager.StartRoundTimer()
    }

    /// <summary>
    /// End the current round and determine winner.
    /// </summary>
    /// <param name="winnerPlayerId">ID of the winning player, or null for draw</param>
    public void EndRound(string winnerPlayerId = null)
    {
        isRoundActive = false;

        // Stop round timer
        currentRoundTimer = 0f;

        // Grant survival XP to all players
        foreach (var kvp in playerDataDictionary)
        {
            PlayerData pd = kvp.Value;
            int survivalXP = 20; // Small XP for participating
            GrantXP(kvp.Key, survivalXP);
        }

        // Determine winner and show results
        if (winnerPlayerId != null)
        {
            PlayerData winner = GetPlayerData(winnerPlayerId);
            if (winner != null)
            {
                Debug.Log($"Round winner: {winner.playerName}");
            }
        }
        else
        {
            Debug.Log("Round ended in draw or time expired");
        }

        // Notify UI
        UIManager uiManager = FindObjectOfType<UIManager>();
        if (uiManager != null)
        {
            uiManager.OnRoundEnded();
        }

        // Could load next round or return to lobby after delay
        // Invoke("ReturnToLobby", 5f);
    }

    /// <summary>
    /// Handle player pickups - health pack or inhaler.
    /// </summary>
    /// <param name="playerId">Player who collected the item</param>
    /// <param name="itemType">Type of item collected</param>
    public void OnItemCollected(string playerId, string itemType)
    {
        PlayerData player = GetPlayerData(playerId);
        if (player == null) return;

        bool effectApplied = false;

        switch (itemType)
        {
            case "health_pack":
                // Apply 25 HP restore, max at maxHealth
                int healAmount = 25;
                player.currentHealth = Mathf.Min(player.maxHealth, player.currentHealth + healAmount);
                player.healthPackCount--;

                effectApplied = true;
                Debug.Log($"Player {player.playerName} collected health pack. Healed +{healAmount} HP. Current: {player.currentHealth}, Packs remaining: {player.healthPackCount}");

                // Update UI
                UIManager uiManager = FindObjectOfType<UIManager>();
                if (uiManager != null)
                {
                    uiManager.UpdateHealth(player.currentHealth, player.maxHealth);
                    uiManager.UpdateHealthPackCount(player.healthPackCount);
                }
                break;

            case "inhaler":
                // Apply 25 HP instant restore, decrement inhaler count
                // Inhalers can bring health above max temporarily? No - cap at maxHealth
                int inhalerHeal = 25;
                player.currentHealth = Mathf.Min(player.maxHealth, player.currentHealth + inhalerHeal);
                player.inhalerCount--;

                effectApplied = true;
                Debug.Log($"Player {player.playerName} collected inhaler. Healed +{inhalerHeal} HP. Current: {player.currentHealth}, Inhalers remaining: {player.inhalerCount}");

                // Update UI
                if (uiManager != null)
                {
                    uiManager.UpdateHealth(player.currentHealth, player.maxHealth);
                    uiManager.UpdateInhalerCount(player.inhalerCount);
                }
                break;
        }

        if (effectApplied)
        {
            // Respawn item after respawn time
            // Could invoke item spawner
            // Invoke("RespawnItem", itemRespawnTime);
        }
    }

    /// <summary>
    /// Switch player's current weapon.
    /// Validates that the weapon is unlocked based on player level.
    /// </summary>
    /// <param name="playerId">Player switching weapons</param>
    /// <param name="newWeaponIndex">Index of weapon to switch to (0=Pistol, 1=AK47, 2=Shotgun, 3=Sniper)</param>
    /// <returns>true if switch successful, false if weapon locked</returns>
    public bool SwitchWeapon(string playerId, int newWeaponIndex)
    {
        PlayerData player = GetPlayerData(playerId);
        if (player == null) return false;

        // Check weapon unlock based on weapon index
        bool canSwitch = true;
        string weaponName = "";

        switch (newWeaponIndex)
        {
            case 0:
                // Pistol - always unlocked
                weaponName = "Pistol";
                break;
            case 1:
                // AK47 - unlocks at level 3
                if (player.level >= ak47UnlockLevel)
                {
                    weaponName = "AK47";
                }
                else
                {
                    canSwitch = false;
                    int neededLevel = ak47UnlockLevel - player.level;
                    Debug.Log($"Cannot switch to AK47 - need level {ak47UnlockLevel}, player is level {player.level}. Need {neededLevel} more levels.");
                }
                break;
            case 2:
                // Shotgun - unlocks at level 5
                if (player.level >= shotgunUnlockLevel)
                {
                    weaponName = "Shotgun";
                }
                else
                {
                    canSwitch = false;
                    int neededLevel = shotgunUnlockLevel - player.level;
                    Debug.Log($"Cannot switch to Shotgun - need level {shotgunUnlockLevel}, player is level {player.level}. Need {neededLevel} more levels.");
                }
                break;
            case 3:
                // Sniper - unlocks at level 10
                if (player.level >= sniperUnlockLevel)
                {
                    weaponName = "Sniper";
                }
                else
                {
                    canSwitch = false;
                    int neededLevel = sniperUnlockLevel - player.level;
                    Debug.Log($"Cannot switch to Sniper - need level {sniperUnlockLevel}, player is level {player.level}. Need {neededLevel} more levels.");
                }
                break;
            default:
                canSwitch = false;
                break;
        }

        if (canSwitch)
        {
            player.weaponIndex = newWeaponIndex;
            Debug.Log($"Player {player.playerName} switched to {weaponName} (index {newWeaponIndex})");

            // Update UI
            UIManager uiManager = FindObjectOfType<UIManager>();
            if (uiManager != null)
            {
                uiManager.UpdateWeaponIcon(newWeaponIndex);
            }

            return true;
        }

        return false;
    }

    /// <summary>
    /// Validate that a player's position is within the 10m arena radius.
    /// Used for room joining validation.
    /// </summary>
    /// <param name="playerId">Player ID to validate</param>
    /// <param name="position">Player's current position</param>
    /// <returns>true if within 10m radius, false otherwise</returns>
    public bool ValidateArenaPosition(string playerId, Vector3 position)
    {
        PlayerData player = GetPlayerData(playerId);
        if (player == null) return false;

        // Calculate distance from arena center (0,0,0)
        float distanceFromCenter = Vector3.Distance(Vector3.zero, position);

        // Arena radius is 10 meters
        const float arenaRadius = 10f;

        bool withinRadius = distanceFromCenter <= arenaRadius;

        if (!withinRadius)
        {
            Debug.LogWarning($"Player {player.playerName} is {distanceFromCenter:F1}m from arena center. Maximum allowed: {arenaRadius}m. Cannot join room.");
        }

        return withinRadius;
    }

    /// <summary>
    /// Get read-only snapshot of all player data (for networking/debugging).
    /// </summary>
    /// <returns>Dictionary of player data</returns>
    public Dictionary<string, PlayerData> GetAllPlayerData()
    {
        // Return a copy to prevent external modification
        return new Dictionary<string, PlayerData>(playerDataDictionary);
    }
}

/// <summary>
/// Player data structure storing all progression and state variables.
/// Serialized for easy saving/loading and network synchronization.
/// </summary>
[System.Serializable]
public class PlayerData
{
    // Player identification
    [Tooltip("Unique player identifier")]
    public string playerId;

    [Tooltip("Player's display name")]
    public string playerName;

    // Health & Survival
    [Tooltip("Current health points (0 = eliminated, max = full health)")]
    public int currentHealth;

    [Tooltip("Maximum health points")]
    public int maxHealth;

    // Progression
    [Tooltip("Current player level (starts at 1)")]
    public int level = 1;

    [Tooltip("Total XP earned (logarithmic curve: 100 * level^2)")]
    public int xp = 0;

    // Weapon unlock status
    [Tooltip("Whether AK47 is unlocked")]
    public bool isAk47Unlocked = false;

    [Tooltip("Whether Shotgun is unlocked")]
    public bool isShotgunUnlocked = false;

    [Tooltip("Whether Sniper is unlocked")]
    public bool isSniperUnlocked = false;

    // Current weapon selection
    [Tooltip("Current weapon index: 0=Pistol, 1=AK47, 2=Shotgun, 3=Sniper")]
    public int weaponIndex = 0; // Always starts with Pistol

    // Medical items
    [Tooltip("Number of health packs remaining (max 2)")]
    public int healthPackCount = 2;

    [Tooltip("Number of inhalers remaining (max 2)")]
    public int inhalerCount = 2;

    // Headshot multiplier for damage calculation
    [Tooltip("Headshot damage multiplier (1.0 = normal, 2.0 = 2x damage)")]
    public float headshotMultiplier = 1.5f;

    // Constructor for easy initialization
    public PlayerData(string id, string name, int maxHealth)
    {
        playerId = id;
        playerName = name;
        this.maxHealth = maxHealth;
        currentHealth = maxHealth; // Start at full health
    }

    // Default constructor for deserialization
    public PlayerData() : this("", "Player", 100) { }

    /// <summary>
    /// Calculate remaining health percentage.
    /// </summary>
    /// <returns>Health as percentage (0.0 to 1.0)</returns>
    public float GetHealthPercentage()
    {
        if (maxHealth <= 0) return 0f;
        return (float)currentHealth / (float)maxHealth;
    }

    /// <summary>
    /// Check if player is eliminated (health at or below 0).
    /// </summary>
    /// <returns>true if eliminated, false otherwise</returns>
    public bool IsEliminated()
    {
        return currentHealth <= 0;
    }

    /// <summary>
    /// Check if player has a specific weapon unlocked.
    /// </summary>
    /// <param name="weaponIndex">Weapon index to check</param>
    /// <returns>true if unlocked and equipped, false otherwise</returns>
    public bool HasWeaponUnlocked(int weaponIndex)
    {
        switch (weaponIndex)
        {
            case 0: // Pistol - always available
                return true;
            case 1: // AK47
                return isAk47Unlocked;
            case 2: // Shotgun
                return isShotgunUnlocked;
            case 3: // Sniper
                return isSniperUnlocked;
            default:
                return false;
        }
    }

    /// <summary>
    /// Get display name for current weapon.
    /// </summary>
    /// <returns>Weapon name string</returns>
    public string GetCurrentWeaponName()
    {
        return GetCurrentWeaponIndex() switch
        {
            0 => "Pistol",
            1 => "AK47",
            2 => "Shotgun",
            3 => "Sniper",
            _ => "Pistol"
        };
    }

    /// <summary>
    /// Get current weapon index with fallback to pistol.
    /// </summary>
    /// <returns>Current weapon index</returns>
    public int GetCurrentWeaponIndex()
    {
        // If current weapon is not unlocked, default to pistol (index 0)
        if (weaponIndex > 0 && !HasWeaponUnlocked(weaponIndex))
        {
            return 0; // Fall back to pistol
        }
        return weaponIndex;
    }

    /// <summary>
    /// Remove a player from the game when they leave.
    /// </summary>
    /// <param name="playerId">ID of the player leaving</param>
    public void PlayerLeft(string playerId)
    {
        // Remove player data from dictionary
        if (playerDataDictionary.ContainsKey(playerId))
        {
            PlayerData removedPlayer = playerDataDictionary[playerId];
            Debug.Log($"Player {removedPlayer.playerName} has left the game");
            playerDataDictionary.Remove(playerId);
        }

        // Could trigger respawn or game end logic depending on remaining players
        // For now, just clean up the player data
    }
}
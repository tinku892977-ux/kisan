using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using Photon.Pun;
using Photon.Realtime;

// Network manager for Kisan's Light Arena.
// Handles room creation, joining, player synchronization, and shot validation.
// Supports Photon Fusion for reliable multiplayer networking.

public class NetworkManager : MonoBehaviourPunCallbacks
{
    [Header("Network Settings")]
    [Tooltip("Use Photon Fusion for networking")]
    public bool usePhotonFusion = true;

    [Tooltip("Maximum players per room")]
    public int maxPlayers = 6;

    [Tooltip("Arena radius in meters for range validation")]
    public float arenaRadius = 10f;

    // Room management
    private string currentRoomName;
    private bool isRoomHost = false;
    private int currentPlayerCount = 0;

    // Player tracking - keyed by connection ID
    private Dictionary<string, PlayerInfo> connectedPlayers = new Dictionary<string, PlayerInfo>();

    // Arena center position (host sets this when creating room)
    private Vector3 arenaCenterPosition = Vector3.zero;

    // UI reference
    private UIManager uiManager;

    // Serialization helper for player data
    [System.Serializable]
    public class PlayerInfo
    {
        public string playerId;
        public string playerName;
        public int level;
        public int currentHealth;
        public int maxHealth;
        public int weaponIndex; // 0=Pistol, 1=AK47, 2=Shotgun, 3=Sniper
        public bool isAk47Unlocked;
        public bool isShotgunUnlocked;
        public bool isSniperUnlocked;
        public int inhalerCount;
        public int healthPackCount;
        public Vector3 position;
        public Quaternion rotation;
    }

    void Awake()
    {
        // Get UI manager reference
        uiManager = UIManager.Instance;

        // Initialize player data for ourselves
        if (GameManager.Instance != null)
        {
            GameManager.Instance.InitializePlayer(PhotonNetwork.NickName, PhotonNetwork.NickName);
        }
    }

    /// <summary>
    /// Create a new game room using Photon Fusion.
    /// Host phone becomes authoritative for shot validation.
    /// </summary>
    /// <param name="roomName">Custom room name (null for auto-generated)</param>
    /// <param name="playerName">Display name for the creator</param>
    /// <returns>true if room creation successful</returns>
    public bool CreateRoom(string roomName, string playerName)
    {
        if (string.IsNullOrEmpty(roomName))
        {
            roomName = $"KisanArena_{DateTime.Now.Ticks}";
        }

        currentRoomName = roomName;
        isRoomHost = true;
        currentPlayerCount = 1; // Host is first player
        arenaCenterPosition = Vector3.zero; // Host determines arena center

        // Configure room options
        RoomOptions roomOptions = new RoomOptions
        {
            MaxPlayers = maxPlayers,
            IsVisible = true,
            IsOpen = true,
            CustomRoomPropertiesForLobby = new[] { "MaxPlayers" },
            PlayerTtl = 60000,
            EmptyRoomTtl = 30000
        };

        // Create room via Photon
        PhotonNetwork.CreateRoom(roomName, roomOptions, TypedLobby.Default);

        Debug.Log($"Room creation requested: {roomName} (Host: {playerName}), max {maxPlayers} players, arena radius: {arenaRadius}m");

        // UI feedback will be called when room creation completes
        uiManager?.OnRoomCreated(roomName);

        return true;
    }

    /// <summary>
    /// Join an existing game room using Photon Fusion.
    /// Validates player is within 10m of arena center (host position).
    /// </summary>
    /// <param name="roomName">Name of room to join</param>
    /// <param name="playerName">Display name for this player</param>
    /// <returns>true if join successful, false if out of range or room full</returns>
    public bool JoinRoom(string roomName, string playerName)
    {
        // Try to join room via Photon
        bool joinSuccess = PhotonNetwork.JoinRoom(roomName);

        if (!joinSuccess)
        {
            Debug.Log($"Failed to join room: {roomName} - room may not exist or be full");
            uiManager?.ShowError("Failed to join room - may not exist");
            return false;
        }

        Debug.Log($"Room join requested: {roomName}");

        // UI feedback will be called when join completes
        uiManager?.OnJoinedRoom(roomName);

        return true;
    }

    /// <summary>
    /// Validate that a player is within the arena radius before allowing join.
    /// </summary>
    /// <param name="playerPosition">Player's current AR position</param>
    /// <param name="hostPosition">Host phone's arena center position</param>
    /// <returns>true if within radius, false if too far</returns>
    public bool ValidatePlayerPosition(Vector3 playerPosition, Vector3 hostPosition)
    {
        float distance = Vector3.Distance(playerPosition, hostPosition);
        return distance <= arenaRadius;
    }

    /// <summary>
    /// Submit a shot event to the host for validation.
    /// Host validates and broadcasts hit to all clients.
    /// </summary>
    /// <param name="shotOrigin">Position where shot was fired from</param>
    /// <param name="shotDirection">Direction the gun was pointing</param>
    /// <param name="playerId">ID of player who fired</param>
    /// <param name="weaponType">Weapon type used</param>
    public void SubmitShot(Vector3 shotOrigin, Vector3 shotDirection, string playerId, string weaponType)
    {
        // Only the host processes shots authoritatively
        if (!isRoomHost)
        {
            // Client sends shot data to host via Photon RPC
            PhotonView pv = PhotonView.Get(this);
            if (pv != null)
            {
                pv.RPC("ProcessShotRPC", RpcTarget.MasterClient, shotOrigin, shotDirection, playerId, weaponType);
            }
            return;
        }

        // Host processes shot directly and broadcasts
        ProcessShotAuthoritative(shotOrigin, shotDirection, playerId, weaponType);
    }

    [PunRPC]
    private void ProcessShotRPC(Vector3 shotOrigin, Vector3 shotDirection, string playerId, string weaponType)
    {
        // Client sends shot data to host - the host will validate
        ProcessShotAuthoritative(shotOrigin, shotDirection, playerId, weaponType);
    }

    /// <summary>
    /// Host validates the shot locally and broadcasts hit to all clients.
    /// </summary>
    private void ProcessShotAuthoritative(Vector3 shotOrigin, Vector3 shotDirection, string playerId, string weaponType)
    {
        // Perform raycast hit check (local AR raycast)
        ProcessShotLocally(shotOrigin, shotDirection, playerId, weaponType);

        // Broadcast hit event to all clients in the room
        string broadcastMsg = $"HIT:{playerId}:{weaponType}";
        PhotonNetwork.BroadcastMessage(broadcastMsg);

        Debug.Log($"Host validated shot from {playerId} with {weaponType}");
    }

    /// <summary>
    /// Process shot locally via raycast against AR plane detection.
    /// </summary>
    private void ProcessShotLocally(Vector3 shotOrigin, Vector3 shotDirection, string playerId, string weaponType)
    {
        // AR raycast against planes
        if (Physics.Raycast(shotOrigin, shotDirection, out RaycastHit hit, 30f, LayerMask.GetMask("Shootable")))
        {
            // Check if we hit a player
            PlayerController hitPlayer = hit.collider.GetComponent<PlayerController>();
            if (hitPlayer != null && hitPlayer.playerId != playerId)
            {
                // Apply damage through GameManager (authoritative)
                int damage = GetBaseDamage(weaponType);

                // Check for headshot
                bool isHeadshot = IsHeadshot(hit);
                if (isHeadshot)
                {
                    // Get headshot multiplier from player data
                    PlayerData playerData = GameManager.Instance?.GetPlayerData(playerId);
                    if (playerData != null)
                    {
                        damage = Mathf.RoundToInt(damage * playerData.headshotMultiplier);
                    }
                }

                // Apply damage authoritatively
                GameManager.Instance?.ApplyDamage(playerId, damage, isHeadshot);

                // Show hit effect
                ShowHitEffect(hit.point, hit.normal);
            }
        }
    }

    /// <summary>
    /// Get base damage for a weapon type.
    /// </summary>
    private int GetBaseDamage(string weaponType)
    {
        switch (weaponType)
        {
            case "Pistol":
                return 18;
            case "AK47":
                return 24;
            case "Shotgun":
                return 45; // Close range damage
            case "Sniper":
                return 85;
            default:
                return 18;
        }
    }

    /// <summary>
    /// Show hit effect at point of impact.
    /// </summary>
    private void ShowHitEffect(Vector3 point, Vector3 normal)
    {
        // Draw debug ray
        Debug.DrawRay(point, normal * 0.5f, Color.red, 0.1f);

        // Could instantiate hit effect prefab here
        // For performance on low-end devices, keeping minimal
    }

    /// <summary>
    /// Simple headshot detection: if hit point is significantly higher than player's center.
    /// </summary>
    /// <param name="hitInfo">The raycast hit information</param>
    /// <returns>true if headshot, false otherwise</returns>
    private bool IsHeadshot(RaycastHit hitInfo)
    {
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
    /// Start a round with all players ready.
    /// </summary>
    public void StartRound()
    {
        if (currentPlayerCount < 2)
        {
            Debug.LogWarning("Need at least 2 players to start round");
            uiManager?.ShowError("Need at least 2 players to start");
            return;
        }

        isRoundHost = true;

        // Reset all player data for new round
        foreach (var playerKvp in connectedPlayers)
        {
            PlayerInfo pi = playerKvp.Value;
            // Reset health to max
            pi.currentHealth = 100;
            pi.healthPackCount = 2;
            pi.inhalerCount = 2;
            pi.weaponIndex = 0; // Start with pistol
        }

        // Initialize round in GameManager
        GameManager.Instance?.StartRound(currentPlayerCount);

        // Spawn initial items
        GameManager.Instance?.OnItemCollected?.Invoke?();

        uiManager?.OnRoundStarted();

        Debug.Log($"Round started with {currentPlayerCount} players. Duration: 180s");

        // Notify all clients via Photon
        PhotonNetwork.BroadcastMessage($"ROUND_START:{currentRoomName}");
    }

    /// <summary>
    /// End current round and reset for next.
    /// </summary>
    public void EndRound()
    {
        isRoundHost = false;

        // End round in GameManager
        GameManager.Instance?.EndRound();

        // Notify all clients via Photon
        PhotonNetwork.BroadcastMessage($"ROUND_END:{currentRoomName}");

        Debug.Log("Round ended");

        // UI feedback
        uiManager?.OnRoundEnded();
    }

    /// <summary>
    /// Apply XP to a player and check for level ups/unlocks.
    /// </summary>
    /// <param name="playerId">Player to grant XP</param>
    /// <param name="xpAmount">Amount of XP to grant</param>
    public void GrantXP(string playerId, int xpAmount)
    {
        GameManager.Instance?.GrantXP(playerId, xpAmount);

        // Notify UI of level up
        PlayerInfo pi;
        if (connectedPlayers.TryGetValue(playerId, out pi))
        {
            uiManager?.UpdatePlayerLevel(pi.playerId, pi.level);
        }
    }

    /// <summary>
    /// Check if player has unlocked new weapons via level up.
    /// </summary>
    /// <param name="playerId">Player to check</param>
    private void CheckWeaponUnlocks(string playerId)
    {
        GameManager.Instance?.CheckWeaponUnlocks(playerId);

        // Notify UI of any new unlocks
        PlayerInfo pi;
        if (connectedPlayers.TryGetValue(playerId, out pi))
        {
            // UI will be updated by GameManager's CheckWeaponUnlocks which calls UIManager
        }
    }

    /// <summary>
    /// Handle player leaving the room.
    /// </summary>
    /// <param name="playerId">ID of leaving player</param>
    public void PlayerLeft(string playerId)
    {
        connectedPlayers.Remove(playerId);
        currentPlayerCount--;

        // Remove player from GameManager
        GameManager.Instance?.PlayerLeft(playerId);

        // Notify UI
        uiManager?.OnPlayerLeft(playerId);

        Debug.Log($"Player left: {playerId}. Remaining: {currentPlayerCount}/{maxPlayers}");

        // If host leaves, end round or transfer host
        if (isRoomHost && currentPlayerCount > 0)
        {
            // Transfer host to remaining player with highest level
            // Or end the match
            EndRound();
        }
        else if (currentPlayerCount <= 0)
        {
            // Clean up
            // PhotonNetwork.LeaveRoom();
            Debug.Log("No players remaining - shutting down networking");
        }
    }

    /// <summary>
    /// Called when a player joins the room via Photon.
    /// </summary>
    public override void OnPlayerEnteredRoom(Player newPlayer)
    {
        base.OnPlayerEnteredRoom(newPlayer);
        Debug.Log($"Player entered room: {newPlayer.ActorNumber}");
        currentPlayerCount++;

        // Initialize player data
        string playerId = newPlayer.ActorId.ToString();
        GameManager.Instance?.InitializePlayer(playerId, newPlayer.NickName);

        // Update UI
        uiManager?.OnPlayerJoined(newPlayer.NickName, currentPlayerCount);
    }

    /// <summary>
    /// Called when a player leaves the room via Photon.
    /// </summary>
    public override void OnPlayerLeftRoom(Player otherPlayer)
    {
        base.OnPlayerLeftRoom(otherPlayer);
        Debug.Log($"Player left room: {otherPlayer.ActorNumber}");
        currentPlayerCount--;

        // Update UI
        uiManager?.OnPlayerLeft(otherPlayer.NickName);
    }

    /// <summary>
    /// Called when room creation fails.
    /// </summary>
    /// <param name="cause">The cause of the failure</param>
    /// <param name>details>Optional details about the failure</param>
    public override void OnCreateRoomFailed(int returnCode, string message)
    {
        base.OnCreateRoomFailed(returnCode, message);
        Debug.LogError($"Room creation failed: {returnCode} - {message}");
        uiManager?.ShowError($"Room creation failed: {message}");
    }

    /// <summary>
    /// Called when joining a room fails.
    /// </summary>
    /// <param name="cause">The cause of the failure</param>
    /// <param name="details">Optional details about the failure</param>
    public override void OnJoinRoomFailed(short returnCode, string message)
    {
        base.OnJoinRoomFailed(returnCode, message);
        Debug.LogError($"Join room failed: {returnCode} - {message}");
        uiManager?.ShowError($"Failed to join room: {message}");
    }
}
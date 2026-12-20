using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

/// <summary>
/// Main Menu handler for Kisan's Light Arena.
/// Handles Play, Settings, and Progression buttons.
/// Optimized for low-end devices - simple UI, minimal loading.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Header("Menu References")]
    [Tooltip("Canvas reference for this menu")]
    public Canvas mainMenuCanvas;

    [Tooltip("Play button UI element")]
    public Button playButton;

    [Tooltip("Settings button UI element")]
    public Button settingsButton;

    [Tooltip("Progression button UI element")]
    public Button progressionButton;

    [Tooltip("Quit button UI element")]
    public Button quitButton;

    // UI panels
    [Header("Panels")]
    [Tooltip("Lobby creation/joining panel")]
    public GameObject lobbyPanel;

    [Tooltip("Main menu panel")]
    public GameObject mainMenuPanel;

    // Network manager reference
    private NetworkManager networkManager;

    // Game manager reference
    private GameManager gameManager;

    void Awake()
    {
        // Get references
        networkManager = FindObjectOfType<NetworkManager>();
        gameManager = FindObjectOfType<GameManager>();

        // Add button listeners
        if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
        if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
        if (progressionButton != null) progressionButton.onClick.AddListener(OnProgressionClicked);
        if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
    }

    void Start()
    {
        // Initialize UI state
        InitializeUIState();

        // Ensure canvas is set correctly
        if (mainMenuCanvas != null) mainMenuCanvas.sortingOrder = 100;
    }

    /// <summary>
    /// Set up initial UI state - show main menu, hide lobby.
    /// </summary>
    private void InitializeUIState()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
        if (lobbyPanel != null) lobbyPanel.SetActive(false);

        // Enable play button if we have at least 2 players capacity
        if (playButton != null) playButton.interactable = true;
    }

    /// <summary>
    /// Called when Play button is clicked.
    /// Transitions to lobby creation/joining screen.
    /// </summary>
    public void OnPlayClicked()
    {
        // Hide main menu
        if (mainMenuPanel != null) mainMenuPanel.SetActive(false);

        // Show lobby panel
        if (lobbyPanel != null) lobbyPanel.SetActive(true);

        // Initialize lobby UI
        InitializeLobbyUI();
    }

    /// <summary>
    /// Called when Settings button is clicked.
    /// Could open settings panel or quality slider.
    /// </summary>
    public void OnSettingsClicked()
    {
        Debug.Log("Settings clicked - opening quality/settings panel");
        // TODO: Open quality/settings panel
        // For now, just log and could Application.OpenURL("unity://settings")
    }

    /// <summary>
    /// Called when Progression button is clicked.
    /// Shows player's level, XP, unlocked weapons.
    /// </summary>
    public void OnProgressionClicked()
    {
        Debug.Log("Progression clicked - showing player stats");

        // Check if game manager exists and has player data
        if (gameManager != null && gameManager.playerDataDictionary != null)
        {
            // Find the first player's data (in a multiplayer setup, we'd identify the local player)
            foreach (var kvp in gameManager.playerDataDictionary)
            {
                PlayerData pd = kvp.Value;
                Debug.Log($"Player Level: {pd.level}, XP: {pd.xp}/{CalculateXPForNextLevel(pd.level)}");
                Debug.Log($"Weapons unlocked: AK47={pd.isAk47Unlocked}, Shotgun={pd.isShotgunUnlocked}, Sniper={pd.isSniperUnlocked}");
                break; // Just show first player's stats
            }
        }
        else
        {
            Debug.Log("No game manager or player data available - showing default progression");
            // Show default progression info
            ShowDefaultProgression();
        }
    }

    /// <summary>
    /// Calculate XP required for next level (logarithmic curve).
    /// </summary>
    private int CalculateXPForNextLevel(int currentLevel)
    {
        return 100 * currentLevel * currentLevel;
    }

    /// <summary>
    /// Show default progression info when no player data exists.
    /// </summary>
    private void ShowDefaultProgression()
    {
        Debug.Log("=== Kisan's Light Arena Progression ===");
        Debug.Log("Starting Weapon: Pistol (always unlocked)");
        Debug.Log("Weapon Unlock Path:");
        Debug.Log("  Level 3: AK47 unlocked");
        Debug.Log("  Level 5: Shotgun unlocked");
        Debug.Log("  Level 10: Sniper unlocked");
        Debug.Log("XP Formula: 100 * Level^2 (logarithmic curve)");
        Debug.Log("Earn XP by playing matches, dealing damage, and winning rounds");
    }

    /// <summary>
    /// Called when Quit button is clicked.
    /// Quits the application.
    /// </summary>
    public void OnQuitClicked()
    {
        Debug.Log("Quit selected - closing application");

        // Platform-specific quit
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    /// <summary>
    /// Initialize the lobby UI with room creation/joining options.
    /// </summary>
    private void InitializeLobbyUI()
    {
        // Setup room creation fields
        // TODO: Connect to actual network manager fields

        // For now, just enable room creation buttons
        // In a full build, this would connect to Photon/Fuson room creation

        // Example: Create room immediately for testing
        // CreateRoomDirect();
    }

    /// <summary>
    /// Create a room immediately (for testing/demo purposes).
    /// </summary>
    private void CreateRoomDirect()
    {
        if (networkManager != null)
        {
            // Generate room name with timestamp
            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string roomName = $"KisanArena_{timestamp}";

            // Create the room via network manager
            networkManager.CreateRoom(roomName, $"Player_{Random.Range(100, 999)}");

            // Transition to in-game UI
            TransitionToGame();
        }
        else
        {
            Debug.LogError("NetworkManager not found - cannot create room");
        }
    }

    /// <summary>
    /// Transition from lobby to in-game scene/state.
    /// </summary>
    private void TransitionToGame()
    {
        // TODO: Load actual game scene or transition UI
        // SceneManager.LoadScene("ARGameScene");

        Debug.Log("Transitioning to game...");

        // For now, just hide lobby and show HUD elements
        if (lobbyPanel != null) lobbyPanel.SetActive(false);

        // Could enable HUD canvas here
        // UIManager.Instance?.OnRoundStarted();
    }

    /// <summary>
    /// Join a room by name.
    /// </summary>
    /// <param name="roomName">Name of room to join</param>
    public void JoinRoomByName(string roomName)
    {
        if (networkManager != null)
        {
            // Validate player is within 10m of arena center (host position)
            // In a real implementation, this would check GPS/WiFi triangulation
            bool withinRange = ValidateRoomAccess(roomName);

            if (withinRange)
            {
                networkManager.JoinRoom(roomName, $"Player_{Random.Range(100, 999)}");
                TransitionToGame();
            }
            else
            {
                // Show vibration/alert that player is too far
                Debug.LogWarning("Player is outside the 10m arena radius. Cannot join room.");
                // TODO: Play vibration, show error message
            }
        }
        else
        {
            Debug.LogError("NetworkManager not found - cannot join room");
        }
    }

    /// <summary>
    /// Validate that a player can join a room (distance check).
    /// </summary>
    /// <param name="roomName">Room name to validate for</param>
    /// <returns>true if player can join, false if too far</returns>
    private bool ValidateRoomAccess(string roomName)
    {
        // Placeholder - in real implementation, this would:
        // 1. Get host phone's arena position
        // 2. Get player's current position
        // 3. Calculate distance
        // 4. Return true if <= 10m, false otherwise

        // For demo purposes, always allow joining
        return true;
    }
}
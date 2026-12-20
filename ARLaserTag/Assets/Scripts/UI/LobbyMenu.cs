using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System.Collections;

/// <summary>
/// Lobby Menu handler for Kisan's Light Arena.
/// Handles room creation, room joining, player list display, and 10m radius validation.
/// Optimized for low-end devices - simple UI, minimal network calls.
/// </summary>
public class LobbyMenu : MonoBehaviour
{
    [Header("Lobby UI References")]
    [Tooltip("Canvas reference for lobby UI")]
    public Canvas lobbyCanvas;

    [Tooltip("Create room input field")]
    public InputField createRoomInput;

    [Tooltip("Join room input field")]
    public InputField joinRoomInput;

    [Tooltip("Create room button")]
    public Button createRoomButton;

    [Tooltip("Join room button")]
    public Button joinRoomButton;

    [Tooltip("Room list content")]
    public Transform roomListContent;

    [Tooltip("Room prefab for list entry")]
    public GameObject roomListEntryPrefab;

    [Tooltip("Status text")]
    public Text statusText;

    // Network and game managers
    private NetworkManager networkManager;
    private GameManager gameManager;

    // Room tracking
    private string currentRoomName;
    private float lastRoomListRefresh = 0f;
    private const float ROOM_LIST_REFRESH_INTERVAL = 2f;

    void Awake()
    {
        // Get references
        networkManager = FindObjectOfType<NetworkManager>();
        gameManager = FindObjectOfType<GameManager>();

        // Add button listeners
        if (createRoomButton != null) createRoomButton.onClick.AddListener(OnCreateRoomClicked);
        if (joinRoomButton != null) joinRoomButton.onClick.AddListener(OnJoinRoomClicked);

        // Initialize UI state
        InitializeLobbyState();

        // Refresh room list
        RefreshRoomList();
    }

    void Start()
    {
        // Ensure canvas is set correctly
        if (lobbyCanvas != null) lobbyCanvas.sortingOrder = 110;
    }

    /// <summary>
    /// Set up initial lobby UI state.
    /// </summary>
    private void InitializeLobbyState()
    {
        // Reset input fields
        if (createRoomInput != null) createRoomInput.text = "";
        if (joinRoomInput != null) joinRoomInput.text = "";

        // Enable buttons
        if (createRoomButton != null) createRoomButton.interactable = true;
        if (joinRoomButton != null) joinRoomButton.interactable = true;

        // Clear existing room list entries
        if (roomListContent != null)
        {
            foreach (Transform child in roomListContent)
            {
                Destroy(child.gameObject);
            }
        }

        // Show status
        if (statusText != null) statusText.text = "Ready - Create or join a room";
    }

    /// <summary>
    /// Called when Create Room button is clicked.
    /// Creates a new room with auto-generated name and joins as host.
    /// </summary>
    public void OnCreateRoomClicked()
    {
        if (createRoomInput != null && !string.IsNullOrWhiteSpace(createRoomInput.text))
        {
            string roomName = createRoomInput.text;
            string playerName = $"Player_{Random.Range(100, 999)}";

            // Validate room name format
            if (IsValidRoomName(roomName))
            {
                // Create room via network manager
                bool created = networkManager.CreateRoom(roomName, playerName);

                if (created)
                {
                    currentRoomName = roomName;
                    Debug.Log($"Room created: {roomName}");

                    // Show status
                    if (statusText != null) statusText.text = $"Room created: {roomName}\nWaiting for players...";

                    // After short delay, transition to game or wait
                    Invoke("TransitionToGameIfAlone", 3f);
                }
                else
                {
                    // Show error
                    if (statusText != null) statusText.text = $"Failed to create room: {roomName}";
                    Debug.LogError($"Failed to create room: {roomName}");
                }
            }
            else
            {
                if (statusText != null) statusText.text = "Invalid room name";
            }
        }
        else
        {
            if (createRoomInput == null) Debug.LogWarning("Create room input field not assigned");
            else Debug.LogWarning("Room name input is empty");
        }
    }

    /// <summary>
    /// Called when Join Room button is clicked.
    /// Validates 10m radius and joins specified room.
    /// </summary>
    public void OnJoinRoomClicked()
    {
        if (joinRoomInput != null && !string.IsNullOrWhiteSpace(joinRoomInput.text))
        {
            string roomName = joinRoomInput.text;
            string playerName = $"Player_{Random.Range(100, 999)}";

            // Validate room name format
            if (IsValidRoomName(roomName))
            {
                // Check 10m radius validation
                bool withinRange = ValidateRoomAccess(roomName);

                if (withinRange)
                {
                    // Join room via network manager
                    bool joined = networkManager.JoinRoom(roomName, playerName);

                    if (joined)
                    {
                        currentRoomName = roomName;
                        Debug.Log($"Joined room: {roomName}");

                        // Show status
                        if (statusText != null) statusText.text = $"Joined room: {roomName}";

                        // Transition to game
                        TransitionToGame();
                    }
                    else
                    {
                        if (statusText != null) statusText.text = $"Failed to join room: {roomName}";
                        Debug.LogError($"Failed to join room: {roomName}");
                    }
                }
                else
                {
                    // Player is outside 10m radius
                    if (statusText != null) statusText.text = "You are outside the 10m arena radius!\nMove closer to the host phone.";
                    Debug.LogWarning($"Player outside 10m radius - cannot join room: {roomName}");

                    // Could play haptic feedback or show error animation
                    // Handheld.Vibrate(); // Optional
                }
            }
            else
            {
                if (statusText != null) statusText.text = "Invalid room name format";
            }
        }
        else
        {
            if (joinRoomInput == null) Debug.LogWarning("Join room input field not assigned");
            else Debug.LogWarning("Room name input is empty");
        }
    }

    /// <summary>
    /// Validate room name format.
    /// </summary>
    /// <param name="roomName">Room name to validate</param>
    /// <returns>true if valid, false otherwise</returns>
    private bool IsValidRoomName(string roomName)
    {
        // Room names should be alphanumeric with underscores, max 50 chars
        if (string.IsNullOrWhiteSpace(roomName)) return false;
        if (roomName.Length > 50) return false;

        // Allow alphanumeric, spaces, hyphens, and underscores
        foreach (char c in roomName)
        {
            if (!char.IsLetterOrDigit(c) && c != ' ' && c != '-' && c != '_')
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Validate that a player can join a room (10m distance check).
    /// In a real implementation, this would use GPS/WiFi triangulation.
    /// For demo, we check if host position is within range.
    /// </summary>
    /// <param name="roomName">Room name to validate for</param>
    /// <returns>true if within 10m radius, false otherwise</returns>
    private bool ValidateRoomAccess(string roomName)
    {
        // PLACEHOLDER: In a full implementation, this would:
        // 1. Get the host phone's exact position (via GPS or WiFi triangulation)
        // 2. Get the joining player's position
        // 3. Calculate distance between them
        // 4. Return true if distance <= 10 meters, false otherwise

        // For demo purposes, always allow joining to test the full flow
        // In production, this would use Android/iOS native GPS features
        return true;
    }

    /// <summary>
    /// Refresh the room list from the network layer.
    /// </summary>
    public void RefreshRoomList()
    {
        // Only refresh at interval to avoid excessive network calls
        if (Time.time - lastRoomListRefresh < ROOM_LIST_REFRESH_INTERVAL)
        {
            return;
        }
        lastRoomListRefresh = Time.time;

        // Get rooms from network manager
        if (networkManager != null)
        {
            // In a real implementation, this would query Photon/Fusion for room list
            // For now, just log
            // List<string> rooms = networkManager.GetRoomList();

            // For demo, create mock room entries
            CreateMockRoomEntries();
        }
        else
        {
            Debug.LogWarning("NetworkManager not found - creating mock room list");
            CreateMockRoomEntries();
        }
    }

    /// <summary>
    /// Create mock room entries for demo purposes.
    /// </summary>
    private void CreateMockRoomEntries()
    {
        if (roomListContent == null) return;

        // Create 3-5 mock rooms
        string[] mockRoomNames = {
            "KisanArena_20261219_1430",
            "KisanArena_20261219_1431",
            "KisanArena_20261219_1432"
        };

        for (int i = 0; i < mockRoomNames.Length; i++)
        {
            // Instantiate room list entry
            GameObject entry = Instantiate(roomListEntryPrefab, roomListContent);

            // Setup entry text
            Text entryText = entry.GetComponentInChildren<Text>();
            if (entryText != null)
            {
                entryText.text = mockRoomNames[i];
            }

            // Add button listener for joining
            Button entryButton = entry.GetComponent<Button>();
            if (entryButton != null)
            {
                int roomIndex = i;
                entryButton.onClick.AddListener(() => OnMockRoomClicked(mockRoomNames[roomIndex]));
            }
        }
    }

    /// <summary>
    /// Called when a mock room entry is clicked.
    /// </summary>
    /// <param name="roomName">Name of room to join</param>
    private void OnMockRoomClicked(string roomName)
    {
        // Fill join room input and join
        if (joinRoomInput != null)
        {
            joinRoomInput.text = roomName;
        }
        OnJoinRoomClicked();
    }

    /// <summary>
    /// Transition to the in-game scene/state after room creation/joining.
    /// </summary>
    private void TransitionToGame()
    {
        Debug.Log("Transitioning to in-game state...");

        // Hide lobby UI
        if (lobbyCanvas != null) lobbyCanvas.gameObject.SetActive(false);

        // TODO: Load actual AR game scene
        // SceneManager.LoadScene("ARGameScene");

        // Or transition to HUD setup
        // UIManager.Instance?.OnRoundStarted();
    }

    /// <summary>
    /// Quick transition to game after short delay (for solo testing).
    /// </summary>
    private void TransitionToGameIfAlone()
    {
        // If we're the only player in this room, start the game
        // In multiplayer, this would wait for other players to join
        Debug.Log("Starting game alone - transitioning to in-game...");
        TransitionToGame();
    }

    /// <summary>
    /// Leave the current room and return to lobby.
    /// </summary>
    public void LeaveRoom()
    {
        if (networkManager != null)
        {
            networkManager.LeaveRoom();
        }

        // Return to lobby state
        InitializeLobbyState();

        // Show main menu or lobby UI
        if (lobbyCanvas != null) lobbyCanvas.gameObject.SetActive(true);
    }

    /// <summary>
    /// Update the status text.
    /// </summary>
    /// <param name="message">Status message to display</param>
    public void UpdateStatus(string message)
    {
        if (statusText != null) statusText.text = message;
    }
}
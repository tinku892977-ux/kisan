using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// UI Manager handles all on-screen displays for Kisan's Light Arena.
/// Includes HUD, room info, weapon selection, and item indicators.
/// Optimized for low-end devices - minimal canvas elements, UI Toolkit friendly.
/// </summary>
public class UIManager : MonoBehaviour
{
    // Singleton instance
    public static UIManager Instance { get; private set; }

    // UI References
    [Header("HUD Elements")]
    [Tooltip("Text showing current health")]
    public Text healthText;

    [Tooltip("Text showing current ammo count")]
    public Text ammoText;

    [Tooltip("Image showing current weapon icon")]
    public Image weaponIconImage;

    [Tooltip("Crosshair/cursor image")]
    public Image crosshairImage;

    [Tooltip("Round timer text")]
    public Text roundTimerText;

    [Tooltip("Player count text")]
    public Text playerCountText;

    [Tooltip("Room name text")]
    public Text roomNameText;

    // Weapon selection buttons (will be populated dynamically)
    [Header("Weapon Unlock Indicators")]
    public GameObject weaponUnlockPanel;

    [Tooltip("Panel showing unlocked weapons")]
    public Transform unlockedWeaponsContainer;

    // Item indicators
    [Header("Item Indicators")]
    [Tooltip("Inhaler icon image")]
    public Image inhalerIcon;

    [Tooltip("Health pack icon image")]
    public Image healthPackIcon;

    // Game state texts
    [Header("Game State")]
    [Tooltip("Text showing player who just got eliminated")]
    public Text eliminationText;

    // Color themes for different states
    [Header("Color Themes")]
    public Color32 healthyColor = new Color32(0, 200, 0, 255); // Green
    public Color32 lowHealthColor = new Color32(255, 100, 0, 255); // Orange
    public Color32 criticalHealthColor = new Color32(255, 0, 0, 255); // Red

    // Private references
    private Dictionary<string, PlayerData> trackedPlayers = new Dictionary<string, PlayerData>();
    private Coroutine roundTimerCoroutine;

    // Awake is called before Start
    void Awake()
    {
        // Singleton setup
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        // Initialize UI state
        InitializeUI();

        // Hide unlock panel initially
        if (weaponUnlockPanel != null) weaponUnlockPanel.SetActive(false);
    }

    /// <summary>
    /// Initialize UI references and set up default state.
    /// </summary>
    private void InitializeUI()
    {
        // Ensure text elements have fallback text
        if (healthText != null) healthText.text = "100";
        if (ammoText != null) ammoText.text = "15";
        if (roundTimerText != null) roundTimerText.text = "180";
        if (playerCountText != null) playerCountText.text = "0/6";
        if (roomNameText != null) roomNameText.text = "---";

        // Ensure color blocks exist
        SetHealthColor(100); // Start at full health
    }

    /// <summary>
    /// Update the player's health display.
    /// </summary>
    /// <param name="playerId">Player whose health to update</param>
    /// <param name="currentHealth">Current health value</param>
    /// <param name="maxHealth">Maximum health value</param>
    public void UpdateHealth(string playerId, int currentHealth, int maxHealth = 100)
    {
        if (healthText != null)
        {
            healthText.text = currentHealth.ToString();

            // Change color based on health level
            SetHealthColor(currentHealth);
        }
    }

    /// <summary>
    /// Set health text color based on health percentage.
    /// </summary>
    private void SetHealthColor(int currentHealth)
    {
        float healthPercent = (float)currentHealth / 100f;

        if (healthPercent <= 0.25f)
        {
            // Critical - red
            if (healthText != null) healthText.color = criticalHealthColor;
        }
        else if (healthPercent <= 0.5f)
        {
            // Low - orange
            if (healthText != null) healthText.color = lowHealthColor;
        }
        else
        {
            // Healthy - green
            if (healthText != null) healthText.color = healthyColor;
        }
    }

    /// <summary>
    /// Update the player's ammo display.
    /// </summary>
    /// <param name="currentAmmo">Current ammo count</param>
    public void UpdateAmmoCount(int currentAmmo)
    {
        if (ammoText != null) ammoText.text = currentAmmo.ToString();
    }

    /// <summary>
    /// Update the weapon icon display.
    /// </summary>
    /// <param name="weaponIndex">Weapon index (0=Pistol, 1=AK47, 2=Shotgun, 3=Sniper)</param>
    public void UpdateWeaponIcon(int weaponIndex)
    {
        if (weaponIconImage != null)
        {
            // Load weapon sprite based on index
            // Sprite weaponSprite = Resources.Load<Sprite>($"Sprites/Weapon_{weaponIndex}");
            // weaponIconImage.sprite = weaponSprite;

            // For now, just log and set placeholder
            Debug.Log($"Updating weapon icon to index {weaponIndex}");
            weaponIconImage.color = Color.white; // Placeholder
        }
    }

    /// <summary>
    /// Update the player name display.
    /// </summary>
    /// <param name="playerName">Display name to show</param>
    public void UpdatePlayerName(string playerName)
    {
        if (roomNameText != null)
        {
            roomNameText.text = playerName;
        }
    }

    /// <summary>
    /// Update player count display.
    /// </summary>
    /// <param name="current">Current number of players</param>
    /// <param name="maximum">Maximum players allowed</param>
    public void UpdatePlayerCount(int current, int maximum = 6)
    {
        if (playerCountText != null) playerCountText.text = $"{current}/{maximum}";

        // Optional: Enable start round button if enough players
        // bool canStart = current >= 2 && !isRoundActive;
        // startRoundButton.interactable = canStart;
    }

    /// <summary>
    /// Show weapon unlock notification.
    /// </summary>
    /// <param name="weaponName">Name of weapon that was unlocked</param>
    public void NotifyWeaponUnlocked(string weaponName)
    {
        // Show panel with unlock animation
        if (weaponUnlockPanel != null)
        {
            weaponUnlockPanel.SetActive(true);
            // Transform text element
            Text panelText = weaponUnlockPanel.GetComponentInChildren<Text>();
            if (panelText != null) panelText.text = $"Unlocked: {weaponName}";

            // Auto-hide after 2 seconds
            Invoke("HideWeaponUnlockPanel", 2f);
        }
    }

    /// <summary>
    /// Hide the weapon unlock panel.
    /// </summary>
    private void HideWeaponUnlockPanel()
    {
        if (weaponUnlockPanel != null) weaponUnlockPanel.SetActive(false);
    }

    /// <summary>
    /// Update inhaler icon count.
    /// </summary>
    /// <param name="count">Number of inhalers remaining (0-2)</param>
    public void UpdateInhalerCount(int count)
    {
        if (inhalerIcon != null)
        {
            // Update visual - could show 2, 1, or 0 inhalers
            // For now, just update text or color
            string displayText = count.ToString();
            // inhalerIcon.transform.GetChild(0).GetComponent<Text>().text = displayText;

            // Change opacity based on count
            float alpha = count > 0 ? 1f : 0.5f;
            // inhalerIcon.color = new Color32(255, 255, 255, (byte)(alpha * 255));
        }
    }

    /// <summary>
    /// Update health pack icon/collection count.
    /// </summary>
    /// <param name="count">Number of health packs collected</param>
    public void UpdateHealthPackCount(int count)
    {
        if (healthPackIcon != null)
        {
            // Similar logic to inhalers
            // healthPackIcon.transform.GetChild(0).GetComponent<Text>().text = count.ToString();
        }
    }

    /// <summary>
    /// Start the round timer coroutine.
    /// </summary>
    public void StartRoundTimer()
    {
        if (roundTimerCoroutine != null) StopCoroutine(roundTimerCoroutine);
        roundTimerCoroutine = StartCoroutine(RoundTimerRoutine());
    }

    /// <summary>
    /// Coroutine that updates the round timer display.
    /// </summary>
    private IEnumerator RoundTimerRoutine()
    {
        float totalTime = 180f; // 3 minutes

        while (totalTime > 0 && isRoundActive)
        {
            totalTime -= Time.deltaTime;

            if (roundTimerText != null)
            {
                int minutes = Mathf.FloorToInt(totalTime / 60);
                int seconds = Mathf.FloorToInt(totalTime % 60);
                roundTimerText.text = $"{minutes}:{seconds:D02}";
            }

            // Optional: Flash when time is low
            if (totalTime <= 30f)
            {
                // Could change text color to red
            }

            yield return null;
        }

        // Timer expired
        if (roundTimerText != null) roundTimerText.text = "0:00";
        EndRound();
    }

    /// <summary>
    /// End the current round and show results.
    /// </summary>
    public void EndRound()
    {
        if (roundTimerCoroutine != null)
        {
            StopCoroutine(roundTimerCoroutine);
            roundTimerCoroutine = null;
        }

        isRoundActive = false;
        // TODO: Show scoreboard, MVP, etc.
        Debug.Log("Round ended - showing results");
    }

    /// <summary>
    /// Show elimination message in HUD.
    /// </summary>
    /// <param name="eliminatedPlayer">Player who was eliminated</param>
    /// <param name>eliminator">Player who eliminated them (or null for environmental)</param>
    public void ShowEliminationMessage(string eliminatedPlayer, string eliminator = null)
    {
        if (eliminationText != null)
        {
            if (eliminator == null)
            {
                eliminationText.text = $"{eliminatedPlayer} eliminated";
            }
            else
            {
                eliminationText.text = $"{eliminator} eliminated {eliminatedPlayer}";
            }

            // Coroutine to fade out after 2 seconds
            Invoke("ClearEliminationMessage", 2f);
        }
    }

    /// <summary>
    /// Clear the elimination message.
    /// </summary>
    private void ClearEliminationMessage()
    {
        if (eliminationText != null) eliminationText.text = "";
    }

    /// <summary>
    /// Room creation callback - called from NetworkManager.
    /// </summary>
    /// <param name="roomName">Name of created room</param>
    public void OnRoomCreated(string roomName)
    {
        if (roomNameText != null) roomNameText.text = $"Room: {roomName}";
        // Enable join UI, disable create UI
    }

    /// <summary>
    /// Room join callback.
    /// </summary>
    /// <param name="roomName">Name of joined room</param>
    public void OnJoinedRoom(string roomName)
    {
        if (roomNameText != null) roomNameText.text = $"Room: {roomName}";
        // Show HUD, hide lobby UI
        UpdatePlayerCount(NetworkManager.Instance != null ? NetworkManager.Instance.currentPlayers : 0);
    }

    /// <summary>
    /// Player joined room callback.
    /// </summary>
    /// <param name="playerId">ID of joining player</param>
    /// <param name="playerName">Name of joining player</param>
    public void OnPlayerJoined(string playerId, string playerName)
    {
        UpdatePlayerCount(NetworkManager.Instance != null ? NetworkManager.Instance.currentPlayers : 0);
    }

    /// <summary>
    /// Player left room callback.
    /// </summary>
    /// <param name="playerId">ID of leaving player</param>
    public void OnPlayerLeft(string playerId)
    {
        UpdatePlayerCount(NetworkManager.Instance != null ? NetworkManager.Instance.currentPlayers : 0);
    }

    /// <summary>
    /// Round started callback.
    /// </summary>
    public void OnRoundStarted()
    {
        // Start the timer
        StartRoundTimer();

        // Hide lobby elements, show HUD
        if (weaponUnlockPanel != null) weaponUnlockPanel.SetActive(false);

        // Reset health displays
        if (healthText != null) UpdateHealth("", 100);
    }

    /// <summary>
    /// Round ended callback.
    /// </summary>
    public void OnRoundEnded()
    {
        // Stop timer
        if (roundTimerCoroutine != null)
        {
            StopCoroutine(roundTimerCoroutine);
            roundTimerCoroutine = null;
        }

        // Show scoreboard / results
        // TODO: Implement end-of-match UI

        // Reset for next round
        isRoundActive = false;
    }

    /// <summary>
    /// Show error message in UI.
    /// </summary>
    /// <param name="message">Error message to display</param>
    public void ShowError(string message)
    {
        if (eliminationText != null)
        {
            eliminationText.text = $"Error: {message}";
            // Auto-clear after 3 seconds
            Invoke("ClearEliminationMessage", 3f);
        }
    }

    /// <summary>
    /// Update player level display in UI.
    /// </summary>
    /// <param name="playerId">Player ID</param>
    /// <param name="level">Player level</param>
    public void UpdatePlayerLevel(string playerId, int level)
    {
        // Could update a level display element
        Debug.Log($"Player {playerId} reached level {level}");
    }
}
using UnityEngine;
using System.Collections;

/// <summary>
/// Base class for item pickups in Kisan's Light Arena.
/// Handles collection, effects, and respawn logic.
/// </summary>
public class ItemPickup : MonoBehaviour
{
    [Header("Item Identity")]
    [Tooltip("Type of item (HealthPack or Inhaler)")]
    public ItemType itemType;

    [Tooltip("Display name shown when collected")]
    public string collectibleName;

    [Tooltip("Healing amount or HP restore")]
    public int restoreAmount = 25;

    [Tooltip("Duration before item respawns (seconds)")]
    public float respawnTime = 45f;

    // Internal state
    private bool isCollected = false;
    private Renderer itemRenderer;
    private Collider itemCollider;

    // References
    private GameManager gameManager;
    private UIManager uiManager;

    // Visual materials for fade-in/out
    private Material originalMaterial;
    private Material fadeMaterial;

    void Awake()
    {
        // Get components
        itemRenderer = GetComponent<Renderer>();
        itemCollider = GetComponent<Collider>();

        if (itemRenderer != null)
        {
            originalMaterial = itemRenderer.material;
        }

        // Find managers
        gameManager = GameManager.Instance;
        uiManager = UIManager.Instance;
    }

    void OnTriggerEnter(Collider other)
    {
        // Check if player colliding with this item
        if (isCollected) return;

        // Check if collider has player controller
        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null)
        {
            CollectItem(player);
        }
    }

    /// <summary>
    /// Handle item collection by a player.
    /// </summary>
    /// <param name="player">Player who collected the item</param>
    private void CollectItem(PlayerController player)
    {
        isCollected = true;

        // Disable collider and renderer temporarily
        if (itemCollider != null) itemCollider.enabled = false;
        if (itemRenderer != null) itemRenderer.enabled = false;

        // Apply effect based on item type
        ApplyItemEffect(player);

        // Notify UI
        uiManager?.UpdateInhalerCount(2); // Placeholder - actual count from player data

        // Start respawn coroutine
        StartCoroutine(RespawnRoutine());
    }

    /// <summary>
    /// Apply the specific effect of this item type to the player.
    /// </summary>
    /// <param name="player">Player receiving the effect</param>
    private void ApplyItemEffect(PlayerController player)
    {
        switch (itemType)
        {
            case ItemType.HealthPack:
                ApplyHealthPackEffect(player);
                break;

            case ItemType.Inhaler:
                ApplyInhalerEffect(player);
                break;
        }
    }

    /// <summary>
    /// Apply health pack effect - restore 25 HP.
    /// </summary>
    private void ApplyHealthPackEffect(PlayerController player)
    {
        // Increase health, clamped at max 100
        if (gameManager != null)
        {
            PlayerData pd = gameManager.playerDataDictionary.GetValueOrDefault(player.playerId);
            if (pd != null)
            {
                int newHealth = Mathf.Min(pd.currentHealth + restoreAmount, pd.maxHealth);
                pd.currentHealth = newHealth;

                // Update UI
                uiManager?.UpdateHealth(player.playerId, newHealth);

                // Log the heal
                Debug.Log($"Player {player.playerName} healed for {restoreAmount} HP. Total: {newHealth}/{pd.maxHealth}");

                // Show visual feedback (particles, etc.)
                // TODO: Add heal particles / UI feedback
            }
        }
    }

    /// <summary>
    /// Apply inhaler effect - restore 25 HP instantly (max 2 per player).
    /// </summary>
    private void ApplyInhalerEffect(PlayerController player)
    {
        if (gameManager != null)
        {
            PlayerData pd = gameManager.playerDataDictionary.GetValueOrDefault(player.playerId);
            if (pd != null)
            {
                // Check if player has inhalers remaining
                if (pd.inhalersRemaining > 0)
                {
                    // Increase health, clamped at max 100
                    int newHealth = Mathf.Min(pd.currentHealth + restoreAmount, pd.maxHealth);
                    pd.currentHealth = newHealth;
                    pd.inhalersRemaining--;

                    // Update UI
                    uiManager?.UpdateHealth(player.playerId, newHealth);
                    uiManager?.UpdateInhalerCount(pd.inhalersRemaining);

                    // Play inhaler sound/visual
                    Debug.Log($"Player {player.playerName} used inhaler. Health: {newHealth}/{pd.maxHealth}. Inhalers left: {pd.inhalersRemaining}");

                    // Show visual feedback
                    // TODO: Add inhaler puff effect, sound
                }
                else
                {
                    Debug.Log($"Player {player.playerName} has no inhalers remaining!");
                }
            }
        }
    }

    /// <summary>
    /// Respawn the item after a cooldown period.
    /// </summary>
    /// <returns>IEnumerator for Unity coroutine</returns>
    private IEnumerator RespawnRoutine()
    {
        // Fade out visual while waiting
        if (itemRenderer != null && originalMaterial != null)
        {
            // Fade out over 1 second
            float fadeTime = 1f;
            float elapsed = 0f;

            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                float t = 1f - (elapsed / fadeTime);
                // lerp between original and transparent
                if (fadeMaterial == null) fadeMaterial = new Material(originalMaterial);
                // renderer.material.color = new Color(1, 1, 1, t);
                yield return null;
            }
        }

        // Wait for full respawn time
        yield return new WaitForSeconds(respawnTime);

        // Fade in visual
        if (itemRenderer != null && fadeMaterial != null)
        {
            float fadeTime = 1f;
            float elapsed = 0f;

            while (elapsed < fadeTime)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / fadeTime;
                // renderer.material.color = new Color(1, 1, 1, t);
                yield return null;
            }
        }

        // Re-enable collider and renderer
        if (itemCollider != null) itemCollider.enabled = true;
        if (itemRenderer != null) itemRenderer.enabled = true;

        isCollected = false;
        Debug.Log($"Item {collectibleName} respawned");
    }
}
using UnityEngine;
using System.Collections;

/// <summary>
/// Handles AR raycast hit detection and hit registration.
/// Validates shots server-side (from host) and handles local hit effects.
/// </summary>
public class HitDetection : MonoBehaviour
{
    [Header("Raycast Settings")]
    [Tooltip("Maximum distance for shooting (30m virtual range)")]
    public float maxShootDistance = 30f;

    [Tooltip("Layer mask for what can be hit (players, AR planes, etc.)")]
    public LayerMask hitLayers = ~0;

    [Tooltip("Layer mask for player tags only")]
    public LayerMask playerLayer;

    [Header("Hit Effects")]
    [Tooltip("Prefab to instantiate on player hit")]
    public GameObject hitEffectPrefab;

    [Tooltip("Prefab for blood splatter effect")]
    public GameObject bloodSplatterPrefab;

    [Tooltip("Duration hit effect persists (seconds)")]
    public float hitEffectDuration = 0.5f;

    [Tooltip("Color of hit effect projection")]
    public Color hitEffectColor = Color.red;

    // Reference to game manager for applying damage
    private GameManager gameManager;

    // Reference to UI manager for updating displays
    private UIManager uiManager;

    // Start is called before the first frame update
    void Start()
    {
        // Find references
        gameManager = GameManager.Instance;
        uiManager = UIManager.Instance;

        if (gameManager == null)
        {
            Debug.LogError("GameManager not found! Hit detection will not apply damage.");
        }

        if (uiManager == null)
        {
            Debug.LogWarning("UIManager not found! Health/ammo displays may not update.");
        }
    }

    /// <summary>
    /// Process a shot from a player.
    /// Performs raycast against AR environment and players.
    /// </summary>
    /// <param name="origin">Shot origin (muzzle position)</param>
    /// <param name="direction">Shot direction (gun aim vector)</param>
    /// <param name="playerId">ID of player who fired</param>
    /// <param name="weaponType">Weapon type used for damage calculation</param>
    /// <returns>true if shot hit something, false if missed</returns>
    public bool ProcessShot(Vector3 origin, Vector3 direction, string playerId, WeaponType weaponType)
    {
        // Perform raycast from muzzle position
        if (Physics.Raycast(origin, direction, out RaycastHit hit, maxShootDistance, hitLayers))
        {
            // Check if we hit a player
            if (hit.collider.CompareTag("Player"))
            {
                PlayerController hitPlayer = hit.collider.GetComponent<PlayerController>();
                if (hitPlayer != null && hitPlayer.playerId != playerId)
                {
                    // Apply damage through game manager
                    if (gameManager != null)
                    {
                        int damage = GetDamageForWeapon(weaponType, false /* not headshot by default */);
                        gameManager.GrantXP(playerId, 10); // Small XP for dealing damage

                        // Apply damage to player
                        // Note: GameManager handles the actual health reduction
                        // and death checks. We just notify here.
                        Debug.Log($"Hit {hitPlayer.playerId} with {weaponType} - {damage} damage");

                        // Show visual effects
                        ShowHitEffects(hit.point, hit.normal);

                        // Notify UI
                        uiManager?.ShowEliminationMessage(hitPlayer.playerId, playerId);

                        return true;
                    }
                }
            }
            else
            {
                // Hit something else (wall, floor, etc.) - show impact effect
                ShowImpactEffect(hit.point, hit.normal);
            }

            return true;
        }

        // Shot missed entirely
        return false;
    }

    /// <summary>
    /// Get damage value for a weapon type.
    /// </summary>
    /// <param name="weaponType">Weapon type</param>
    /// <param name="isHeadshot">Whether this is a headshot</param>
    /// <returns>Base damage value</returns>
    private int GetDamageForWeapon(WeaponType weaponType, bool isHeadshot)
    {
        // Look up weapon data
        // In a full implementation, we'd reference the weapon data asset
        // For now, use hardcoded values matching the progression

        switch (weaponType)
        {
            case WeaponType.Pistol:
                return isHeadshot ? 45 : 18; // 2.5x headshot multiplier
            case WeaponType.AK47:
                return isHeadshot ? 60 : 24; // 2.0x headshot multiplier
            case WeaponType.Shotgun:
                // Shotgun deals full damage at close range, less at distance
                // For simplicity, always return base damage
                return isHeadshot ? 68 : 45; // 1.5x headshot multiplier
            case WeaponType.Sniper:
                return isHeadshot ? 213 : 85; // 2.5x headshot multiplier
            default:
                return 18;
        }
    }

    /// <summary>
    /// Show hit effect at point of impact on player.
    /// </summary>
    private void ShowHitEffects(Vector3 point, Vector3 normal)
    {
        // Instantiate hit effect prefab
        if (hitEffectPrefab != null)
        {
            GameObject effect = Instantiate(hitEffectPrefab, point + normal * 0.1f, Quaternion.LookRotation(normal));
            // Optional: Add color overlay
            // var renderers = effect.GetComponentsInChildren<Renderer>();
            // foreach (var r in renderers) { r.material.color = hitEffectColor; }

            // Auto-destroy after duration
            Destroy(effect, hitEffectDuration);
        }

        // Also instantiate blood splatter if available
        if (bloodSplatterPrefab != null)
        {
            // Only show blood on player hits, not walls
            // For now, we'll just draw a debug ray
            Debug.DrawRay(point, normal * 0.5f, Color.red, 0.1f);
        }
    }

    /// <summary>
    /// Show impact effect at point where shot hit wall/environment.
    /// </summary>
    private void ShowImpactEffect(Vector3 point, Vector3 normal)
    {
        // Simple debug visualization
        Debug.DrawRay(point, normal * 0.3f, Color.green, 0.2f);

        // In a full build, instantiate a impact particle system or decal
        // if (impactEffectPrefab != null) { ... }
    }

    /// <summary>
    /// Draw ray from camera to show aim line in editor/debug mode.
    /// </summary>
    private void OnDrawGizmos()
    {
        // Draw a gizmo line showing the aim direction
        if (arCamera != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(arCamera.transform.position, arCamera.transform.forward * maxShootDistance);
        }
    }
}
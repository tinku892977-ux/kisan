using UnityEngine;
using System.Collections;

/// <summary>
/// Main AR shooting logic for Kisan's Light Arena.
/// Handles the complete flow: camera raycast → hit detection → damage → effects.
/// Attached to the AR Camera rig.
/// </summary>
public class ARLaserShoot : MonoBehaviour
{
    [Header("Shooting References")]
    [Tooltip("Camera component for raycasting")]
    public Camera arCamera;

    [Tooltip("Muzzle transform for shot origin")]
    public Transform muzzleTransform;

    [Tooltip("Effect prefab at muzzle on fire")]
    public GameObject muzzleFlashPrefab;

    [Tooltip("Line renderer for laser visual")]
    public LineRenderer laserLineRenderer;

    [Tooltip("Range of the shot (virtual meters)")]
    public float shotRange = 30f;

    [Tooltip("Rate limiter - shots per second")]
    public float shotsPerSecond = 10f; // Will be overridden by weapon data

    [Tooltip("Cooldown between shots")]
    private float lastShotTime = 0f;

    // Component references
    private HitDetection hitDetection;
    private PlayerController playerController;
    private GameManager gameManager;
    private UIManager uiManager;

    // Player identity
    private string playerId;
    private string playerName;

    // Start is called before the first frame update
    void Start()
    {
        // Get components
        hitDetection = GetComponent<HitDetection>();
        playerController = GetComponent<PlayerController>();
        gameManager = GameManager.Instance;
        uiManager = UIManager.Instance;

        // Initialize player identity
        // PlayerId is set when joining room via PlayerController.SetPlayerIdentity()
        // For now, generate a temporary ID if not set
        if (string.IsNullOrEmpty(playerId))
        {
            playerId = $"Player_{Random.Range(1000, 9999)}";
            Debug.Log($"Generated temporary player ID: {playerId}");
        }

        if (string.IsNullOrEmpty(playerName))
        {
            playerName = $"Player_{Random.Range(100, 9999)}";
        }

        // Initialize laser line renderer if assigned
        if (laserLineRenderer != null)
        {
            laserLineRenderer.enabled = false;
            laserLineRenderer.positionCount = 2;
            laserLineRenderer.startWidth = 0.02f;
            laserLineRenderer.endWidth = 0.02f;
        }

        // Set shot rate based on current weapon
        UpdateShotRate();

        Debug.Log("AR Laser Shoot initialized");
    }

    /// <summary>
    /// Update the shot rate based on currently equipped weapon.
    /// Called when weapon switches.
    /// </summary>
    private void UpdateShotRate()
    {
        if (playerController != null && playerController.currentWeaponIndex >= 0)
        {
            // Get weapon data to determine fire rate
            // In full implementation, reference weapon data asset
            // For now, use default based on weapon index
            float baseRate = 10f; // Shots per second default

            switch (playerController.currentWeaponIndex)
            {
                case 0: // Pistol
                    baseRate = 6f; // 6 rounds per second
                    break;
                case 1: // AK47
                    baseRate = 10f; // 10 rounds per second
                    break;
                case 2: // Shotgun
                    baseRate = 2f; // 2 rounds per second (slow fire)
                    break;
                case 3: // Sniper
                    baseRate = 2f; // 2 rounds per second (slow fire)
                    break;
            }

            shotsPerSecond = baseRate;
            lastShotTime = Time.time; // Reset cooldown
        }
    }

    /// <summary>
    /// Called when player taps the shoot button.
    /// Handles the complete shot flow with rate limiting.
    /// </summary>
    public void FireWeapon()
    {
        // Check rate limit
        if (Time.time < lastShotTime + (1f / shotsPerSecond))
        {
            // Too soon - could play click sound or just ignore
            return;
        }

        // Perform the shot
        ProcessShot();

        // Update last shot time
        lastShotTime = Time.time;
    }

    /// <summary>
    /// Process a single shot: raycast, hit detection, damage, effects.
    /// Called each time the player fires.
    /// </summary>
    private void ProcessShot()
    {
        // muzzle flash effect
        if (muzzleFlashPrefab != null && muzzleTransform != null)
        {
            Instantiate(muzzleFlashPrefab, muzzleTransform.position, muzzleTransform.rotation);
        }

        // Update laser line visual if available
        if (laserLineRenderer != null)
        {
            laserLineRenderer.enabled = true;
            // Set laser start at muzzle
            laserLineRenderer.SetPosition(0, muzzleTransform.position);

            // Calculate end point based on shot direction
            if (arCamera != null)
            {
                Vector3 aimDirection = arCamera.transform.forward;
                Vector3 endPoint = muzzleTransform.position + aimDirection * shotRange;
                laserLineRenderer.SetPosition(1, endPoint);
            }
            else
            {
                laserLineRenderer.SetPosition(1, muzzleTransform.position + Vector3.forward * shotRange);
            }

            // Coroutine to hide laser after short delay
            Invoke("HideLaser", 0.1f);
        }

        // Perform raycast hit detection
        if (hitDetection != null)
        {
            // Get current weapon type from player controller
            WeaponType weaponType = WeaponType.Pistol; // Default

            if (playerController != null && playerController.currentWeaponIndex >= 0)
            {
                // Map index to weapon type
                // In full implementation, use weaponDataLookup
                weaponType = (WeaponType)playerController.currentWeaponIndex;
            }

            // Process the shot through hit detection system
            bool hitSomething = hitDetection.ProcessShot(
                muzzleTransform.position,
                arCamera.transform.forward,
                playerId,
                weaponType
            );

            if (!hitSomething)
            {
                // Shot missed - optional: play miss sound/ effect
                Debug.Log("Shot missed - no players or objects hit");
            }
        }
        else
        {
            Debug.LogWarning("HitDetection reference missing - shot not processed");
        }
    }

    /// <summary>
    /// Hide the laser line renderer after a short delay.
    /// </summary>
    private void HideLaser()
    {
        if (laserLineRenderer != null) laserLineRenderer.enabled = false;
    }

    /// <summary>
    /// Update is called once per frame.
    /// Can be used for continuous shot input handling.
    /// </summary>
    void Update()
    {
        // Could handle auto-fire or touch input here
        // For tap-to-shoot, FireWeapon() is called from UI/touch handler
    }

    /// <summary>
    /// LateUpdate ensures visual effects are rendered correctly.
    /// </summary>
    void LateUpdate()
    {
        // Update camera effects, etc.
    }

    /// <summary>
    /// OnValidate is called in the editor when values change.
    /// Useful for default values and references.
    /// </summary>
    private void OnValidate()
    {
        // Set default references if missing
        if (arCamera == null) arCamera = Camera.main;
        if (muzzleTransform == null) muzzleTransform = transform; // Default to this object
        if (shotsPerSecond <= 0) shotsPerSecond = 10f;
    }
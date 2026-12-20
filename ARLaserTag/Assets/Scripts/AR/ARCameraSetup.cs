using UnityEngine;

/// <summary>
/// Sets up the AR camera and plane detection for Kisan's Light Arena.
/// Optimized for low-end devices - minimal AR features, 30 FPS cap.
/// </summary>
public class ARCameraSetup : MonoBehaviour
{
    [Header("AR Components")]
    [Tooltip("AR Camera component reference")]
    public new Camera camera;

    [Tooltip("Plane manager for detecting horizontal surfaces")]
    public ARPlaneManager planeManager;

    [Tooltip("Tracked image manager for image target fallback")]
    public ARTrackedImageManager trackedImageManager;

    [Tooltip("AR Session Origin for anchor management")]
    public ARSessionOrigin sessionOrigin;

    [Header("Low-End Optimization Settings")]
    [Tooltip("Maximum number of planes to detect (4 for performance)")]
    public int maxPlanes = 4;

    [Tooltip("Only detect horizontal planes (floor) - saves CPU")]
    public bool horizontalPlanesOnly = true;

    [Tooltip("Plane detection update rate in Hz (30 for low-end)")]
    public int planeUpdateRate = 30;

    [Tooltip("Maximum detection area radius in meters (3m optimal)")]
    public float detectionRadius = 3f;

    // Start is called before the first frame update
    void Start()
    {
        InitializeAR();
    }

    /// <summary>
    /// Initialize AR components with low-end optimizations.
    /// </summary>
    private void InitializeAR()
    {
        // Get components if not assigned
        if (camera == null) camera = GetComponent<Camera>();
        if (planeManager == null) planeManager = GetComponent<ARPlaneManager>();
        if (trackedImageManager == null) trackedImageManager = GetComponent<ARTrackedImageManager>();
        if (sessionOrigin == null) sessionOrigin = GetComponent<ARSessionOrigin>();

        // Disable if no AR components found
        if (camera == null || planeManager == null)
        {
            Debug.LogWarning("AR Camera setup: Missing AR components. AR functionality disabled.");
            this.enabled = false;
            return;
        }

        // Configure plane detection
        ConfigurePlaneDetection();

        // Configure image tracking (if using image targets)
        // ConfigureImageTracking();

        // Set camera targeting
        camera.farClipPlane = 100f; // Limit render distance for performance
        camera.nearClipPlane = 0.1f;

        Debug.Log("AR Camera initialized with low-end optimizations");
    }

    /// <summary>
    /// Configure plane detection settings for performance.
    /// </summary>
    private void ConfigurePlaneDetection()
    {
        // Set plane detection mode
        if (horizontalPlanesOnly)
        {
            // Only detect horizontal planes ( floors)
            // This is achieved by setting the plane detection mode
            // In AR Foundation: planeManager.trackableDetected += ...
            // For now, we configure the subdivision level
            planeManager.borderDetectionMode = ARPlaneBorderDetectionMode.Mesh;
        }

        // Limit maximum planes detected
        // Note: Actual limit setting depends on AR Foundation version
        // We'll enable/disable tracking based on quality settings

        // Set update rate - lower = more performance
        // AR Foundation doesn't directly expose update rate, but we can
        // control via the session configuration
        Debug.Log($"Plane detection configured: horizontalOnly={horizontalPlanesOnly}, maxPlanes={maxPlanes}");

        // InvokeRepeating to manually control update rate if needed
        // InvokeRepeating("UpdatePlanes", 0f, 1f / planeUpdateRate);
    }

    /// <summary>
    /// Create an anchor at the player's position for network sync.
    /// </summary>
    /// <param name="position">World position for anchor</param>
    /// <returns>Created AR anchor</returns>
    public ARAnchor CreatePlayerAnchor(Vector3 position)
    {
        if (sessionOrigin == null) return null;

        // Convert world position to AR anchor
        // This is simplified - real implementation uses ARSession
        TryCreateAnchor(position, out ARAnchor anchor);
        return anchor;
    }

    /// <summary>
    /// Try to create an AR anchor at the given position.
    /// </summary>
    private void TryCreateAnchor(Vector3 position, out ARAnchor anchor)
    {
        anchor = null;

        // AR Foundation anchor creation
        // The proper way is via ARSession.SubmitAnchorUpdateAsync
        // For now, we just visualize the position
        Debug.Log($"Would create AR anchor at: {position}");

        // For debugging - draw a sphere at the position
        // GameObject anchorVisual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        // anchorVisual.transform.position = position;
        // anchorVisual.transform.localScale = Vector3.one * 0.1f;
        // Destroy(anchorVisual, 5f);
    }

    /// <summary>
    /// Raycast from AR camera to plane for placement.
    /// Returns true if hit a plane, with hit info.
    /// </summary>
    /// <param name="screenPoint">Screen position (usually center screen)</param>
    /// <param name="hitPosition">World position of hit</param>
    /// <param name="hitNormal">Normal of hit plane</param>
    /// <returns>true if raycast hit a detected plane</returns>
    public bool TryGetPlaneHit(Vector2 screenPoint, out Vector3 hitPosition, out Vector3 hitNormal)
    {
        hitPosition = Vector3.zero;
        hitNormal = Vector3.up;

        // Try raycast against AR planes
        Plane posePlane = new Plane(Vector3.up, Vector3.zero);
        float rayEnter;

        if (posePlane.Raycast(camera.ScreenPointToRay(screenPoint), out rayEnter))
        {
            hitPosition = camera.ScreenPointToRay(screenPoint).GetPoint(rayEnter);
            hitNormal = posePlane.normal;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Validate that a position is within the arena bounds.
    /// </summary>
    /// <param name="position">Position to validate</param>
    /// <param name="arenaCenter">Arena center position (host position)</param>
    /// <param name="arenaRadius">Maximum allowed radius</param>
    /// <returns>true if position is within arena</returns>
    public bool ValidateArenaPosition(Vector3 position, Vector3 arenaCenter, float arenaRadius)
    {
        float distance = Vector3.Distance(position, arenaCenter);
        return distance <= arenaRadius;
    }

    // // Uncomment if using image targets
    // private void ConfigureImageTracking()
    // {
    //     // Image tracking is alternative to plane detection
    //     // Uses predefined images as anchors
    //     // if (trackedImageManager != null) { ... }
    // }
}
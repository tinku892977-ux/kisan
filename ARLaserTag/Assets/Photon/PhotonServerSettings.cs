using Photon.Pun;
using Photon.Realtime;

/// <summary>
/// Photon server settings for Kisan's Light Arena.
/// Configure the AppId and other settings in the Unity Editor.
/// </summary>
public class PhotonServerSettings : MonoBehaviourPunCallbacks
{
    // The Photon Cloud AppId - obtain from https://cloud.photonengine.com/
    // For local development without Photon Cloud, use a custom on-premises setup
    [Tooltip("The PUN AppId from the Photon Cloud dashboard. Leave empty to use a custom server.")]
    public string AppId = "";

    // Use Photon Cloud or custom server
    [Tooltip("Connect to Photon Cloud or custom server?")]
    public bool UseCloud = true;

    // Region to connect to (when using Photon Cloud)
    [Tooltip("The region to connect to. Best region is automatically selected if empty.")]
    public string Region = "";

    // The game version clients attempt to join.
    // Make sure this is exactly the same as the one the server is using
    [Tooltip("The game version. Make sure this is exactly the same as the server.")]
    public string GameVersion = "1.0.0";

    // Whether to use TCP or UDP transport
    [Tooltip("Use TCP or UDP transport. UDP is recommended for fast-paced games.")]
    public Transport Protocol = Transport.Udp;

    void Awake()
    {
        // Only one instance of PhotonServerSettings should exist
        DontDestroyOnLoad(gameObject);
    }
}
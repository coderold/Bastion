using UnityEngine;

namespace Bastion
{
    /// <summary>
    /// Server connection settings. Create one asset per environment
    /// (local, staging, production) and assign it to your BastionClient.
    /// Create via right-click > Create > Bastion > Server Config, or through
    /// the setup wizard at Window > Bastion > Setup.
    /// </summary>
    [CreateAssetMenu(fileName = "BastionConfig", menuName = "Bastion/Server Config")]
    public class BastionConfig : ScriptableObject
    {
        [Header("Server")]
        [Tooltip("Base URL of your Bastion deployment, no trailing slash.\nExample: https://my-game.onrender.com")]
        public string ServerUrl = "http://localhost:5258";

        [Header("Security")]
        [Tooltip("App-level API key. Must match the APIKEY environment variable on the server. Keep this out of version control.")]
        public string ApiKey = "";

        [Header("Network")]
        [Tooltip("How long to wait for a server response before timing out, in seconds.")]
        public float RequestTimeoutSeconds = 15f;
    }
}

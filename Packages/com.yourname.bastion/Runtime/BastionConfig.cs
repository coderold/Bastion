using UnityEngine;

namespace Bastion
{
    /// <summary>
    /// Server connection settings. Create one asset per environment
    /// (local, staging, production) and assign it to your BastionClient.
    /// </summary>
    [CreateAssetMenu(fileName = "BastionConfig", menuName = "Bastion/Server Config")]
    public class BastionConfig : ScriptableObject
    {
        [Tooltip("Base URL of your Bastion deployment, no trailing slash, e.g. https://my-game.onrender.com")]
        public string ServerUrl = "http://localhost:5258";

        [Tooltip("App-level API key. Must match the ApiKey setting on the server.")]
        public string ApiKey = "";

        [Tooltip("Request timeout in seconds.")]
        public float RequestTimeoutSeconds = 15f;
    }
}

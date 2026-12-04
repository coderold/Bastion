using UnityEditor;
using UnityEngine;

namespace Bastion.Editor
{
    /// <summary>
    /// Window > Bastion > Server Setup. Verifies the server is reachable via
    /// /health, then writes the URL + API key into a BastionConfig asset the
    /// game (and the demo scene) uses for every request.
    /// </summary>
    public class BastionSetupWindow : EditorWindow
    {
        private const string ConfigAssetPath = "Assets/BastionConfig.asset";

        private string _serverUrl = "http://localhost:5258";
        private string _apiKey = "";
        private string _status = "Not checked.";
        private bool _serverHealthy;

        [MenuItem("Window/Bastion/Server Setup")]
        public static void Open() => GetWindow<BastionSetupWindow>("Bastion Setup");

        private static BastionConfig FindExistingConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<BastionConfig>(ConfigAssetPath);
            if (existing is not null) return existing;

            var guids = AssetDatabase.FindAssets("t:BastionConfig");
            return guids.Length > 0
                ? AssetDatabase.LoadAssetAtPath<BastionConfig>(AssetDatabase.GUIDToAssetPath(guids[0]))
                : null;
        }

        private void OnEnable()
        {
            var existing = FindExistingConfig();
            if (existing is not null)
            {
                _serverUrl = existing.ServerUrl;
                _apiKey = existing.ApiKey;
            }
        }

        private void OnGUI()
        {
            EditorGUILayout.LabelField("Bastion Server Setup", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Point this at your Bastion deployment. The API key must match the " +
                "ApiKey setting on the server (set via the APIKEY environment variable).",
                MessageType.Info);
            EditorGUILayout.Space();

            _serverUrl = EditorGUILayout.TextField("Server URL", _serverUrl);
            _apiKey = EditorGUILayout.TextField("API Key", _apiKey);

            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(string.IsNullOrWhiteSpace(_serverUrl)))
            {
                if (GUILayout.Button("Check Server Health"))
                    CheckHealth();
            }

            var statusType = _serverHealthy ? MessageType.None : MessageType.Warning;
            if (_status.StartsWith("Error"))
                statusType = MessageType.Error;
            EditorGUILayout.HelpBox(_status, statusType);

            EditorGUILayout.Space();

            using (new EditorGUI.DisabledScope(!_serverHealthy || string.IsNullOrWhiteSpace(_apiKey)))
            {
                if (GUILayout.Button("Create / Update Config Asset"))
                    SaveConfig();
            }

            EditorGUILayout.LabelField(
                _serverHealthy && !string.IsNullOrWhiteSpace(_apiKey)
                    ? "Ready. Config asset goes to " + ConfigAssetPath
                    : "Check the server and fill in the API key to enable saving.",
                EditorStyles.miniLabel);
        }

        private async void CheckHealth()
        {
            _status = "Checking...";
            _serverHealthy = false;
            Repaint();

            var config = ScriptableObject.CreateInstance<BastionConfig>();
            config.ServerUrl = _serverUrl;
            config.ApiKey = _apiKey ?? string.Empty;
            var client = new BastionClient(config);

            try
            {
                _serverHealthy = await client.IsServerHealthyAsync();
                _status = _serverHealthy
                    ? "Server is healthy and the database is reachable."
                    : "Server responded but the database is degraded.";
            }
            catch (System.Exception e)
            {
                _status = $"Error: {e.Message}";
            }

            Repaint();
        }

        private void SaveConfig()
        {
            var config = FindExistingConfig();
            if (config is null)
            {
                config = ScriptableObject.CreateInstance<BastionConfig>();
                AssetDatabase.CreateAsset(config, ConfigAssetPath);
            }

            config.ServerUrl = _serverUrl.TrimEnd('/');
            config.ApiKey = _apiKey;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();

            _status = $"Saved to {AssetDatabase.GetAssetPath(config)}. The demo scene uses this config.";
            Repaint();
        }
    }
}

using UnityEditor;
using UnityEngine;

namespace Bastion.Editor
{
    /// <summary>
    /// Custom Inspector for BastionConfig.
    /// Draws ApiKey as a masked password field with a toggle to reveal,
    /// and adds a shortcut button to open the setup wizard.
    /// </summary>
    [CustomEditor(typeof(BastionConfig))]
    public class BastionConfigEditor : UnityEditor.Editor
    {
        private bool _showApiKey;

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var config = (BastionConfig)target;

            // ── Server ────────────────────────────────────────────────────
            EditorGUILayout.LabelField("Server", EditorStyles.boldLabel);

            var urlProp = serializedObject.FindProperty("ServerUrl");
            EditorGUILayout.PropertyField(urlProp, new GUIContent("Server URL",
                "Base URL of your Bastion deployment, no trailing slash.\nExample: https://my-game.onrender.com"));

            EditorGUILayout.Space(4);

            // ── Security ──────────────────────────────────────────────────
            EditorGUILayout.LabelField("Security", EditorStyles.boldLabel);

            EditorGUILayout.BeginHorizontal();

            var newKey = _showApiKey
                ? EditorGUILayout.TextField(new GUIContent("API Key",
                    "App-level API key. Must match the APIKEY environment variable on the server."), config.ApiKey)
                : EditorGUILayout.PasswordField(new GUIContent("API Key",
                    "App-level API key. Must match the APIKEY environment variable on the server."), config.ApiKey);

            if (newKey != config.ApiKey)
            {
                Undo.RecordObject(config, "Change API Key");
                config.ApiKey = newKey;
                EditorUtility.SetDirty(config);
            }

            var toggleLabel = _showApiKey ? "Hide" : "Show";
            if (GUILayout.Button(toggleLabel, GUILayout.Width(42)))
                _showApiKey = !_showApiKey;

            EditorGUILayout.EndHorizontal();

            if (!string.IsNullOrEmpty(config.ApiKey))
            {
                EditorGUILayout.HelpBox(
                    "Keep the API key out of version control. Add BastionConfig.asset to .gitignore if it lives inside Assets/.",
                    MessageType.Warning);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "No API key set. Run the setup wizard to generate and save one.",
                    MessageType.Info);
            }

            EditorGUILayout.Space(4);

            // ── Network ───────────────────────────────────────────────────
            EditorGUILayout.LabelField("Network", EditorStyles.boldLabel);

            var timeoutProp = serializedObject.FindProperty("RequestTimeoutSeconds");
            EditorGUILayout.PropertyField(timeoutProp, new GUIContent("Request Timeout (s)",
                "How long to wait for a server response before timing out, in seconds."));

            EditorGUILayout.Space(8);

            // ── Actions ───────────────────────────────────────────────────
            if (GUILayout.Button("Open Setup Wizard"))
                BastionSetupWindow.Open();

            serializedObject.ApplyModifiedProperties();
        }
    }
}

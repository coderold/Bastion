using System;
using UnityEditor;
using UnityEngine;

namespace Bastion.Editor
{
    /// <summary>
    /// Window > Bastion > Setup — three-step wizard.
    ///
    /// Step 1  Deploy   : guides the developer through deploying their Bastion server
    ///                    (Render, Docker, or local), no terminal needed inside Unity.
    /// Step 2  Connect  : enter URL + API key, verify connectivity via /health.
    /// Step 3  Ready    : config saved, quick links to the demo scene and docs.
    /// </summary>
    public class BastionSetupWindow : EditorWindow
    {
        // ── EditorPrefs keys ─────────────────────────────────────────────
        private const string PrefStep       = "Bastion.Setup.Step";
        private const string PrefUrl        = "Bastion.Setup.Url";
        private const string PrefDeployTab  = "Bastion.Setup.DeployTab";

        private const string ConfigAssetPath = "Assets/BastionConfig.asset";

        // ── State ────────────────────────────────────────────────────────
        private enum Step { Deploy = 0, Connect = 1, Ready = 2 }
        private enum DeployTab { Render = 0, Docker = 1, Local = 2 }

        private Step      _step;
        private DeployTab _deployTab;

        private string _serverUrl = "https://";
        private string _apiKey    = "";
        private bool   _showKey;

        private string _status      = "";
        private bool   _isChecking;
        private bool   _serverHealthy;

        // ── Layout constants ─────────────────────────────────────────────
        private static readonly GUILayoutOption[] ButtonFull  = { GUILayout.ExpandWidth(true), GUILayout.Height(28) };
        private static readonly GUILayoutOption[] ButtonWide  = { GUILayout.Width(160), GUILayout.Height(24) };
        private static readonly GUILayoutOption[] ButtonSmall = { GUILayout.Width(72) };

        // ── Open ─────────────────────────────────────────────────────────
        [MenuItem("Window/Bastion/Setup")]
        public static void Open()
        {
            var w = GetWindow<BastionSetupWindow>(true, "Bastion Setup", true);
            w.minSize = new Vector2(420, 480);
            w.maxSize = new Vector2(560, 700);
        }

        // ── Lifecycle ────────────────────────────────────────────────────
        private void OnEnable()
        {
            _step      = (Step)EditorPrefs.GetInt(PrefStep, 0);
            _deployTab = (DeployTab)EditorPrefs.GetInt(PrefDeployTab, 0);

            // Pre-fill URL from prefs or existing config asset
            var saved = EditorPrefs.GetString(PrefUrl, "");
            if (!string.IsNullOrEmpty(saved))
            {
                _serverUrl = saved;
            }
            else
            {
                var existing = FindExistingConfig();
                if (existing != null)
                {
                    _serverUrl = existing.ServerUrl;
                    _apiKey    = existing.ApiKey;
                }
            }

            // If we already have a saved healthy config, start on Ready
            if (_step == Step.Ready && string.IsNullOrEmpty(_apiKey))
            {
                var existing = FindExistingConfig();
                if (existing != null)
                    _apiKey = existing.ApiKey;
            }
        }

        // ── Main draw ────────────────────────────────────────────────────
        private void OnGUI()
        {
            DrawHeader();
            DrawProgressBar();
            GUILayout.Space(8);

            switch (_step)
            {
                case Step.Deploy:  DrawDeployStep();  break;
                case Step.Connect: DrawConnectStep(); break;
                case Step.Ready:   DrawReadyStep();   break;
            }
        }

        // ── Header ───────────────────────────────────────────────────────
        private void DrawHeader()
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.LabelField("Bastion Setup", new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 15,
                alignment = TextAnchor.MiddleCenter
            }, GUILayout.Height(24));
            EditorGUILayout.Space(2);

            string subtitle = _step switch
            {
                Step.Deploy  => "Step 1 of 3 — Deploy your server",
                Step.Connect => "Step 2 of 3 — Connect to your server",
                Step.Ready   => "Step 3 of 3 — All done",
                _            => ""
            };
            EditorGUILayout.LabelField(subtitle, new GUIStyle(EditorStyles.centeredGreyMiniLabel)
            {
                alignment = TextAnchor.MiddleCenter
            });
            EditorGUILayout.Space(4);
        }

        // ── Progress bar ─────────────────────────────────────────────────
        private void DrawProgressBar()
        {
            var rect = EditorGUILayout.GetControlRect(false, 6);
            rect.x     += 12; rect.width -= 24;
            EditorGUI.DrawRect(rect, new Color(0.25f, 0.25f, 0.25f));

            var fill = rect;
            fill.width = rect.width * (((int)_step + 1) / 3f);
            EditorGUI.DrawRect(fill, new Color(0.25f, 0.65f, 1f));
        }

        // ══════════════════════════════════════════════════════════════════
        // STEP 1 — DEPLOY
        // ══════════════════════════════════════════════════════════════════
        private void DrawDeployStep()
        {
            EditorGUILayout.HelpBox(
                "Bastion is a server you host yourself. Pick how you want to deploy it, " +
                "follow the steps, then come back here with your server URL and API key.",
                MessageType.Info);

            GUILayout.Space(8);

            var newTab = (DeployTab)GUILayout.Toolbar((int)_deployTab,
                new[] { "Render  ★", "Docker", "Local" });

            if (newTab != _deployTab)
            {
                _deployTab = newTab;
                EditorPrefs.SetInt(PrefDeployTab, (int)_deployTab);
            }

            GUILayout.Space(6);

            switch (_deployTab)
            {
                case DeployTab.Render: DrawRenderTab(); break;
                case DeployTab.Docker: DrawDockerTab(); break;
                case DeployTab.Local:  DrawLocalTab();  break;
            }

            GUILayout.FlexibleSpace();
            DrawBottomNav(canGoBack: false, canGoNext: true, nextLabel: "I have my URL and key →");
        }

        private void DrawRenderTab()
        {
            EditorGUILayout.LabelField("Deploy on Render (recommended — free tier available)", EditorStyles.boldLabel);
            GUILayout.Space(4);

            DrawNumberedStep("1", "Fork the Bastion repository on GitHub.",
                "Open GitHub", "https://github.com/coderold/Bastion/fork");

            DrawNumberedStep("2", "In your Render dashboard click New → Blueprint and select your fork.\n" +
                "Render reads render.yaml and sets everything up automatically.",
                "Open Render Dashboard", "https://dashboard.render.com");

            DrawNumberedStep("3", "Wait for the first deploy to finish (about two minutes).\n" +
                "The status dot turns green when it's live.");

            DrawNumberedStep("4", "In your service page go to Environment → copy the APIKEY value.\n" +
                "That's what you'll paste in the next step.\nKeep JWT__SECRET private — you never need it in Unity.");

            GUILayout.Space(4);
            EditorGUILayout.HelpBox("Your server URL will look like: https://bastion-xxxx.onrender.com", MessageType.None);
        }

        private void DrawDockerTab()
        {
            EditorGUILayout.LabelField("Deploy with Docker", EditorStyles.boldLabel);
            GUILayout.Space(4);

            DrawNumberedStep("1", "Clone the repository and open a terminal inside Bastion.Server/.");

            DrawNumberedStep("2", "Generate secrets and start the container:",
                copyCommand: "export JWT_SECRET=$(openssl rand -hex 24)\nexport APIKEY=$(openssl rand -hex 24)\necho \"Your APIKEY is: $APIKEY\"\ndocker compose up -d");

            DrawNumberedStep("3", "Check the server is running:",
                copyCommand: "curl http://localhost:8080/health");

            DrawNumberedStep("4", "Your server URL is http://localhost:8080  (or your machine's IP if testing on-device).\n" +
                "Your APIKEY is the value you exported in step 2.");

            GUILayout.Space(4);
            EditorGUILayout.HelpBox("Data persists in the bastion-data Docker volume between container restarts.", MessageType.None);
        }

        private void DrawLocalTab()
        {
            EditorGUILayout.LabelField("Run locally with .NET", EditorStyles.boldLabel);
            GUILayout.Space(4);

            DrawNumberedStep("1", "Install the .NET 10 SDK if you haven't already.",
                "Download .NET 10", "https://dotnet.microsoft.com/download/dotnet/10.0");

            DrawNumberedStep("2", "Clone the repo, generate secrets, and start the server:",
                copyCommand: "cd Bastion/Bastion.Server\nexport JWT__SECRET=$(openssl rand -hex 24)\nexport APIKEY=$(openssl rand -hex 24)\necho \"Your APIKEY is: $APIKEY\"\ndotnet run");

            DrawNumberedStep("3", "The terminal will print  Your APIKEY is: <value>  — that value goes in the API Key field on the next step.\n" +
                "The server starts on http://localhost:5258.");

            GUILayout.Space(4);
            EditorGUILayout.HelpBox("Local mode is for development only — the server stops when your terminal closes.", MessageType.Warning);
        }

        // ══════════════════════════════════════════════════════════════════
        // STEP 2 — CONNECT
        // ══════════════════════════════════════════════════════════════════
        private void DrawConnectStep()
        {
            EditorGUILayout.HelpBox(
                "Enter the URL and API key from your deployment, then click Check Health " +
                "to verify the connection. The wizard saves your config automatically on success.",
                MessageType.Info);

            GUILayout.Space(8);

            // URL
            EditorGUILayout.LabelField("Server URL", EditorStyles.boldLabel);
            _serverUrl = EditorGUILayout.TextField(_serverUrl);
            EditorPrefs.SetString(PrefUrl, _serverUrl);

            if (!string.IsNullOrEmpty(_serverUrl) && _serverUrl != "https://")
            {
                var isHttp  = _serverUrl.StartsWith("http://");
                var isHttps = _serverUrl.StartsWith("https://");
                if (isHttp)
                    EditorGUILayout.HelpBox(
                        "⚠  This URL uses http:// (unencrypted). That's fine for local testing, " +
                        "but make sure your server is actually running without TLS. " +
                        "Production deployments on Render use https://.",
                        MessageType.Warning);
                else if (isHttps)
                    EditorGUILayout.HelpBox(
                        "✓  Using https:// — correct for Render and other hosted deployments.",
                        MessageType.None);
                else
                    EditorGUILayout.HelpBox(
                        "URL should start with http:// or https://",
                        MessageType.Error);
            }

            GUILayout.Space(6);

            // API Key (masked)
            EditorGUILayout.LabelField("API Key", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            var newKey = _showKey
                ? EditorGUILayout.TextField(_apiKey)
                : EditorGUILayout.PasswordField(_apiKey);
            if (newKey != _apiKey) _apiKey = newKey;
            if (GUILayout.Button(_showKey ? "Hide" : "Show", ButtonSmall))
                _showKey = !_showKey;
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(10);

            // Health check button
            var canCheck = !_isChecking
                && !string.IsNullOrWhiteSpace(_serverUrl)
                && _serverUrl != "https://"
                && !string.IsNullOrWhiteSpace(_apiKey);

            using (new EditorGUI.DisabledScope(!canCheck))
            {
                if (GUILayout.Button(_isChecking ? "Checking…" : "Check Health", ButtonFull))
                    CheckHealth();
            }

            // Status
            if (!string.IsNullOrEmpty(_status))
            {
                GUILayout.Space(4);
                var msgType = _serverHealthy   ? MessageType.None
                            : _status.StartsWith("Error") ? MessageType.Error
                            : MessageType.Warning;
                EditorGUILayout.HelpBox(_status, msgType);
            }

            GUILayout.FlexibleSpace();
            DrawBottomNav(canGoBack: true, canGoNext: _serverHealthy, nextLabel: "Save & Continue →");
        }

        // ══════════════════════════════════════════════════════════════════
        // STEP 3 — READY
        // ══════════════════════════════════════════════════════════════════
        private void DrawReadyStep()
        {
            GUILayout.Space(8);
            EditorGUILayout.LabelField("✓  You're connected to Bastion.", new GUIStyle(EditorStyles.boldLabel)
            {
                fontSize = 13,
                normal   = { textColor = new Color(0.3f, 0.85f, 0.4f) }
            });
            GUILayout.Space(10);

            // Summary box
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                var truncatedKey = _apiKey.Length > 8
                    ? _apiKey[..4] + new string('•', _apiKey.Length - 8) + _apiKey[^4..]
                    : new string('•', _apiKey.Length);

                EditorGUILayout.LabelField("Server URL", EditorStyles.miniBoldLabel);
                EditorGUILayout.SelectableLabel(_serverUrl, EditorStyles.miniLabel, GUILayout.Height(16));

                GUILayout.Space(2);

                EditorGUILayout.LabelField("API Key", EditorStyles.miniBoldLabel);
                EditorGUILayout.LabelField(truncatedKey, EditorStyles.miniLabel);

                GUILayout.Space(2);

                var config = FindExistingConfig();
                if (config != null)
                {
                    EditorGUILayout.LabelField("Config Asset", EditorStyles.miniBoldLabel);
                    EditorGUILayout.SelectableLabel(AssetDatabase.GetAssetPath(config),
                        EditorStyles.miniLabel, GUILayout.Height(16));
                }
            }

            GUILayout.Space(12);

            EditorGUILayout.LabelField("Next steps", EditorStyles.boldLabel);

            GUILayout.Space(4);

            if (GUILayout.Button("Import Quick Start Demo sample", ButtonFull))
                EditorApplication.ExecuteMenuItem("Window/Package Manager");

            GUILayout.Space(4);

            if (GUILayout.Button("Open Documentation", ButtonFull))
                Application.OpenURL("https://github.com/coderold/Bastion#readme");

            GUILayout.Space(4);

            if (GUILayout.Button("Ping /health again", ButtonFull))
            {
                _step = Step.Connect;
                _serverHealthy = false;
                _status = "";
                EditorPrefs.SetInt(PrefStep, (int)_step);
                Repaint();
            }

            GUILayout.FlexibleSpace();

            using (var h = new EditorGUILayout.HorizontalScope())
            {
                GUILayout.FlexibleSpace();
                if (GUILayout.Button("← Change server", ButtonWide))
                {
                    _step = Step.Connect;
                    _serverHealthy = false;
                    _status = "";
                    EditorPrefs.SetInt(PrefStep, (int)_step);
                }
            }
        }

        // ── Navigation ───────────────────────────────────────────────────
        private void DrawBottomNav(bool canGoBack, bool canGoNext, string nextLabel)
        {
            GUILayout.Space(8);
            EditorGUILayout.BeginHorizontal();

            if (canGoBack)
            {
                if (GUILayout.Button("← Back", ButtonWide))
                    GoBack();
            }
            else
            {
                GUILayout.FlexibleSpace();
            }

            GUILayout.FlexibleSpace();

            using (new EditorGUI.DisabledScope(!canGoNext))
            {
                if (GUILayout.Button(nextLabel, ButtonWide))
                    GoNext();
            }

            EditorGUILayout.EndHorizontal();
            GUILayout.Space(6);
        }

        private void GoNext()
        {
            if (_step == Step.Connect)
                SaveConfig();

            _step = (Step)Mathf.Min((int)_step + 1, (int)Step.Ready);
            EditorPrefs.SetInt(PrefStep, (int)_step);
            Repaint();
        }

        private void GoBack()
        {
            _step = (Step)Mathf.Max((int)_step - 1, 0);
            _serverHealthy = false;
            _status = "";
            EditorPrefs.SetInt(PrefStep, (int)_step);
            Repaint();
        }

        // ── Health check ─────────────────────────────────────────────────
        private async void CheckHealth()
        {
            _isChecking    = true;
            _serverHealthy = false;
            _status        = "Checking…";
            Repaint();

            var config = ScriptableObject.CreateInstance<BastionConfig>();
            config.ServerUrl = _serverUrl.TrimEnd('/');
            config.ApiKey    = _apiKey ?? string.Empty;
            var client = new BastionClient(config);

            try
            {
                _serverHealthy = await client.IsServerHealthyAsync();
                _status = _serverHealthy
                    ? "✓  Server is healthy. Click Save & Continue."
                    : "Server responded but reported an unhealthy state (database may be down).";
            }
            catch (Exception e)
            {
                _status = $"Error: {e.Message}";
            }
            finally
            {
                _isChecking = false;
            }

            // Auto-advance on success
            if (_serverHealthy)
            {
                SaveConfig();
                GoNext();
            }

            Repaint();
        }

        // ── Config asset ─────────────────────────────────────────────────
        private static BastionConfig FindExistingConfig()
        {
            var existing = AssetDatabase.LoadAssetAtPath<BastionConfig>(ConfigAssetPath);
            if (existing != null) return existing;

            var guids = AssetDatabase.FindAssets("t:BastionConfig");
            return guids.Length > 0
                ? AssetDatabase.LoadAssetAtPath<BastionConfig>(AssetDatabase.GUIDToAssetPath(guids[0]))
                : null;
        }

        private void SaveConfig()
        {
            var config = FindExistingConfig();
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<BastionConfig>();
                AssetDatabase.CreateAsset(config, ConfigAssetPath);
            }

            config.ServerUrl = _serverUrl.TrimEnd('/');
            config.ApiKey    = _apiKey;
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        // ── Helpers ──────────────────────────────────────────────────────
        private static void DrawNumberedStep(string number, string text,
            string buttonLabel = null, string buttonUrl = null, string copyCommand = null)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField(number + ".", GUILayout.Width(18));
                using (new EditorGUILayout.VerticalScope())
                {
                    EditorGUILayout.LabelField(text, EditorStyles.wordWrappedMiniLabel);

                    if (!string.IsNullOrEmpty(buttonLabel) && !string.IsNullOrEmpty(buttonUrl))
                    {
                        if (GUILayout.Button(buttonLabel, GUILayout.Width(180)))
                            Application.OpenURL(buttonUrl);
                    }

                    if (!string.IsNullOrEmpty(copyCommand))
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            EditorGUILayout.SelectableLabel(copyCommand,
                                EditorStyles.miniLabel,
                                GUILayout.Height(EditorGUIUtility.singleLineHeight * copyCommand.Split('\n').Length));
                            if (GUILayout.Button("Copy", GUILayout.Width(42)))
                                EditorGUIUtility.systemCopyBuffer = copyCommand;
                        }
                    }
                }
            }
            GUILayout.Space(4);
        }
    }
}

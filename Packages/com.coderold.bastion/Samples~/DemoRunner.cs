using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Bastion.Samples
{
    /// <summary>
    /// Interactive demo UI built entirely in code — no prefabs or scene wiring needed.
    /// Drop this on any GameObject, press Play, and use the on-screen buttons to test
    /// each Bastion feature individually.
    ///
    /// BastionConfig is located automatically from the setup wizard save.
    /// You can still drag a specific config into the slot to override.
    /// </summary>
    public class DemoRunner : MonoBehaviour
    {
        [SerializeField]
        [Tooltip("Leave empty to use the config saved by the setup wizard.")]
        private BastionConfig _config;

        // ── Runtime state ────────────────────────────────────────────────
        private BastionClient _client;
        private bool          _ready;        // server healthy + config loaded
        private bool          _signedIn;
        private string        _userId = "";

        // ── UI refs ──────────────────────────────────────────────────────
        private Text   _statusText;
        private Text   _logText;
        private Text   _userBadge;

        private Button _btnHealth;
        private Button _btnGuest;
        private Button _btnRegister;
        private Button _btnLogin;
        private Button _btnSubmitScore;
        private Button _btnGetTop;
        private Button _btnGetRank;
        private Button _btnSave;
        private Button _btnLoad;

        private InputField _emailInput;
        private InputField _passwordInput;
        private InputField _scoreInput;

        private readonly List<string> _logLines = new List<string>();
        private const int MaxLogLines = 18;

        // ── Colours ──────────────────────────────────────────────────────
        private static readonly Color C_BG        = new Color(0.08f, 0.09f, 0.11f);
        private static readonly Color C_PANEL      = new Color(0.12f, 0.14f, 0.18f);
        private static readonly Color C_BTN        = new Color(0.18f, 0.42f, 0.85f);
        private static readonly Color C_BTN_HOVER  = new Color(0.22f, 0.50f, 1.00f);
        private static readonly Color C_BTN_OFF    = new Color(0.22f, 0.24f, 0.28f);
        private static readonly Color C_OK         = new Color(0.30f, 0.85f, 0.45f);
        private static readonly Color C_ERR        = new Color(0.95f, 0.35f, 0.35f);
        private static readonly Color C_WARN       = new Color(0.95f, 0.75f, 0.20f);
        private static readonly Color C_TEXT       = new Color(0.88f, 0.90f, 0.94f);
        private static readonly Color C_SUBTEXT    = new Color(0.55f, 0.60f, 0.68f);
        private static readonly Color C_INPUT_BG   = new Color(0.07f, 0.08f, 0.10f);
        private static readonly Color C_DIVIDER    = new Color(0.20f, 0.22f, 0.28f);

        // ── Font cache ────────────────────────────────────────────────────
        private static Font _defaultFont;
        private static Font DefaultFont
        {
            get
            {
                if (_defaultFont == null)
                    _defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return _defaultFont;
            }
        }

        // ════════════════════════════════════════════════════════════════
        // Unity lifecycle
        // ════════════════════════════════════════════════════════════════

        private void Start()
        {
            EnsureEventSystem();
            BuildUI();
            SetButtonsInteractable(false);
            Log("Press  Check Health  to begin.", C_SUBTEXT);
        }

        private void EnsureEventSystem()
        {
            // Check if EventSystem already exists
            if (UnityEngine.EventSystems.EventSystem.current != null)
                return;

            // Create EventSystem if missing
            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Debug.Log("[Bastion] Created EventSystem — UI input is now active.");
        }

        // ════════════════════════════════════════════════════════════════
        // Button handlers
        // ════════════════════════════════════════════════════════════════

        private void OnCheckHealth()
        {
            if (_config == null) _config = FindConfig();
            if (_config == null)
            {
                SetStatus("No BastionConfig found. Run Window > Bastion > Setup first.", C_ERR);
                return;
            }
            _client = new BastionClient(_config);
            SetStatus("Checking health…", C_WARN);
            StartCoroutine(Await(async () =>
            {
                var ok = await _client.IsServerHealthyAsync();
                if (ok)
                {
                    _ready = true;
                    SetStatus($"Connected  •  {_config.ServerUrl}", C_OK);
                    Log($"Server healthy at {_config.ServerUrl}", C_OK);
                    SetButtonsInteractable(true);
                    _btnHealth.GetComponentInChildren<Text>().text = "Re-check Health";
                }
                else
                {
                    SetStatus("Server responded but is unhealthy — check your database.", C_ERR);
                    Log("Health check: unhealthy response.", C_ERR);
                }
            }));
        }

        private void OnGuestSignIn()
        {
            Log("Signing in as guest…", C_SUBTEXT);
            StartCoroutine(Await(async () =>
            {
                var auth = await _client.GuestAsync(BastionAuth.GetDeviceId());
                _signedIn = true;
                _userId   = auth.UserId.ToString();
                UpdateUserBadge();
                Log($"Guest signed in.  User ID: {Short(_userId)}", C_OK);
            }));
        }

        private void OnRegister()
        {
            var email = _emailInput.text.Trim();
            var pass  = _passwordInput.text;
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pass)) { Log("Enter email and password first.", C_WARN); return; }
            Log($"Registering {email}…", C_SUBTEXT);
            StartCoroutine(Await(async () =>
            {
                var auth = await _client.RegisterAsync(email, pass);
                _signedIn = true;
                _userId   = auth.UserId.ToString();
                UpdateUserBadge();
                Log($"Registered.  User ID: {Short(_userId)}", C_OK);
            }));
        }

        private void OnLogin()
        {
            var email = _emailInput.text.Trim();
            var pass  = _passwordInput.text;
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pass)) { Log("Enter email and password first.", C_WARN); return; }
            Log($"Logging in as {email}…", C_SUBTEXT);
            StartCoroutine(Await(async () =>
            {
                var auth = await _client.LoginAsync(email, pass);
                _signedIn = true;
                _userId   = auth.UserId.ToString();
                UpdateUserBadge();
                Log($"Logged in.  User ID: {Short(_userId)}", C_OK);
            }));
        }

        private void OnSubmitScore()
        {
            if (!_signedIn) { Log("Sign in first.", C_WARN); return; }
            long score;
            if (!long.TryParse(_scoreInput.text, out score))
                score = UnityEngine.Random.Range(100, 9999);
            Log($"Submitting score {score}…", C_SUBTEXT);
            StartCoroutine(Await(async () =>
            {
                var r = await _client.SubmitAsync("main", score);
                Log($"Score submitted.  Improved: {r.Improved}  Best: {r.BestScore}", C_OK);
            }));
        }

        private void OnGetTop()
        {
            if (!_signedIn) { Log("Sign in first.", C_WARN); return; }
            Log("Fetching top 10…", C_SUBTEXT);
            StartCoroutine(Await(async () =>
            {
                var rows = await _client.GetTopAsync("main", 10);
                Log($"── Top {rows.Count} on 'main' ──", C_TEXT);
                for (var i = 0; i < rows.Count; i++)
                    Log($"  {i + 1}.  {rows[i].DisplayName}  {rows[i].Score}", C_TEXT);
                if (rows.Count == 0) Log("  (no entries yet)", C_SUBTEXT);
            }));
        }

        private void OnGetRank()
        {
            if (!_signedIn) { Log("Sign in first.", C_WARN); return; }
            Log("Fetching your rank…", C_SUBTEXT);
            StartCoroutine(Await(async () =>
            {
                var r = await _client.GetRankAsync("main");
                Log($"Your rank: #{r.Rank}  Score: {r.Score}", C_OK);
            }));
        }

        private void OnSave()
        {
            if (!_signedIn) { Log("Sign in first.", C_WARN); return; }
            var payload = new PlayerSave { level = UnityEngine.Random.Range(1, 50), coins = UnityEngine.Random.Range(0, 9999), lastSavedUtc = DateTime.UtcNow };
            Log($"Saving  level={payload.level}  coins={payload.coins}…", C_SUBTEXT);
            StartCoroutine(Await(async () =>
            {
                await _client.PutAsync(payload);
                Log("Save written to server.", C_OK);
            }));
        }

        private void OnLoad()
        {
            if (!_signedIn) { Log("Sign in first.", C_WARN); return; }
            Log("Loading save…", C_SUBTEXT);
            StartCoroutine(Await(async () =>
            {
                var data = await _client.GetAsync<PlayerSave>();
                if (data == null)
                    Log("No save found on server yet.", C_WARN);
                else
                    Log($"Save loaded.  level={data.level}  coins={data.coins}  saved={data.lastSavedUtc:HH:mm:ss}", C_OK);
            }));
        }

        // ════════════════════════════════════════════════════════════════
        // Helpers
        // ════════════════════════════════════════════════════════════════

        private void Log(string msg, Color col)
        {
            var hex = ColorUtility.ToHtmlStringRGB(col);
            _logLines.Add($"<color=#{hex}>{msg}</color>");
            if (_logLines.Count > MaxLogLines)
                _logLines.RemoveAt(0);
            _logText.text = string.Join("\n", _logLines);
            Debug.Log("[Bastion] " + msg);
        }

        private void SetStatus(string msg, Color col)
        {
            _statusText.text  = msg;
            _statusText.color = col;
        }

        private void UpdateUserBadge()
        {
            _userBadge.text  = _signedIn ? $"● {Short(_userId)}" : "● not signed in";
            _userBadge.color = _signedIn ? C_OK : C_SUBTEXT;
        }

        private void SetButtonsInteractable(bool on)
        {
            _btnGuest.interactable       = on;
            _btnRegister.interactable    = on;
            _btnLogin.interactable       = on;
            _btnSubmitScore.interactable = on;
            _btnGetTop.interactable      = on;
            _btnGetRank.interactable     = on;
            _btnSave.interactable        = on;
            _btnLoad.interactable        = on;
        }

        private static string Short(string id) =>
            id.Length > 8 ? id.Substring(0, 8) + "…" : id;

        private IEnumerator Await(Func<Task> work)
        {
            var task = work();
            while (!task.IsCompleted)
                yield return null;
            if (task.IsFaulted)
            {
                var msg = task.Exception.GetBaseException().Message;
                Log("Error: " + msg, C_ERR);
                SetStatus("Error — see log below.", C_ERR);
                Debug.LogException(task.Exception.GetBaseException());
            }
        }

        private static BastionConfig FindConfig()
        {
#if UNITY_EDITOR
            const string defaultPath = "Assets/BastionConfig.asset";
            var config = AssetDatabase.LoadAssetAtPath<BastionConfig>(defaultPath);
            if (config != null) return config;
            var guids = AssetDatabase.FindAssets("t:BastionConfig");
            if (guids.Length > 0)
                return AssetDatabase.LoadAssetAtPath<BastionConfig>(AssetDatabase.GUIDToAssetPath(guids[0]));
#endif
            return null;
        }

        [Serializable]
        private class PlayerSave
        {
            public int      level;
            public int      coins;
            public DateTime lastSavedUtc;
        }

        // ════════════════════════════════════════════════════════════════
        // UI construction
        // ════════════════════════════════════════════════════════════════

        private void BuildUI()
        {
            // ── Canvas ──────────────────────────────────────────────────
            var canvasGO = new GameObject("BastionDemoCanvas");
            var canvas   = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var cs = canvasGO.AddComponent<CanvasScaler>();
            cs.uiScaleMode         = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            cs.referenceResolution = new Vector2(1280, 720);
            cs.screenMatchMode     = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            cs.matchWidthOrHeight  = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // ── Root panel ───────────────────────────────────────────────
            var root = MakePanel(canvasGO, "Root", C_BG,
                new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);

            // ── Header bar ───────────────────────────────────────────────
            var header = MakePanel(root, "Header", C_PANEL,
                new Vector2(0, 1), new Vector2(1, 1),
                new Vector2(0, -48), new Vector2(0, 0));
            SetAnchors(header, new Vector2(0,1), new Vector2(1,1), new Vector2(0,-48), new Vector2(0,0));

            MakeLabel(header, "Title", "Bastion Demo", 18, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0,0), new Vector2(0.5f,1), new Vector2(16,0), new Vector2(0,0));

            _userBadge = MakeLabel(header, "UserBadge", "● not signed in", 11, FontStyle.Normal,
                TextAnchor.MiddleRight,
                new Vector2(0.5f,0), new Vector2(1f,1), new Vector2(-16,0), new Vector2(0,0));
            _userBadge.color = C_SUBTEXT;

            // ── Status bar ───────────────────────────────────────────────
            var statusBar = MakePanel(root, "StatusBar", new Color(0.10f, 0.12f, 0.16f),
                new Vector2(0,1), new Vector2(1,1),
                new Vector2(0,-80), new Vector2(0,-48));
            SetAnchors(statusBar, new Vector2(0,1), new Vector2(1,1),
                new Vector2(0,-80), new Vector2(0,-48));

            _statusText = MakeLabel(statusBar, "Status", "Not connected", 11, FontStyle.Normal,
                TextAnchor.MiddleLeft,
                new Vector2(0,0), new Vector2(1,1), new Vector2(16,0), new Vector2(-16,0));
            _statusText.color = C_SUBTEXT;

            // ── Left column  (controls) ──────────────────────────────────
            var left = MakePanel(root, "Left", new Color(0,0,0,0),
                new Vector2(0,0), new Vector2(0.42f,1),
                new Vector2(0,-80), new Vector2(0,0));
            SetAnchors(left, new Vector2(0,0), new Vector2(0.42f,1),
                new Vector2(0,-80), new Vector2(0,0));

            float y = -12f;

            // Health
            _btnHealth = MakeButton(left, "Check Health", C_BTN, ref y, fullWidth: true);
            _btnHealth.onClick.AddListener(OnCheckHealth);

            y -= 6;
            MakeDivider(left, ref y);
            MakeSectionLabel(left, "AUTH", ref y);

            // Email / Password
            _emailInput    = MakeInput(left, "email@example.com",  ref y);
            _passwordInput = MakeInput(left, "password",           ref y, password: true);

            var authRow = MakeHRow(left, ref y);
            _btnRegister = MakeButtonInRow(authRow, "Register", C_BTN);
            _btnRegister.onClick.AddListener(OnRegister);
            _btnLogin = MakeButtonInRow(authRow, "Log In", C_BTN);
            _btnLogin.onClick.AddListener(OnLogin);

            _btnGuest = MakeButton(left, "Sign In as Guest", C_BTN_OFF, ref y);
            _btnGuest.onClick.AddListener(OnGuestSignIn);

            y -= 6;
            MakeDivider(left, ref y);
            MakeSectionLabel(left, "LEADERBOARD", ref y);

            _scoreInput = MakeInput(left, "score (blank = random)", ref y);

            _btnSubmitScore = MakeButton(left, "Submit Score", C_BTN, ref y);
            _btnSubmitScore.onClick.AddListener(OnSubmitScore);

            var lbRow = MakeHRow(left, ref y);
            _btnGetTop = MakeButtonInRow(lbRow, "Top 10", C_BTN);
            _btnGetTop.onClick.AddListener(OnGetTop);
            _btnGetRank = MakeButtonInRow(lbRow, "My Rank", C_BTN);
            _btnGetRank.onClick.AddListener(OnGetRank);

            y -= 6;
            MakeDivider(left, ref y);
            MakeSectionLabel(left, "CLOUD SAVE", ref y);

            var saveRow = MakeHRow(left, ref y);
            _btnSave = MakeButtonInRow(saveRow, "Save", C_BTN);
            _btnSave.onClick.AddListener(OnSave);
            _btnLoad = MakeButtonInRow(saveRow, "Load", C_BTN);
            _btnLoad.onClick.AddListener(OnLoad);

            // ── Right column  (log) ──────────────────────────────────────
            var right = MakePanel(root, "Right", C_PANEL,
                new Vector2(0.42f,0), new Vector2(1f,1),
                new Vector2(2,-82), new Vector2(-2,2));
            SetAnchors(right, new Vector2(0.42f,0), new Vector2(1f,1),
                new Vector2(2,-82), new Vector2(-2,2));

            MakeLabel(right, "LogTitle", "OUTPUT", 9, FontStyle.Bold, TextAnchor.UpperLeft,
                new Vector2(0,1), new Vector2(1,1), new Vector2(10,-8), new Vector2(-10,-24));

            MakeDividerInPanel(right, 32);

            var logScroll = MakeScrollRect(right);
            _logText = MakeLabel(logScroll.content.gameObject, "LogText", "", 10,
                FontStyle.Normal, TextAnchor.LowerLeft,
                new Vector2(0,0), new Vector2(1,1), new Vector2(8,8), new Vector2(-8,-8));
            _logText.color                     = C_TEXT;
            _logText.supportRichText           = true;
            _logText.horizontalOverflow        = HorizontalWrapMode.Wrap;
            _logText.verticalOverflow          = VerticalWrapMode.Overflow;
            var logFitter = logScroll.content.gameObject.AddComponent<ContentSizeFitter>();
            logFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            SetButtonsInteractable(false);
        }

        // ── UI factory helpers ───────────────────────────────────────────

        private static GameObject MakePanel(GameObject parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go  = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent.transform, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin  = anchorMin;
            rt.anchorMax  = anchorMax;
            rt.offsetMin  = offsetMin;
            rt.offsetMax  = offsetMax;
            return go;
        }

        private static void SetAnchors(GameObject go,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
        }

        private static Text MakeLabel(GameObject parent, string name, string text,
            int size, FontStyle style, TextAnchor anchor,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent.transform, false);
            var t = go.GetComponent<Text>();
            t.font      = DefaultFont;
            t.text      = text;
            t.fontSize  = size;
            t.fontStyle = style;
            t.alignment = anchor;
            t.color     = C_TEXT;
            t.supportRichText = true;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            return t;
        }

        private static Button MakeButton(GameObject parent, string label, Color color,
            ref float yOffset, bool fullWidth = false)
        {
            const float h = 32f, pad = 12f, gap = 6f;
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent.transform, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            var btn = go.GetComponent<Button>();
            var cs  = new ColorBlock
            {
                normalColor      = color,
                highlightedColor = Color.Lerp(color, Color.white, 0.15f),
                pressedColor     = Color.Lerp(color, Color.black, 0.15f),
                selectedColor    = color,
                disabledColor    = C_BTN_OFF,
                colorMultiplier  = 1f,
                fadeDuration     = 0.1f
            };
            btn.colors = cs;
            btn.targetGraphic = img;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0,1); rt.anchorMax = new Vector2(1,1);
            rt.offsetMin = new Vector2(pad, yOffset - h);
            rt.offsetMax = new Vector2(-pad, yOffset);
            yOffset -= h + gap;

            var txt = new GameObject("Label", typeof(RectTransform), typeof(Text));
            txt.transform.SetParent(go.transform, false);
            var t = txt.GetComponent<Text>();
            t.font      = DefaultFont;
            t.text      = label;
            t.fontSize  = 11;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color     = Color.white;
            var trt = txt.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            return btn;
        }

        private static GameObject MakeHRow(GameObject parent, ref float yOffset)
        {
            const float h = 32f, pad = 12f, gap = 6f;
            var go = new GameObject("HRow", typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0,1); rt.anchorMax = new Vector2(1,1);
            rt.offsetMin = new Vector2(pad, yOffset - h);
            rt.offsetMax = new Vector2(-pad, yOffset);
            yOffset -= h + gap;
            return go;
        }

        private static Button MakeButtonInRow(GameObject row, string label, Color color)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(row.transform, false);
            var img = go.GetComponent<Image>();
            img.color = color;
            var btn = go.GetComponent<Button>();
            var cs  = new ColorBlock
            {
                normalColor      = color,
                highlightedColor = Color.Lerp(color, Color.white, 0.15f),
                pressedColor     = Color.Lerp(color, Color.black, 0.15f),
                selectedColor    = color,
                disabledColor    = C_BTN_OFF,
                colorMultiplier  = 1f,
                fadeDuration     = 0.1f
            };
            btn.colors = cs;
            btn.targetGraphic = img;

            // Count existing children to split evenly
            int siblings = row.transform.childCount - 1; // excluding self
            float slotW = 1f / (siblings + 1);
            // Re-layout all children
            for (int i = 0; i < row.transform.childCount; i++)
            {
                var child = row.transform.GetChild(i).GetComponent<RectTransform>();
                child.anchorMin = new Vector2(i * slotW, 0);
                child.anchorMax = new Vector2((i + 1) * slotW, 1);
                child.offsetMin = i == 0 ? Vector2.zero : new Vector2(3, 0);
                child.offsetMax = i == row.transform.childCount - 1 ? Vector2.zero : new Vector2(-3, 0);
            }

            var txt = new GameObject("Label", typeof(RectTransform), typeof(Text));
            txt.transform.SetParent(go.transform, false);
            var t = txt.GetComponent<Text>();
            t.font      = DefaultFont;
            t.text      = label;
            t.fontSize  = 11;
            t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color     = Color.white;
            var trt = txt.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero; trt.offsetMax = Vector2.zero;
            return btn;
        }

        private static InputField MakeInput(GameObject parent, string placeholder,
            ref float yOffset, bool password = false)
        {
            const float h = 28f, pad = 12f, gap = 5f;
            var go = new GameObject("Input_" + placeholder,
                typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent.transform, false);
            var img = go.GetComponent<Image>();
            img.color = C_INPUT_BG;
            var field = go.GetComponent<InputField>();
            if (password) field.inputType = InputField.InputType.Password;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0,1); rt.anchorMax = new Vector2(1,1);
            rt.offsetMin = new Vector2(pad, yOffset - h);
            rt.offsetMax = new Vector2(-pad, yOffset);
            yOffset -= h + gap;

            // Placeholder
            var ph = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
            ph.transform.SetParent(go.transform, false);
            var pht = ph.GetComponent<Text>();
            pht.font      = DefaultFont;
            pht.text      = placeholder;
            pht.fontSize  = 10;
            pht.fontStyle = FontStyle.Italic;
            pht.color     = C_SUBTEXT;
            pht.alignment = TextAnchor.MiddleLeft;
            var phrt = ph.GetComponent<RectTransform>();
            phrt.anchorMin = Vector2.zero; phrt.anchorMax = Vector2.one;
            phrt.offsetMin = new Vector2(8,2); phrt.offsetMax = new Vector2(-8,-2);
            field.placeholder = pht;

            // Text
            var tx = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tx.transform.SetParent(go.transform, false);
            var txt = tx.GetComponent<Text>();
            txt.font      = DefaultFont;
            txt.fontSize  = 10;
            txt.color     = C_TEXT;
            txt.alignment = TextAnchor.MiddleLeft;
            var txrt = tx.GetComponent<RectTransform>();
            txrt.anchorMin = Vector2.zero; txrt.anchorMax = Vector2.one;
            txrt.offsetMin = new Vector2(8,2); txrt.offsetMax = new Vector2(-8,-2);
            field.textComponent = txt;

            return field;
        }

        private static void MakeDivider(GameObject parent, ref float yOffset)
        {
            const float h = 1f, pad = 12f, gap = 8f;
            var go = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent.transform, false);
            go.GetComponent<Image>().color = C_DIVIDER;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0,1); rt.anchorMax = new Vector2(1,1);
            rt.offsetMin = new Vector2(pad, yOffset - h);
            rt.offsetMax = new Vector2(-pad, yOffset);
            yOffset -= h + gap;
        }

        private static void MakeDividerInPanel(GameObject parent, float fromTop)
        {
            var go = new GameObject("Divider", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent.transform, false);
            go.GetComponent<Image>().color = C_DIVIDER;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0,1); rt.anchorMax = new Vector2(1,1);
            rt.offsetMin = new Vector2(0, -fromTop - 1);
            rt.offsetMax = new Vector2(0, -fromTop);
        }

        private static void MakeSectionLabel(GameObject parent, string text, ref float yOffset)
        {
            const float h = 16f, pad = 12f, gap = 5f;
            var go = new GameObject("Section_" + text, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent.transform, false);
            var t = go.GetComponent<Text>();
            t.font      = DefaultFont;
            t.text      = text;
            t.fontSize  = 9;
            t.fontStyle = FontStyle.Bold;
            t.color     = C_SUBTEXT;
            t.alignment = TextAnchor.MiddleLeft;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0,1); rt.anchorMax = new Vector2(1,1);
            rt.offsetMin = new Vector2(pad, yOffset - h);
            rt.offsetMax = new Vector2(-pad, yOffset);
            yOffset -= h + gap;
        }

        private static ScrollRect MakeScrollRect(GameObject parent)
        {
            // Viewport
            var vpGO = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            vpGO.transform.SetParent(parent.transform, false);
            vpGO.GetComponent<Image>().color = new Color(0,0,0,0.01f); // Mask needs a graphic
            vpGO.GetComponent<Mask>().showMaskGraphic = false;
            var vprt = vpGO.GetComponent<RectTransform>();
            vprt.anchorMin = new Vector2(0,0); vprt.anchorMax = new Vector2(1,1);
            vprt.offsetMin = new Vector2(0, 0); vprt.offsetMax = new Vector2(0, -36);

            // Content
            var contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(vpGO.transform, false);
            var crt = contentGO.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0,0); crt.anchorMax = new Vector2(1,0);
            crt.pivot     = new Vector2(0,0);
            crt.offsetMin = Vector2.zero; crt.offsetMax = new Vector2(0, 400);

            // ScrollRect on parent
            var sr = parent.AddComponent<ScrollRect>();
            sr.viewport          = vprt;
            sr.content           = crt;
            sr.horizontal        = false;
            sr.vertical          = true;
            sr.scrollSensitivity = 20f;
            sr.movementType      = ScrollRect.MovementType.Clamped;
            sr.verticalNormalizedPosition = 0f;
            return sr;
        }
    }
}

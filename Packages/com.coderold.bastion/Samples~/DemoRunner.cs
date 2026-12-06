using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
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
    /// Drop this on any GameObject, press Play, and use the on-screen controls to test
    /// every Bastion feature: health check, guest/email auth, leaderboards, and cloud save.
    ///
    /// Visual language: reskinned to match the "Echoes of Bathala" forest/amber UI
    /// (carved amber-bordered panels, corner brackets, ◇ ornaments, a soft forest-glow
    /// backdrop) instead of the original flat blue/grey demo chrome. Still zero external
    /// dependencies — everything is generated procedurally with legacy UI.Text/Image,
    /// no TextMeshPro or font assets required.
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
        private bool          _busy;         // a request is in flight — gates re-entrancy
        private string        _userId = "";

        // ── UI refs: chrome ──────────────────────────────────────────────
        private Text   _statusText;
        private Text   _logText;
        private Text   _userBadge;
        private Button _btnHealth;
        private Button _btnSignOut;

        private readonly List<Button> _tabButtons = new List<Button>();
        private readonly List<Image> _tabUnderlines = new List<Image>();
        private readonly List<CanvasGroup> _tabPanels = new List<CanvasGroup>();
        private int _activeTab = -1;

        // ── UI refs: account tab ─────────────────────────────────────────
        private Button      _btnGuest;
        private Button      _btnRegister;
        private Button      _btnLogin;
        private InputField  _emailInput;
        private InputField  _passwordInput;

        // ── UI refs: leaderboard tab ─────────────────────────────────────
        private Button      _btnSubmitScore;
        private Button      _btnGetTop;
        private Button      _btnGetRank;
        private InputField  _boardInput;
        private InputField  _scoreInput;

        // ── UI refs: cloud save tab ───────────────────────────────────────
        private Button _btnSave;
        private Button _btnLoad;
        private Text   _saveSummary;

        private readonly List<string> _logLines = new List<string>();
        private const int MaxLogLines = 60;

        // ── Palette (Echoes of Bathala forest/amber theme) ────────────────
        private static Color Hex(string hex, float a = 1f)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out var c);
            c.a = a;
            return c;
        }

        private static readonly Color Ink         = Hex("07110f");
        private static readonly Color Forest      = Hex("0b211b");
        private static readonly Color ForestLight = Hex("163a2e");
        private static readonly Color Teal        = Hex("6eb6a6");
        private static readonly Color TealBright   = Hex("b1ead3");
        private static readonly Color Amber        = Hex("cf9847");
        private static readonly Color Gold         = Hex("e8c778");
        private static readonly Color Ivory        = Hex("f2eee3");
        private static readonly Color Wood         = Hex("241812");
        private static readonly Color Blood        = Hex("b9574e");
        private static readonly Color Muted        = Hex("9eaa9e");

        // Semantic aliases used throughout the handler logic below — keep the
        // names the same as a generic demo would, point them at the palette.
        private static readonly Color C_OK      = TealBright;
        private static readonly Color C_ERR     = Blood;
        private static readonly Color C_WARN    = Gold;
        private static readonly Color C_TEXT    = Ivory;
        private static readonly Color C_SUBTEXT = Muted;

        private static readonly Color C_BTN        = Hex("2a1d14", 0.92f);   // warm wood fill
        private static readonly Color C_BTN_HOVER  = Hex("5b3918", 0.92f);
        private static readonly Color C_BTN_OFF    = Hex("12140f", 0.5f);
        private static readonly Color C_BTN_DANGER = Hex("2a1512", 0.92f);
        private static readonly Color C_INPUT_BG   = Hex("04110b", 0.88f);
        private static readonly Color C_LINE       = Hex("cf9847", 0.55f);
        private static readonly Color C_LINE_FAINT = Hex("cf9847", 0.18f);
        private static readonly Color C_TAB_ON     = Hex("cf9847", 0.08f);
        private static readonly Color C_TAB_OFF    = new Color(0f, 0f, 0f, 0f);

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

        // ── Procedural sprite cache (mirrors the Echoes "Theme.Make" pattern) ─
        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>();

        private static Sprite MakeSprite(string key, int w, int h, Func<float, float, Color> f)
        {
            if (SpriteCache.TryGetValue(key, out var cached) && cached != null) return cached;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
                hideFlags = HideFlags.DontUnloadUnusedAsset
            };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f((x + 0.5f) / w, (y + 0.5f) / h);
            tex.SetPixels(px);
            tex.Apply(false, true);
            var s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 100f);
            s.hideFlags = HideFlags.DontUnloadUnusedAsset;
            SpriteCache[key] = s;
            return s;
        }

        private static Sprite Glow(float power = 2f) => MakeSprite("glow" + power, 128, 128, (u, v) =>
        {
            float d = Mathf.Sqrt((u - .5f) * (u - .5f) + (v - .5f) * (v - .5f)) * 2f;
            return new Color(1, 1, 1, Mathf.Pow(Mathf.Clamp01(1f - d), power));
        });

        private static Sprite VGradient(Color top, Color bottom)
        {
            string key = "vg" + ColorUtility.ToHtmlStringRGBA(top) + ColorUtility.ToHtmlStringRGBA(bottom);
            return MakeSprite(key, 1, 128, (u, v) => Color.Lerp(bottom, top, v));
        }

        private static Sprite Vignette(float strength = 0.75f) => MakeSprite("vig" + strength, 256, 256, (u, v) =>
        {
            float d = Mathf.Sqrt((u - .5f) * (u - .5f) + (v - .5f) * (v - .5f)) * 2f / 1.4142f;
            return new Color(0.01f, 0.03f, 0.02f, Mathf.SmoothStep(0.3f, 1f, d) * strength);
        });

        // ════════════════════════════════════════════════════════════════
        // Unity lifecycle
        // ════════════════════════════════════════════════════════════════

        private void Start()
        {
            EnsureEventSystem();
            BuildUI();
            SetSignedInControlsInteractable(false);
            SelectTab(0);
            Log("Press  Check Health  to connect to your Bastion server.", C_SUBTEXT);
        }

        private void EnsureEventSystem()
        {
            if (UnityEngine.EventSystems.EventSystem.current != null)
                return;

            var esGO = new GameObject("EventSystem");
            esGO.AddComponent<UnityEngine.EventSystems.EventSystem>();
            esGO.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>();
            Debug.Log("[Bastion] Created EventSystem — UI input is now active.");
        }

        // ════════════════════════════════════════════════════════════════
        // Button handlers (unchanged wiring — only the visuals were reskinned)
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
            RunRequest(_btnHealth, "Checking…", async () =>
            {
                var ok = await _client.IsServerHealthyAsync();
                if (ok)
                {
                    _ready = true;
                    SetStatus($"Connected  •  {_config.ServerUrl}", C_OK);
                    Log($"Server healthy at {_config.ServerUrl}", C_OK);
                    SetTabsInteractable(true);
                    _btnHealth.GetComponentInChildren<Text>().text = "Re-check Health";
                }
                else
                {
                    SetStatus("Server responded but is unhealthy — check your database.", C_ERR);
                    Log("Health check: unhealthy response.", C_ERR);
                }
            });
        }

        private void OnGuestSignIn()
        {
            if (!RequireReady()) return;
            Log("Signing in as guest…", C_SUBTEXT);
            RunRequest(_btnGuest, "Signing in…", async () =>
            {
                var auth = await _client.GuestAsync(BastionAuth.GetDeviceId());
                ApplySignIn(auth.UserId.ToString());
                Log($"Guest signed in.  User ID: {Short(_userId)}", C_OK);
            });
        }

        private void OnRegister()
        {
            if (!RequireReady()) return;
            var email = _emailInput.text.Trim();
            var pass  = _passwordInput.text;
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pass)) { Log("Enter email and password first.", C_WARN); return; }
            Log($"Registering {email}…", C_SUBTEXT);
            RunRequest(_btnRegister, "Registering…", async () =>
            {
                var auth = await _client.RegisterAsync(email, pass);
                ApplySignIn(auth.UserId.ToString());
                Log($"Registered.  User ID: {Short(_userId)}", C_OK);
            });
        }

        private void OnLogin()
        {
            if (!RequireReady()) return;
            var email = _emailInput.text.Trim();
            var pass  = _passwordInput.text;
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(pass)) { Log("Enter email and password first.", C_WARN); return; }
            Log($"Logging in as {email}…", C_SUBTEXT);
            RunRequest(_btnLogin, "Logging in…", async () =>
            {
                var auth = await _client.LoginAsync(email, pass);
                ApplySignIn(auth.UserId.ToString());
                Log($"Logged in.  User ID: {Short(_userId)}", C_OK);
            });
        }

        private void OnSignOut()
        {
            _signedIn = false;
            _userId = "";
            _emailInput.text = "";
            _passwordInput.text = "";
            UpdateUserBadge();
            SetSignedInControlsInteractable(false);
            Log("Signed out.", C_SUBTEXT);
        }

        private void OnSubmitScore()
        {
            if (!RequireSignedIn()) return;
            var board = string.IsNullOrEmpty(_boardInput.text.Trim()) ? "main" : _boardInput.text.Trim();
            long score;
            if (!long.TryParse(_scoreInput.text, out score))
                score = UnityEngine.Random.Range(100, 9999);
            Log($"Submitting score {score} to '{board}'…", C_SUBTEXT);
            RunRequest(_btnSubmitScore, "Submitting…", async () =>
            {
                var r = await _client.SubmitAsync(board, score);
                Log($"Score submitted.  Improved: {r.Improved}  Best: {r.BestScore}", C_OK);
            });
        }

        private void OnGetTop()
        {
            if (!RequireSignedIn()) return;
            var board = string.IsNullOrEmpty(_boardInput.text.Trim()) ? "main" : _boardInput.text.Trim();
            Log($"Fetching top 10 on '{board}'…", C_SUBTEXT);
            RunRequest(_btnGetTop, "Fetching…", async () =>
            {
                var rows = await _client.GetTopAsync(board, 10);
                Log($"◇ Top {rows.Count} on '{board}' ◇", C_TEXT);
                for (var i = 0; i < rows.Count; i++)
                    Log($"  {i + 1}.  {rows[i].DisplayName}  {rows[i].Score}", C_TEXT);
                if (rows.Count == 0) Log("  (no entries yet)", C_SUBTEXT);
            });
        }

        private void OnGetRank()
        {
            if (!RequireSignedIn()) return;
            var board = string.IsNullOrEmpty(_boardInput.text.Trim()) ? "main" : _boardInput.text.Trim();
            Log($"Fetching your rank on '{board}'…", C_SUBTEXT);
            RunRequest(_btnGetRank, "Fetching…", async () =>
            {
                var r = await _client.GetRankAsync(board);
                Log($"Your rank: #{r.Rank}  Score: {r.Score}", C_OK);
            });
        }

        private void OnSave()
        {
            if (!RequireSignedIn()) return;
            var payload = new PlayerSave { level = UnityEngine.Random.Range(1, 50), coins = UnityEngine.Random.Range(0, 9999), lastSavedUtc = DateTime.UtcNow };
            Log($"Saving  level={payload.level}  coins={payload.coins}…", C_SUBTEXT);
            RunRequest(_btnSave, "Saving…", async () =>
            {
                await _client.PutAsync(payload);
                _saveSummary.text = $"Last write:  level {payload.level} · coins {payload.coins} · {DateTime.Now:HH:mm:ss}";
                _saveSummary.color = C_OK;
                Log("Save written to server.", C_OK);
            });
        }

        private void OnLoad()
        {
            if (!RequireSignedIn()) return;
            Log("Loading save…", C_SUBTEXT);
            RunRequest(_btnLoad, "Loading…", async () =>
            {
                var data = await _client.GetAsync<PlayerSave>();
                if (data == null)
                {
                    _saveSummary.text = "No save found on server yet.";
                    _saveSummary.color = C_WARN;
                    Log("No save found on server yet.", C_WARN);
                }
                else
                {
                    _saveSummary.text = $"Loaded:  level {data.level} · coins {data.coins} · saved {data.lastSavedUtc:HH:mm:ss}";
                    _saveSummary.color = C_OK;
                    Log($"Save loaded.  level={data.level}  coins={data.coins}  saved={data.lastSavedUtc:HH:mm:ss}", C_OK);
                }
            });
        }

        private void OnCopyUserId()
        {
            if (!_signedIn) return;
            GUIUtility.systemCopyBuffer = _userId;
            Log("User ID copied to clipboard.", C_SUBTEXT);
        }

        // ════════════════════════════════════════════════════════════════
        // Shared request / state helpers
        // ════════════════════════════════════════════════════════════════

        private bool RequireReady()
        {
            if (_ready) return true;
            Log("Check Health first to connect to the server.", C_WARN);
            return false;
        }

        private bool RequireSignedIn()
        {
            if (!RequireReady()) return false;
            if (_signedIn) return true;
            Log("Sign in first (Account tab).", C_WARN);
            return false;
        }

        private void ApplySignIn(string userId)
        {
            _signedIn = true;
            _userId = userId;
            UpdateUserBadge();
            SetSignedInControlsInteractable(true);
        }

        /// <summary>Runs an async request, swapping a button's label to a busy state and
        /// guarding against overlapping requests, so one slow call can't desync the UI.</summary>
        private void RunRequest(Button button, string busyLabel, Func<Task> work)
        {
            if (_busy) { Log("A request is already in progress — please wait.", C_WARN); return; }
            StartCoroutine(RunRequestRoutine(button, busyLabel, work));
        }

        private IEnumerator RunRequestRoutine(Button button, string busyLabel, Func<Task> work)
        {
            _busy = true;
            var label = button != null ? button.GetComponentInChildren<Text>() : null;
            var originalText = label != null ? label.text : null;
            var originalInteractable = button != null && button.interactable;
            if (button != null) button.interactable = false;
            if (label != null) label.text = busyLabel;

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

            if (label != null) label.text = originalText;
            if (button != null) button.interactable = originalInteractable;
            _busy = false;
        }

        private void Log(string msg, Color col)
        {
            var hex = ColorUtility.ToHtmlStringRGB(col);
            _logLines.Add($"<color=#{hex}>[{DateTime.Now:HH:mm:ss}] {msg}</color>");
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
            _userBadge.text  = _signedIn ? $"◇ {Short(_userId)}" : "◇ not signed in";
            _userBadge.color = _signedIn ? C_OK : C_SUBTEXT;
            _btnSignOut.gameObject.SetActive(_signedIn);
        }

        private void SetTabsInteractable(bool on)
        {
            _btnGuest.interactable    = on;
            _btnRegister.interactable = on;
            _btnLogin.interactable    = on;
        }

        private void SetSignedInControlsInteractable(bool on)
        {
            _btnSubmitScore.interactable = on;
            _btnGetTop.interactable      = on;
            _btnGetRank.interactable     = on;
            _btnSave.interactable        = on;
            _btnLoad.interactable        = on;
        }

        private static string Short(string id) =>
            id.Length > 8 ? id.Substring(0, 8) + "…" : id;

        /// <summary>Inserts a thin space between characters for a faux letter-spaced,
        /// carved-title look (legacy Text has no native character-spacing control).</summary>
        private static string Spaced(string text)
        {
            var sb = new StringBuilder();
            for (int i = 0; i < text.Length; i++)
            {
                sb.Append(text[i]);
                if (i < text.Length - 1) sb.Append('\u2009');
            }
            return sb.ToString();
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

            // ── Root ───────────────────────────────────────────────────
            var root = MakeFlatPanel(canvasGO, "Root", Ink, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            BuildBackdrop(root);

            // ── Header ───────────────────────────────────────────────────
            var header = MakeCarvedPanel(root, "Header", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -52), new Vector2(0, 0));

            var title = MakeLabel(header, "Title", Spaced("BASTION"), 18, FontStyle.Bold, TextAnchor.MiddleLeft,
                new Vector2(0, 0), new Vector2(0.32f, 1), new Vector2(18, 0), new Vector2(0, 0));
            title.color = Gold;
            AddGlow(title.gameObject, Hex("e8c778", 0.35f));

            MakeLabel(header, "Subtitle", "◇ SDK DEMO ◇", 9, FontStyle.Normal, TextAnchor.MiddleLeft,
                new Vector2(0.32f, 0), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 0)).color = Muted;

            _userBadge = MakeLabel(header, "UserBadge", "◇ not signed in", 11, FontStyle.Normal,
                TextAnchor.MiddleRight,
                new Vector2(0.44f, 0), new Vector2(0.78f, 1), new Vector2(0, 0), new Vector2(-8, 0));
            _userBadge.color = C_SUBTEXT;

            var copyBtn = MakeSmallButton(header, "Copy ID", C_BTN_OFF,
                new Vector2(0.78f, 0.22f), new Vector2(0.9f, 0.78f));
            copyBtn.onClick.AddListener(OnCopyUserId);

            _btnSignOut = MakeSmallButton(header, "Sign Out", C_BTN_DANGER,
                new Vector2(0.9f, 0.22f), new Vector2(1f, 0.78f), rightPad: 16f);
            _btnSignOut.onClick.AddListener(OnSignOut);
            _btnSignOut.gameObject.SetActive(false);

            // ── Status bar + Health button ─────────────────────────────────
            var statusBar = MakeCarvedPanel(root, "StatusBar", new Vector2(0, 1), new Vector2(0.72f, 1), new Vector2(0, -88), new Vector2(0, -56));
            _statusText = MakeLabel(statusBar, "Status", "Not connected", 11, FontStyle.Normal,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(18, 0), new Vector2(-18, 0));
            _statusText.color = C_SUBTEXT;

            var healthBar = MakeCarvedPanel(root, "HealthBar", new Vector2(0.72f, 1), new Vector2(1f, 1), new Vector2(4, -88), new Vector2(0, -56));
            _btnHealth = MakeButtonFill(healthBar, "Check Health", C_BTN, pad: 7f);
            _btnHealth.onClick.AddListener(OnCheckHealth);

            // ── Tab bar ───────────────────────────────────────────────────
            var tabBar = MakeCarvedPanel(root, "TabBar", new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -128), new Vector2(0, -92));
            string[] tabNames = { "Account", "Leaderboard", "Cloud Save" };
            for (int i = 0; i < tabNames.Length; i++)
            {
                int index = i;
                float w = 1f / tabNames.Length;
                var tabBtn = MakeTabButton(tabBar, tabNames[i], new Vector2(i * w, 0), new Vector2((i + 1) * w, 1));
                tabBtn.onClick.AddListener(() => SelectTab(index));
                _tabButtons.Add(tabBtn);
            }

            // ── Content area (carved frame holding the active tab) ──────────
            var content = MakeCarvedPanel(root, "Content", new Vector2(0, 0.42f), new Vector2(1, 1), new Vector2(0, 0), new Vector2(0, -132));

            _tabPanels.Add(BuildAccountTab(content));
            _tabPanels.Add(BuildLeaderboardTab(content));
            _tabPanels.Add(BuildCloudSaveTab(content));

            // ── Console (persistent, always visible) ──────────────────────
            var console = MakeCarvedPanel(root, "Console", new Vector2(0, 0), new Vector2(1, 0.42f), new Vector2(0, 0), new Vector2(0, -4));

            var ornament = MakeLabel(console, "ConsoleTitle", "◇  FOREST LOG  ◇", 9, FontStyle.Bold, TextAnchor.UpperCenter,
                new Vector2(0, 1), new Vector2(1, 1), new Vector2(10, -8), new Vector2(-10, -26));
            ornament.color = Gold;
            MakeDividerInPanel(console, 34);

            var logScroll = MakeScrollRect(console);
            _logText = MakeLabel(logScroll.content.gameObject, "LogText", "", 10,
                FontStyle.Normal, TextAnchor.LowerLeft,
                Vector2.zero, Vector2.one, new Vector2(10, 8), new Vector2(-10, -8));
            _logText.color              = C_TEXT;
            _logText.supportRichText    = true;
            _logText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _logText.verticalOverflow   = VerticalWrapMode.Overflow;
            var logFitter = logScroll.content.gameObject.AddComponent<ContentSizeFitter>();
            logFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        /// <summary>Builds the soft forest-glow backdrop once, behind every other panel —
        /// same technique as the Echoes loading/title screens' ForestBackdrop.</summary>
        private void BuildBackdrop(GameObject parent)
        {
            var root = Rect("Backdrop", parent.transform);
            Stretch(root);

            var sky = Img("Sky", root, Color.white, VGradient(ForestLight, Ink));
            Stretch(sky.rectTransform);

            var glow = Img("MoonGlow", root, Hex("bfedcf", 0.14f), Glow(2f));
            Box(glow.rectTransform, 0.2f, 0.25f, 0.6f, 0.9f);

            var vig = Img("Vignette", root, Color.white, Vignette(0.7f));
            Stretch(vig.rectTransform);
        }

        private void SelectTab(int index)
        {
            if (index == _activeTab) return;
            _activeTab = index;
            for (int i = 0; i < _tabPanels.Count; i++)
            {
                bool on = i == index;
                var g = _tabPanels[i];
                g.alpha = on ? 1f : 0f;
                g.interactable = on;
                g.blocksRaycasts = on;
                _tabUnderlines[i].color = on ? Amber : C_TAB_OFF;
                var label = _tabButtons[i].GetComponentInChildren<Text>();
                label.color = on ? Gold : Muted;
            }
        }

        private CanvasGroup BuildAccountTab(GameObject parent)
        {
            var panel = Rect("AccountTab", parent.transform);
            Stretch(panel);
            var group = panel.gameObject.AddComponent<CanvasGroup>();

            float y = -14f;
            MakeSectionLabel(panel.gameObject, "SIGN IN", ref y);
            _emailInput    = MakeInput(panel.gameObject, "email@example.com", ref y);
            _passwordInput = MakeInput(panel.gameObject, "password", ref y, password: true);

            var authRow = MakeHRow(panel.gameObject, ref y);
            _btnRegister = MakeButtonInRow(authRow, "Register", C_BTN);
            _btnRegister.onClick.AddListener(OnRegister);
            _btnLogin = MakeButtonInRow(authRow, "Log In", C_BTN);
            _btnLogin.onClick.AddListener(OnLogin);

            y -= 4;
            MakeDivider(panel.gameObject, ref y);

            MakeSectionLabel(panel.gameObject, "OR SKIP SIGN-UP", ref y);
            _btnGuest = MakeButton(panel.gameObject, "Sign In as Guest", C_BTN_OFF, ref y);
            _btnGuest.onClick.AddListener(OnGuestSignIn);

            return group;
        }

        private CanvasGroup BuildLeaderboardTab(GameObject parent)
        {
            var panel = Rect("LeaderboardTab", parent.transform);
            Stretch(panel);
            var group = panel.gameObject.AddComponent<CanvasGroup>();

            float y = -14f;
            MakeSectionLabel(panel.gameObject, "BOARD", ref y);
            _boardInput = MakeInput(panel.gameObject, "board name (blank = main)", ref y);

            MakeSectionLabel(panel.gameObject, "SUBMIT", ref y);
            _scoreInput = MakeInput(panel.gameObject, "score (blank = random)", ref y);
            _btnSubmitScore = MakeButton(panel.gameObject, "Submit Score", C_BTN, ref y);
            _btnSubmitScore.onClick.AddListener(OnSubmitScore);

            y -= 4;
            MakeDivider(panel.gameObject, ref y);
            MakeSectionLabel(panel.gameObject, "QUERY", ref y);
            var lbRow = MakeHRow(panel.gameObject, ref y);
            _btnGetTop = MakeButtonInRow(lbRow, "Top 10", C_BTN);
            _btnGetTop.onClick.AddListener(OnGetTop);
            _btnGetRank = MakeButtonInRow(lbRow, "My Rank", C_BTN);
            _btnGetRank.onClick.AddListener(OnGetRank);

            return group;
        }

        private CanvasGroup BuildCloudSaveTab(GameObject parent)
        {
            var panel = Rect("CloudSaveTab", parent.transform);
            Stretch(panel);
            var group = panel.gameObject.AddComponent<CanvasGroup>();

            float y = -14f;
            MakeSectionLabel(panel.gameObject, "PLAYER SAVE", ref y);

            var saveRow = MakeHRow(panel.gameObject, ref y);
            _btnSave = MakeButtonInRow(saveRow, "Save (random)", C_BTN);
            _btnSave.onClick.AddListener(OnSave);
            _btnLoad = MakeButtonInRow(saveRow, "Load", C_BTN);
            _btnLoad.onClick.AddListener(OnLoad);

            y -= 4;
            MakeDivider(panel.gameObject, ref y);

            const float h = 40f, pad = 14f;
            var summary = Txt(panel.gameObject, "SaveSummary", "No save loaded yet.", 11, Muted, TextAnchor.UpperLeft);
            _saveSummary = summary;
            var srt = summary.rectTransform;
            srt.anchorMin = new Vector2(0, 1); srt.anchorMax = new Vector2(1, 1);
            srt.offsetMin = new Vector2(pad, y - h); srt.offsetMax = new Vector2(-pad, y);
            y -= h + 6;

            return group;
        }

        // ── Low-level rect/sprite helpers (Echoes "Theme" style) ─────────

        private static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void Box(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = new Vector2(x, y); rt.anchorMax = new Vector2(x + w, y + h);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        private static Image Img(string name, Transform parent, Color c, Sprite sprite = null)
        {
            var rt = Rect(name, parent);
            var i = rt.gameObject.AddComponent<Image>();
            i.sprite = sprite;
            i.color = c;
            i.raycastTarget = false;
            return i;
        }

        private static Text Txt(GameObject parent, string name, string text, int size, Color c, TextAnchor anchor,
            FontStyle style = FontStyle.Normal)
        {
            var rt = Rect(name, parent.transform);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = DefaultFont;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = style;
            t.color = c;
            t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.supportRichText = true;
            return t;
        }

        /// <summary>Amber border + faint inner line + four corner brackets, over a
        /// dark forest-gradient fill — the "carved panel" look used throughout Echoes.</summary>
        private static GameObject MakeCarvedPanel(GameObject parent, string name,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var root = Rect(name, parent.transform);
            root.anchorMin = anchorMin; root.anchorMax = anchorMax;
            root.offsetMin = offsetMin; root.offsetMax = offsetMax;

            var fill = Img("Fill", root, Color.white, VGradient(Hex("12201a", 0.94f), Hex("0b1510", 0.96f)));
            Stretch(fill.rectTransform);

            Edges(root, 0, 1.5f, C_LINE);
            Edges(root, 5, 1f, C_LINE_FAINT);
            Corner(root, 0, 0); Corner(root, 1, 0); Corner(root, 0, 1); Corner(root, 1, 1);

            return root.gameObject;
        }

        private static GameObject MakeFlatPanel(GameObject parent, string name, Color color,
            Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax)
        {
            var go = Img(name, parent.transform, color).gameObject;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin; rt.offsetMax = offsetMax;
            return go;
        }

        private static void Edges(Transform parent, float inset, float thickness, Color c)
        {
            var t = Img("EdgeTop", parent, c).rectTransform;
            t.anchorMin = new Vector2(0, 1); t.anchorMax = new Vector2(1, 1); t.pivot = new Vector2(0.5f, 1);
            t.sizeDelta = new Vector2(-2 * inset, thickness); t.anchoredPosition = new Vector2(0, -inset);

            var b = Img("EdgeBottom", parent, c).rectTransform;
            b.anchorMin = new Vector2(0, 0); b.anchorMax = new Vector2(1, 0); b.pivot = new Vector2(0.5f, 0);
            b.sizeDelta = new Vector2(-2 * inset, thickness); b.anchoredPosition = new Vector2(0, inset);

            var l = Img("EdgeLeft", parent, c).rectTransform;
            l.anchorMin = new Vector2(0, 0); l.anchorMax = new Vector2(0, 1); l.pivot = new Vector2(0, 0.5f);
            l.sizeDelta = new Vector2(thickness, -2 * inset); l.anchoredPosition = new Vector2(inset, 0);

            var r = Img("EdgeRight", parent, c).rectTransform;
            r.anchorMin = new Vector2(1, 0); r.anchorMax = new Vector2(1, 1); r.pivot = new Vector2(1, 0.5f);
            r.sizeDelta = new Vector2(thickness, -2 * inset); r.anchoredPosition = new Vector2(-inset, 0);
        }

        private static void Corner(Transform parent, int sx, int sy)
        {
            var a = new Vector2(sx, sy);
            var off = new Vector2(sx == 0 ? -1 : 1, sy == 0 ? -1 : 1);
            var h = Img("CornerH", parent, Amber).rectTransform;
            h.anchorMin = h.anchorMax = a; h.pivot = a;
            h.sizeDelta = new Vector2(14, 2.5f); h.anchoredPosition = off;
            var v = Img("CornerV", parent, Amber).rectTransform;
            v.anchorMin = v.anchorMax = a; v.pivot = a;
            v.sizeDelta = new Vector2(2.5f, 14); v.anchoredPosition = off;
        }

        /// <summary>Adds a cheap glow by layering the UI Shadow effect behind a Text —
        /// stands in for the amber text-shadow glows used throughout the Echoes CSS.</summary>
        private static void AddGlow(GameObject owner, Color glowColor)
        {
            var shadow = owner.AddComponent<Shadow>();
            shadow.effectColor = glowColor;
            shadow.effectDistance = new Vector2(0, 0);
            shadow.useGraphicAlpha = false;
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
            const float h = 34f, pad = 14f, gap = 7f;
            var go = BuildButtonFrame(parent.transform, label, color);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(pad, yOffset - h);
            rt.offsetMax = new Vector2(-pad, yOffset);
            yOffset -= h + gap;
            return go.GetComponent<Button>();
        }

        private static Button MakeButtonFill(GameObject parent, string label, Color color, float pad)
        {
            var go = BuildButtonFrame(parent.transform, label, color);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(pad, pad); rt.offsetMax = new Vector2(-pad, -pad);
            return go.GetComponent<Button>();
        }

        private static Button MakeSmallButton(GameObject parent, string label, Color color,
            Vector2 anchorMin, Vector2 anchorMax, float rightPad = 0f)
        {
            var go = BuildButtonFrame(parent.transform, label, color, 9, notches: false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = new Vector2(4, 0); rt.offsetMax = new Vector2(-4 - rightPad, 0);
            return go.GetComponent<Button>();
        }

        private Button MakeTabButton(GameObject parent, string label, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject("Tab_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent.transform, false);
            var img = go.GetComponent<Image>();
            img.color = C_TAB_OFF;
            var btn = go.GetComponent<Button>();
            var block = btn.colors;
            block.normalColor      = C_TAB_OFF;
            block.highlightedColor = C_TAB_ON;
            block.pressedColor     = C_TAB_ON;
            block.selectedColor    = C_TAB_OFF;
            block.disabledColor    = C_TAB_OFF;
            btn.colors = block;
            btn.targetGraphic = img;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;

            var label2 = Txt(go, "Label", label.ToUpperInvariant(), 11, Muted, TextAnchor.MiddleCenter, FontStyle.Bold);
            Stretch(label2.rectTransform);

            var underline = Img("Underline", go.transform, C_TAB_OFF);
            var urt = underline.rectTransform;
            urt.anchorMin = new Vector2(0.12f, 0); urt.anchorMax = new Vector2(0.88f, 0);
            urt.pivot = new Vector2(0.5f, 0);
            urt.sizeDelta = new Vector2(0, 2.5f);
            urt.anchoredPosition = Vector2.zero;
            _tabUnderlines.Add(underline);

            return btn;
        }

        /// <summary>A button frame: amber-bordered carved fill + centered label +
        /// two small ◇ notch marks near the left/right edges (stand-in for the
        /// chamfered-corner `.game-button` shape, without needing custom meshes).</summary>
        private static GameObject BuildButtonFrame(Transform parent, string label, Color fillColor,
            int fontSize = 11, bool notches = true)
        {
            var go = new GameObject(label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var img = go.GetComponent<Image>();
            img.color = fillColor;
            var btn = go.GetComponent<Button>();
            var cb = new ColorBlock
            {
                normalColor      = fillColor,
                highlightedColor = C_BTN_HOVER,
                pressedColor     = Color.Lerp(fillColor, Color.black, 0.3f),
                selectedColor    = fillColor,
                disabledColor    = C_BTN_OFF,
                colorMultiplier  = 1f,
                fadeDuration     = 0.12f
            };
            btn.colors = cb;
            btn.targetGraphic = img;

            Edges(go.transform, 0, 1f, C_LINE);

            var text = Txt(go, "Label", label, fontSize, Ivory, TextAnchor.MiddleCenter, FontStyle.Bold);
            text.rectTransform.anchorMin = new Vector2(0, 0); text.rectTransform.anchorMax = new Vector2(1, 1);
            text.rectTransform.offsetMin = Vector2.zero; text.rectTransform.offsetMax = Vector2.zero;

            if (notches)
            {
                var left = Txt(go, "NotchL", "◇", 9, Hex("cf9847", 0.85f), TextAnchor.MiddleCenter);
                left.rectTransform.anchorMin = new Vector2(0, 0); left.rectTransform.anchorMax = new Vector2(0, 1);
                left.rectTransform.pivot = new Vector2(0, 0.5f);
                left.rectTransform.sizeDelta = new Vector2(16, 0);
                left.rectTransform.anchoredPosition = new Vector2(4, 0);

                var right = Txt(go, "NotchR", "◇", 9, Hex("cf9847", 0.85f), TextAnchor.MiddleCenter);
                right.rectTransform.anchorMin = new Vector2(1, 0); right.rectTransform.anchorMax = new Vector2(1, 1);
                right.rectTransform.pivot = new Vector2(1, 0.5f);
                right.rectTransform.sizeDelta = new Vector2(16, 0);
                right.rectTransform.anchoredPosition = new Vector2(-4, 0);
            }

            return go;
        }

        private static GameObject MakeHRow(GameObject parent, ref float yOffset)
        {
            const float h = 34f, pad = 14f, gap = 7f;
            var go = new GameObject("HRow", typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(pad, yOffset - h);
            rt.offsetMax = new Vector2(-pad, yOffset);
            yOffset -= h + gap;
            return go;
        }

        private static Button MakeButtonInRow(GameObject row, string label, Color color)
        {
            var go = BuildButtonFrame(row.transform, label, color);

            int siblings = row.transform.childCount - 1;
            float slotW = 1f / (siblings + 1);
            for (int i = 0; i < row.transform.childCount; i++)
            {
                var child = row.transform.GetChild(i).GetComponent<RectTransform>();
                child.anchorMin = new Vector2(i * slotW, 0);
                child.anchorMax = new Vector2((i + 1) * slotW, 1);
                child.offsetMin = i == 0 ? Vector2.zero : new Vector2(4, 0);
                child.offsetMax = i == row.transform.childCount - 1 ? Vector2.zero : new Vector2(-4, 0);
            }

            return go.GetComponent<Button>();
        }

        private static InputField MakeInput(GameObject parent, string placeholder,
            ref float yOffset, bool password = false)
        {
            const float h = 30f, pad = 14f, gap = 6f;
            var go = new GameObject("Input_" + placeholder,
                typeof(RectTransform), typeof(Image), typeof(InputField));
            go.transform.SetParent(parent.transform, false);
            var img = go.GetComponent<Image>();
            img.color = C_INPUT_BG;
            var field = go.GetComponent<InputField>();
            if (password) field.inputType = InputField.InputType.Password;
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(pad, yOffset - h);
            rt.offsetMax = new Vector2(-pad, yOffset);
            yOffset -= h + gap;

            Edges(go.transform, 0, 1f, C_LINE_FAINT);

            var ph = new GameObject("Placeholder", typeof(RectTransform), typeof(Text));
            ph.transform.SetParent(go.transform, false);
            var pht = ph.GetComponent<Text>();
            pht.font      = DefaultFont;
            pht.text      = placeholder;
            pht.fontSize  = 10;
            pht.fontStyle = FontStyle.Italic;
            pht.color     = Muted;
            pht.alignment = TextAnchor.MiddleLeft;
            var phrt = ph.GetComponent<RectTransform>();
            phrt.anchorMin = Vector2.zero; phrt.anchorMax = Vector2.one;
            phrt.offsetMin = new Vector2(10, 2); phrt.offsetMax = new Vector2(-10, -2);
            field.placeholder = pht;

            var tx = new GameObject("Text", typeof(RectTransform), typeof(Text));
            tx.transform.SetParent(go.transform, false);
            var txt = tx.GetComponent<Text>();
            txt.font      = DefaultFont;
            txt.fontSize  = 10;
            txt.color     = Ivory;
            txt.alignment = TextAnchor.MiddleLeft;
            var txrt = tx.GetComponent<RectTransform>();
            txrt.anchorMin = Vector2.zero; txrt.anchorMax = Vector2.one;
            txrt.offsetMin = new Vector2(10, 2); txrt.offsetMax = new Vector2(-10, -2);
            field.textComponent = txt;

            return field;
        }

        private static void MakeDivider(GameObject parent, ref float yOffset)
        {
            const float h = 1f, pad = 14f, gap = 10f;
            var go = Img("Divider", parent.transform, C_LINE_FAINT);
            var rt = go.rectTransform;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(pad, yOffset - h);
            rt.offsetMax = new Vector2(-pad, yOffset);
            yOffset -= h + gap;
        }

        private static void MakeDividerInPanel(GameObject parent, float fromTop)
        {
            var go = Img("Divider", parent.transform, C_LINE_FAINT);
            var rt = go.rectTransform;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(0, -fromTop - 1);
            rt.offsetMax = new Vector2(0, -fromTop);
        }

        private static void MakeSectionLabel(GameObject parent, string text, ref float yOffset)
        {
            const float h = 18f, pad = 14f, gap = 6f;
            var t = Txt(parent, "Section_" + text, text, 9, Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            var rt = t.rectTransform;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(1, 1);
            rt.offsetMin = new Vector2(pad, yOffset - h);
            rt.offsetMax = new Vector2(-pad, yOffset);
            yOffset -= h + gap;
        }

        private static ScrollRect MakeScrollRect(GameObject parent)
        {
            var vpGO = new GameObject("Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            vpGO.transform.SetParent(parent.transform, false);
            vpGO.GetComponent<Image>().color = new Color(0, 0, 0, 0.01f);
            vpGO.GetComponent<Mask>().showMaskGraphic = false;
            var vprt = vpGO.GetComponent<RectTransform>();
            vprt.anchorMin = Vector2.zero; vprt.anchorMax = Vector2.one;
            vprt.offsetMin = new Vector2(0, 0); vprt.offsetMax = new Vector2(0, -38);

            var contentGO = new GameObject("Content", typeof(RectTransform));
            contentGO.transform.SetParent(vpGO.transform, false);
            var crt = contentGO.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 0); crt.anchorMax = new Vector2(1, 0);
            crt.pivot     = new Vector2(0, 0);
            crt.offsetMin = Vector2.zero; crt.offsetMax = new Vector2(0, 400);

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
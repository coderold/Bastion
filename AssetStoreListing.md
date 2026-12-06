# Asset Store Listing — Bastion

Reference document for filling out the Unity Asset Store publisher portal submission form.

---

## Package Details

| Field | Value |
|-------|-------|
| **Package name** | Bastion |
| **Version** | 0.1.0 |
| **Category** | Tools / Network |
| **Unity version (minimum)** | 2022.3 |
| **Price** | $9.99 |

---

## Tags

`backend` `auth` `authentication` `leaderboard` `cloud save` `self-hosted` `networking` `server` `accounts` `game backend`

---

## Short Description (160 chars max)

A self-hosted backend for Unity games: player accounts, leaderboard, and cloud save. Buy once, own forever. No subscriptions, no telemetry, no per-user fees.

---

## Full Description

Bastion gives your Unity game a production-ready backend you host yourself — player accounts, a global leaderboard, and cloud save, all behind a single clean client SDK.

**Buy once, own forever**
One purchase gets you the SDK and all future updates. No subscription, no seat licensing, no surprise fees. Monthly updates ship new features and improvements.

**Everything in one package**
- Player registration, login, and guest sign-in with device-persistent accounts
- Leaderboard with per-board IDs, top-N queries, and rank lookup (scores only improve, never get worse)
- Cloud save — any JSON-serialisable type, one slot per player
- Typed error handling so game code can branch on network vs auth vs not-found failures

**Guided setup wizard**
Open Window → Bastion → Setup. The wizard walks you through deploying your server (Render, Docker, or local), verifying the connection, and saving your config — all without leaving Unity. Most developers are connected in under five minutes.

**You own your data**
The server runs on your own hosting. No third-party account required, no per-request pricing, no telemetry. One deployment, one game, your rules.

**Flexible deployment**
- **Render** (recommended): a few clicks and your server is live. Secrets are auto-generated.
- **Docker**: one command and you're running.
- **Local**: instant startup for development.
- SQL Server supported alongside the default SQLite — switch by configuration only, no code changes.

**Clean, async API**
```csharp
var client = new BastionClient(config);

var auth   = await client.GuestAsync(BastionAuth.GetDeviceId());
var result = await client.SubmitAsync("main", score);
var top    = await client.GetTopAsync("main", 10);
var save   = await client.GetAsync<PlayerSave>();
```

**Requirements**
- Unity 2022.3 LTS or later
- Newtonsoft.Json (installed automatically as a dependency)
- A server deployment (Render free tier works)

---

## Key Features (bullet list for the portal)

- Player accounts: register, login, guest sign-in
- Leaderboard with top-N and rank queries
- Cloud save (any JSON-serialisable type)
- 3-step setup wizard — no terminal required
- Self-hosted: you own all data, no third-party service
- No subscriptions, no per-user fees — buy once, own forever
- Monthly updates with new features
- Render, Docker, and local deployment options
- Typed BastionException for clean error handling
- Unity 2022.3 LTS+, Newtonsoft.Json auto-installed

---

## Screenshots (to capture before submission)

1. **Wizard — Step 1 (Deploy tab)**: Window → Bastion → Setup, Render tab with numbered steps visible
2. **Wizard — Step 2 (Connect)**: URL + masked API key fields, health check showing success
3. **Wizard — Step 3 (Ready)**: green confirmation, config summary, next-steps buttons
4. **Inspector — BastionConfig**: masked API key with Show/Hide toggle, Server/Security/Network headers
5. **Console output**: DemoScene Play result showing all 8 expected log lines

---

## Promotional Image Notes

- **Package icon**: `Packages/com.coderold.bastion/package-icon.png` (128×128, shown in Package Manager)
- **Cover image** (1024×576 required by portal): dark navy background, Bastion shield logo, tagline "Your backend. Your data."
- **Card image** (200×258): shield logo centred on navy background

---

## Support & Links

| Field | Value |
|-------|-------|
| **Publisher name** | coderold |
| **Support URL** | (your support page or email) |
| **Documentation URL** | (your documentation URL) |

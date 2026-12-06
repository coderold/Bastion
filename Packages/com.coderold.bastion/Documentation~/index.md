# Bastion — Documentation

A self-hosted backend for your Unity game: **player accounts, a leaderboard, and cloud save**.

No third-party service, no telemetry, no per-user fees. You run the server, you own the data.

---

## Quick Start

1. Install the package via Package Manager.
2. Open **Window → Bastion → Setup** and complete the three-step wizard.
3. Import the **Quick Start Demo** sample (Package Manager → Samples) and press Play.

The wizard handles everything: server deployment guidance, health checking, and config creation.

---

## Setup Wizard

Open via **Window → Bastion → Setup**. It opens automatically on first install.

| Step | What happens |
|------|-------------|
| **1 — Deploy** | Choose Render, Docker, or Local. Follow the numbered steps. Copy terminal commands with one click. |
| **2 — Connect** | Enter your server URL and API key. Click Check Health. Config is saved automatically on success. |
| **3 — Ready** | Summary of your connection. Links to the demo sample and documentation. |

---

## API Reference

### BastionClient

The single entry point for all network calls.

```csharp
var client = new BastionClient(config);   // BastionConfig ScriptableObject
```

---

### Authentication

```csharp
// Register a new player account
var auth = await client.RegisterAsync("player@example.com", "password123", "DisplayName");

// Log in an existing player
var auth = await client.LoginAsync("player@example.com", "password123");

// Guest sign-in — creates or reuses an account tied to this device
var auth = await client.GuestAsync(BastionAuth.GetDeviceId());
```

`auth.Token` — JWT stored automatically on the client for subsequent requests.  
`auth.UserId` — stable `Guid` for this player.

---

### Leaderboard

```csharp
// Submit a score (only saves if higher than the player's existing entry)
var result = await client.SubmitAsync("boardId", score);
// result.Improved  — bool, true if this beat their previous best
// result.BestScore — their all-time best on this board

// Read the top N entries
var top = await client.GetTopAsync("boardId", 10);
// top[i].DisplayName, top[i].Score, top[i].UserId

// Read the current player's rank
var rank = await client.GetRankAsync("boardId");
// rank.Rank, rank.Score
```

Board IDs are arbitrary strings — use any identifier that makes sense for your game (e.g. `"main"`, `"weekly"`, `"level-5"`).

---

### Cloud Save

One JSON blob per player. Last write wins.

```csharp
// Save
await client.PutAsync(mySaveObject);

// Load
var save = await client.GetAsync<MySaveType>();
// Returns null if no save exists yet for this player.
```

`MySaveType` must be JSON-serialisable by Newtonsoft.Json.

---

### Error Handling

All methods throw `BastionException` on failure.

```csharp
try
{
    await client.SubmitAsync("main", score);
}
catch (BastionException e)
{
    switch (e.ErrorType)
    {
        case BastionErrorType.Network:   /* server unreachable */  break;
        case BastionErrorType.Auth:      /* not signed in / 401 */ break;
        case BastionErrorType.NotFound:  /* 404 */                 break;
        case BastionErrorType.Conflict:  /* 409 */                 break;
        case BastionErrorType.Parse:     /* bad response body */   break;
    }
}
```

---

## BastionConfig

Create via **right-click → Create → Bastion → Server Config**, or through the setup wizard.

| Field | Description |
|-------|-------------|
| **Server URL** | Base URL of your deployment, no trailing slash. |
| **API Key** | Must match the `APIKEY` environment variable on the server. Stored masked in the Inspector. |
| **Request Timeout** | Seconds before a request times out. Default: 15. |

---

## Deploying the Server

The server is an ASP.NET Core application you host yourself using one of the three deployment options covered in the setup wizard.

### Render (recommended)

1. Fork the repo.
2. Render dashboard → New → Blueprint → select your fork.
3. Render reads `render.yaml` and auto-generates secrets on first deploy.
4. Copy `APIKEY` from your service's Environment tab.

### Docker

```bash
cd Bastion/Bastion.Server
export JWT_SECRET=$(openssl rand -hex 24)
export APIKEY=$(openssl rand -hex 24)
docker compose up -d
# Server at http://localhost:8080
```

### Local (.NET 10)

```bash
cd Bastion/Bastion.Server
export JWT__SECRET=$(openssl rand -hex 24)
export APIKEY=$(openssl rand -hex 24)
dotnet run
# Server at http://localhost:5258
```

---

## Security Notes

- Passwords are BCrypt-hashed. Plaintext never touches storage or logs.
- The API key is embedded in client builds — it stops casual abuse, not a determined attacker. Never store sensitive data in a cloud save blob.
- Each deployment is fully independent. Nothing in Bastion phones home.

---

## Requirements

- Unity 2022.3 LTS or later
- `com.unity.nuget.newtonsoft-json` 3.2.1 (installed automatically as a dependency)

---

## Support

Contact the publisher via the Unity Asset Store support link on the product page.

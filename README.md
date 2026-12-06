![Bastion](public/bastion-header.png)

# Bastion

A self-hosted backend for Unity games. Player accounts, a leaderboard, and cloud save — all in one package, running on your own server.

No third-party service. No telemetry. No per-user fees. You deploy it, you own the data.

---

## Features

- **Player accounts** — register, login, and guest sign-in with device-persistent sessions
- **Leaderboard** — per-board score submission, top-N queries, and player rank lookup. Scores only improve, never decrease.
- **Cloud save** — read and write a JSON save blob per player. Any serialisable type, one slot, last write wins.
- **Setup wizard** — a guided, three-step flow built into the Unity Editor. Deploy your server, verify the connection, and save your config without leaving Unity.
- **Typed errors** — `BastionException` with a `BastionErrorType` enum so game code can branch on network failures, auth errors, and not-found cases cleanly.

---

## How it works

```
Unity game  ──X-Api-Key──▶  your Bastion server  ──▶  SQLite or SQL Server
```

The server is an ASP.NET Core application you host yourself. The Unity SDK talks to it over HTTP. The API key proves a request came from your game build. Player-specific calls also carry a JWT issued on sign-in.

Nothing goes through a third party. Each deployment is independent and serves one game.

---

## Unity SDK

```csharp
var client = new BastionClient(config);

// Auth
var auth = await client.GuestAsync(BastionAuth.GetDeviceId());

// Leaderboard
var result = await client.SubmitAsync("main", score);
var top    = await client.GetTopAsync("main", 10);
var rank   = await client.GetRankAsync("main");

// Cloud save
await client.PutAsync(mySave);
var loaded = await client.GetAsync<MySave>();
```

The SDK is Task-based and main-thread safe. All methods throw `BastionException` on failure — no silent nulls.

**Minimum Unity version:** 2022.3 LTS  
**Dependency:** `com.unity.nuget.newtonsoft-json` 3.2.1 (installed automatically)

---

## Deployment

The server supports three deployment paths:

### Render
Fork the repo, go to your Render dashboard → New → Blueprint, and select the fork. Render reads `render.yaml` and handles everything — secrets are auto-generated on first deploy. Your server is live in about two minutes.

### Docker
```bash
cd Bastion.Server
export JWT_SECRET=$(openssl rand -hex 24)
export APIKEY=$(openssl rand -hex 24)
docker compose up -d
```
Data persists in a Docker volume between restarts.

### Local (.NET 10)
```bash
cd Bastion.Server
export JWT__SECRET=$(openssl rand -hex 24)
export APIKEY=$(openssl rand -hex 24)
dotnet run
# http://localhost:5258
```

**Database:** SQLite by default. Switch to SQL Server by setting `DATABASE__PROVIDER=SqlServer` and providing a connection string — no code changes required.

---

## Security

- Passwords are BCrypt-hashed. Plaintext never reaches storage or logs.
- `JWT__SECRET` and `APIKEY` are randomly generated values that must come from environment variables in production. The server refuses to start with placeholder values.
- The API key is embedded in client builds — it stops casual abuse, not a determined attacker. Never store sensitive data in a cloud save blob.
- Nothing in Bastion phones home. Each deployment is fully isolated.

---

## Server stack

- ASP.NET Core 10 minimal API
- Entity Framework Core with SQLite (default) or SQL Server
- BCrypt password hashing
- JWT authentication

---

## Known limitations

- Cloud save is one slot per player, last-write-wins. No versioning or conflict resolution.
- The API key is embedded in shipped builds and can be extracted from binaries.
- One game per deployment. No multi-tenancy.

---

## Contributing

```bash
dotnet build Bastion.slnx
dotnet test Bastion.Server.Tests
```

- `Bastion.Server/` — the API server
- `Bastion.Server.Tests/` — integration tests (WebApplicationFactory + SQLite)
- `Packages/com.coderold.bastion/` — the Unity SDK

End-to-end API verification: `bash scripts/verify-e2e.sh`

---

## License

The Unity Asset Store distribution of this package is governed by the [Unity Asset Store EULA](https://unity.com/legal/as-terms).

The server-side source code in this repository is MIT licensed — see `LICENSE`.

# Bastion

A self-hosted backend for your Unity game: **player accounts, a leaderboard, and cloud save**.

No third-party service, no telemetry, no per-user fees. You run the server, you own the data.

## Quick Start

1. Install the package via Package Manager.
2. Open **Window → Bastion → Setup** and follow the three-step wizard.
3. Import the **Quick Start Demo** sample (Package Manager → Samples) and press Play.

That's it. The wizard handles server deployment guidance, health checking, and config creation.

## Usage

```csharp
var client = new BastionClient(config);          // BastionConfig asset

// Auth
var auth = await client.GuestAsync(BastionAuth.GetDeviceId());

// Leaderboard
var result = await client.SubmitAsync("main", score);
var top    = await client.GetTopAsync("main", 10);
var rank   = await client.GetRankAsync("main");

// Cloud save
await client.PutAsync(mySaveObject);
var loaded = await client.GetAsync<MySave>();
```

Failures throw `BastionException` with a typed `BastionErrorType` (`Auth`, `Network`, `Parse`, `NotFound`, `Conflict`) so you can handle them specifically in game code.

## Requirements

- Unity 2022.3 LTS or later
- `com.unity.nuget.newtonsoft-json` 3.2.1 (installed automatically)

## Server

The server is a separate ASP.NET Core application you deploy yourself. Full deployment instructions — Render (one-click), Docker, and local — are available in the setup wizard and at the [project repository](https://github.com/coderold/Bastion).

## License

The Unity Asset Store distribution of this package is governed by the [Unity Asset Store EULA](https://unity.com/legal/as-terms).

The server-side source code on [GitHub](https://github.com/coderold/Bastion) is MIT licensed.

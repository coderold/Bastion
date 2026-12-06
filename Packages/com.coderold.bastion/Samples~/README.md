# Quick Start Demo

This sample shows every Bastion feature in one scene: guest sign-in, leaderboard submit + top 10 + rank, and a cloud save round-trip.

## Two steps to run it

**1. Run the setup wizard**

Open **Window → Bastion → Setup** and complete the three steps. The wizard deploys your server, verifies the connection, and saves a `BastionConfig` asset to your project automatically.

**2. Press Play**

Open `DemoScene` and press Play. `DemoRunner` locates the config saved by the wizard — no manual wiring needed.

Watch the Console for output:

```
[Bastion] Connecting to https://your-server.onrender.com ...
[Bastion] Server healthy.
[Bastion] Signed in as guest <guid>.
[Bastion] Submitted 1342. Improved: True, best: 1342.
[Bastion] Top 1 on 'main':
[Bastion]   1. Guest — 1342
[Bastion] Your rank: 1 (score 1342).
[Bastion] Save loaded: level 7, 250 coins.
[Bastion] Demo complete.
```

## Using Bastion in your own game

```csharp
var client = new BastionClient(config);   // your BastionConfig asset

// Auth
var auth = await client.GuestAsync(BastionAuth.GetDeviceId());

// Leaderboard
await client.SubmitAsync("main", score);
var top  = await client.GetTopAsync("main", 10);
var rank = await client.GetRankAsync("main");

// Cloud save
await client.PutAsync(mySave);
var loaded = await client.GetAsync<MySave>();
```

Failures throw `BastionException` with a typed `BastionErrorType` so you can handle network errors, auth failures, and not-found cases separately in your game code.

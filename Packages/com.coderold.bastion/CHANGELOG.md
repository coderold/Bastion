# Changelog

All notable changes to this package are documented here.

The format follows [Keep a Changelog](https://keepachangelog.com/en/1.0.0/) and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [0.1.0] - 2026-12-06

### Added
- `BastionClient` — single networking entry point for all API calls (UnityWebRequest, Task-based async, main-thread safe).
- `BastionConfig` ScriptableObject — stores server URL, API key, and request timeout.
- `BastionAuth` — register, login, and guest sign-in. Stores the JWT on the client for subsequent requests.
- `BastionLeaderboard` — submit a score, read the top N entries, read the current player's rank.
- `BastionSave` — read and write a single JSON cloud save blob per player.
- `BastionException` — typed error with `BastionErrorType` so game code can branch on network vs auth vs parse failures.
- **Setup Wizard** (`Window > Bastion > Setup`) — enter server URL and API key, verify connectivity with a health check, save config in one click.
- **Quick Start Demo** sample — guest sign-in, leaderboard submit + top 10 + rank, cloud save round-trip, all logged to the console.

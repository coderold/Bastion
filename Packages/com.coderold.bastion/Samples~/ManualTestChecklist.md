# Bastion — Manual Test Checklist

Run this checklist in Unity 2022.3 LTS or newer after importing the package.

## Setup

1. Install the package via Package Manager (git URL, disk, or `.tgz`).
2. Open **Window → Bastion → Setup** and complete all three wizard steps:
   - **Step 1 — Deploy**: follow the Render, Docker, or Local instructions.
   - **Step 2 — Connect**: paste your server URL and API key, click Check Health.
   - **Step 3 — Ready**: confirm the config asset was created.
3. In Package Manager → Bastion → Samples, import **Quick Start Demo**.
4. Open `DemoScene` from the imported sample folder.
5. Press Play.

## Expected console output (in order)

```
[Bastion] Connecting to <your server url> ...
[Bastion] Server healthy.
[Bastion] Signed in as guest <guid>.
[Bastion] Submitted <score>. Improved: <true/false>, best: <n>.
[Bastion] Top <n> on 'main': (followed by one line per entry)
[Bastion] Your rank: <n> (score <n>).
[Bastion] Save loaded: level 7, 250 coins.
[Bastion] Demo complete.
```

## Regression checks

- **Network error**: stop the server, press Play → expect a red `BastionException` with `BastionErrorType.Network`.
- **Persistent guest**: press Play twice → the guest `UserId` is the same both runs. `Improved` on the second run depends on whether the new random score beat the previous best.
- **Not found**: call `GetRankAsync` on a board name you have never submitted to → expect `BastionException` with `BastionErrorType.NotFound`.

## Wizard checks

- Delete `Assets/BastionConfig.asset`, reopen Unity → wizard opens automatically on domain reload.
- Complete the wizard → config asset is recreated at `Assets/BastionConfig.asset`.
- Open `DemoRunner` in the Inspector with no config dragged in → field shows "(auto)" tooltip; pressing Play still works because `FindConfig()` locates the asset.

## Compile-time sanity

If the runtime assembly fails to resolve Newtonsoft, confirm `com.unity.nuget.newtonsoft-json` (3.2.1+) is listed under In Project in Package Manager. The package declares it as a UPM dependency and Unity should install it automatically.

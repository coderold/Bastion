# Bastion Unity Package — Manual Test Checklist

This project is developed without a Unity Editor, so the package is validated by
review. Run this checklist in Unity 2022.3 LTS or newer when you first import it.

## Setup

1. Start the server locally (`Bastion.Server`, see root README) or use your deployed URL.
2. In Unity: Package Manager > Add package from git URL / disk > this repo's
   `Packages/com.coderold.bastion` folder.
3. Import the sample (Package Manager > Samples > Import).
4. Open `Window > Bastion > Server Setup`, paste the server URL and the API key
   (the same value the server was started with), click **Check Server Health**
   (expect "healthy"), then **Create / Update Config Asset**.
5. Open the imported `DemoScene` from the sample.
6. Press Play.

## Expected console output (in order)

- `[Bastion] Connecting to http://localhost:5258 ...`
- `[Bastion] Server healthy.`
- `[Bastion] Signed in as guest <guid>.`
- `[Bastion] Submitted <score>. Improved: <true/false>, best: <n>.`
- `[Bastion] Top <n> on 'main':` followed by one line per entry.
- `[Bastion] Your rank: <n> (score <n>).`
- `[Bastion] Save loaded: level 7, 250 coins.`
- `[Bastion] Demo complete.`

## Regression checks

- Stop the server, press Play: expect a red network-error exception from BastionException (Network).
- Run Play twice: the guest userId stays the same (device id is persisted), and
  the second run's `Improved` depends on whether the new random score beat the old one.
- Put a >1MB JSON via `client.PutJsonAsync`: expect a 413 BastionException (PayloadTooLarge).
- Call `GetRankAsync` on a board you never submitted to: expect a 404 BastionException (NotFound).

## Compile-time sanity

If the runtime asmdef fails to resolve Newtonsoft, make sure
`com.unity.nuget.newtonsoft-json` (3.2.1+) is installed; the package declares it
as a UPM dependency.

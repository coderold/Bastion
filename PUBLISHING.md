# Publishing Guide

Steps to validate and submit a new Bastion release to the Unity Asset Store.

---

## Before every release

### 1. Update version numbers

Two files must be in sync — bump both together:

| File | Field |
|------|-------|
| `Packages/com.coderold.bastion/package.json` | `"version"` |
| `Packages/com.coderold.bastion/Editor/BastionAutoOpen.cs` | `CurrentVersion` constant |

Follow semantic versioning: `MAJOR.MINOR.PATCH`.
- Bug fixes → PATCH (`0.1.1`)
- New features, backward-compatible → MINOR (`0.2.0`)
- Breaking changes → MAJOR (`1.0.0`)

### 2. Update CHANGELOG.md

Add an entry at the top of `Packages/com.coderold.bastion/CHANGELOG.md`:

```markdown
## [0.2.0] - YYYY-MM-DD

### Added
- ...

### Fixed
- ...
```

### 3. Run the end-to-end tests

```bash
bash scripts/verify-e2e.sh
```

All checks must show `PASS`. Fix any failures before continuing.

---

## Pack the tarball

```bash
bash scripts/pack.sh
```

Output: `dist/com.coderold.bastion-<version>.tgz`

---

## Validate the tarball in Unity

Do this in a **clean project** (not the Bastion repo itself):

1. Open Unity Hub → New Project (Unity 2022.3 LTS or newer, any template).
2. Package Manager → `+` → **Add package from tarball** → select `dist/com.coderold.bastion-<version>.tgz`.
3. Confirm in Package Manager:
   - Display name: **Bastion**
   - Version matches what you packed
   - Author: coderold
   - Description, changelog, documentation links all populated
4. Package Manager → Bastion → **Samples** → Import **Quick Start Demo**.
5. Open **Window → Bastion → Setup** — confirm wizard opens on Step 1.
6. Work through the wizard with a live server.
7. Open `DemoScene` → Press Play → confirm all 8 console lines appear.
8. Run the manual test checklist: `Packages/com.coderold.bastion/Samples~/ManualTestChecklist.md`.

Do not proceed to submission until every item passes.

---

## Prepare promotional assets

The Asset Store portal requires images before you can publish. See `AssetStoreListing.md` for specs. Minimum set:

| Asset | Size | Notes |
|-------|------|-------|
| Package icon | 128×128 px | Already at `package-icon.png` — regenerate with `python3 scripts/gen_icon.py` if needed |
| Cover image | 1024×576 px | Dark navy bg, shield logo, tagline "Your backend. Your data." |
| Card image | 200×258 px | Shield logo centred on navy bg |
| Screenshots | 1920×1080 px | Minimum 3, recommended 5 (see `AssetStoreListing.md`) |

---

## Submit to the Asset Store

1. Go to [publisher.unity.com](https://publisher.unity.com) and sign in.
2. **Packages** → **New Package** (first release) or select the existing package (update).
3. Fill in the metadata using `AssetStoreListing.md` as the reference:
   - Category: **Tools / Network**
   - Price: **$9.99**
   - Short description, full description, key features, tags
4. Upload the `.tgz` from `dist/`.
5. Upload promotional images.
6. Set the support and documentation URLs.
7. Submit for review.

Unity's review typically takes **5–10 business days** for a new package.

---

## After approval

Tag the release in git:

```bash
git tag v0.1.0
git push origin v0.1.0
```

Announce the update with the CHANGELOG entry as the release notes.

---

## Releasing an update

1. Make changes on a feature branch.
2. Bump version in `package.json` and `BastionAutoOpen.cs`.
3. Update `CHANGELOG.md`.
4. Run `verify-e2e.sh` — all green.
5. Run `pack.sh` — new tarball in `dist/`.
6. Validate in a clean Unity project.
7. Publisher portal → select the package → **Upload new version** → upload tarball.
8. Submit for review.
9. After approval: `git tag v<version> && git push origin v<version>`.

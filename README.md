<div align="center">

<img src="Assets/_PlushParade/Resources/ParadeUI/Logo.png" width="320" alt="Plush Parade logo">

# Plush Parade

**A tactile 3D portrait puzzle game built in Unity where plush toys ride a moving conveyor loop into matching packing boxes.**

[![Release v1.0.0](https://img.shields.io/badge/release-v1.0.0-d64178?style=for-the-badge)](https://github.com/tHEtRICKsTER-N/Plush-Parade/releases/tag/v1.0.0)
[![Unity 6000.7.0f1](https://img.shields.io/badge/Unity-6000.7.0f1-222222?style=for-the-badge&logo=unity)](https://unity.com/)
[![Android 8.0+ ARM64](https://img.shields.io/badge/Android-8.0%2B%20ARM64-3ddc84?style=for-the-badge&logo=android&logoColor=white)](https://github.com/tHEtRICKsTER-N/Plush-Parade/releases/download/v1.0.0/PlushParade.apk)
[![Edit Mode Tests](https://img.shields.io/badge/Tests-101%20Edit%20Mode-387eb8?style=for-the-badge)](#testing--verification)

**[Download Android APK (v1.0.0)](https://github.com/tHEtRICKsTER-N/Plush-Parade/releases/download/v1.0.0/PlushParade.apk)** · **[Release Notes](https://github.com/tHEtRICKsTER-N/Plush-Parade/releases/tag/v1.0.0)** · **[Architecture](#architecture)** · **[Developer Handbook](Documentation/index.html)** · **[Open in Unity](#run-in-unity)**

</div>

---

<p align="center">
  <img src="Documentation/guide/parade-start.png" width="22%" alt="Plush Parade main menu">
  <img src="Documentation/guide/tools-ready.png" width="22%" alt="Level 2 board with all three Button Garland tools">
  <img src="Documentation/guide/tools-hint.png" width="22%" alt="Hint tool animating a pointing hand over a suggested box">
  <img src="Documentation/guide/tools-thimble.png" width="22%" alt="Thimble tool circling one toy in each eligible box">
</p>

## Overview

Plush Parade reimagines the conveyor-loop sorting mechanic in a cozy **maple sewing workshop**. Tap packing boxes to dispatch front-row plush toys onto a clockwise conveyor belt. When a toy passes a box matching its species, it hops inside. Pack **8 matching toys** into each box to seal the parcel — without jamming the belt.

Built with a **strictly decoupled, deterministic C# simulation core** (`PlushParade.Core`, zero Unity dependencies), data-driven levels, custom Blender 3D models, seeded puzzle generation with replay verification, a custom visual Level Studio inside Unity Editor, and an offline interactive developer handbook.

## Key Features

- **Three escalating levels with distinct layouts:** 14-slot, 22-slot, and 20-slot conveyor loops authored as Unity assets and validated against winning replays.
- **Custom obstacle — Stitched Together (Level 3):** Exposed thread links two adjacent groups inside a box so they must be released together, doubling capacity cost and creating tight belt-management decisions.
- **Deterministic headless core (`PlushParade.Core`):** Runs independently of Unity scenes with tick-based simulation, immediate slot reservations, ordered events, private simulation copies for hints/previews, and reproducible command replays.
- **Seeded puzzle generation:** Species shuffling, structural validation, and timed-solution verification guarantee every generated board is winnable.
- **Button Garland power-ups (Level 2+):** Hint, Thimble, and Scissors unlock together from Level 2 with clear **on-board visual cues** — an animated pointing hand for Hint and pulsing rings around individual toys for Thimble and Scissors. Each attempt grants one information use and one board change.
- **Custom Unity Level Studio:** Visual board preview, click-to-test sandbox, row editing, stitch toggles, and seed pinning without editing code.
- **Tactile workshop polish:** Custom Blender toy, parcel, conveyor, and prop rigs, baked contact shadows, distance-field readiness silhouettes, six animal departure calls, an interactive saluting nutcracker guard, stitched curtain transitions, persistent audio/vibration/FPS settings, and campaign save/replay.

---

## Download & Play on Android

> **Direct APK Download:** [`PlushParade.apk` — Release v1.0.0](https://github.com/tHEtRICKsTER-N/Plush-Parade/releases/download/v1.0.0/PlushParade.apk)

| Property | Value |
| --- | --- |
| Package ID | `com.plushparade.game` |
| Version | `1.0.0` (versionCode `1`) |
| Architecture | ARM64 (`arm64-v8a`) |
| Android Compatibility | Android 8.0+ (`minSdk 26`, `targetSdk 36`) |
| Build Type | Non-development IL2CPP release build (debug-signed for direct sideloading) |
| Size | 40.85 MB (`42,836,887` bytes) |
| SHA-256 | `B2B63CA6E612359C26505CDACB2EA9AD9ACDF85D5D9A8598A4A9156E392188D4` |

### Install steps
1. Download **`PlushParade.apk`** from the [v1.0.0 Release](https://github.com/tHEtRICKsTER-N/Plush-Parade/releases/tag/v1.0.0) on an ARM64 Android 8.0+ phone.
2. Open the APK with the Android package installer (allow *Install unknown apps* if prompted).
3. Launch **Plush Parade** from your home screen.

### How to play
1. Tap **Tap to Play** on the main menu and follow the pointing hand to dispatch your first group.
2. Watch free space on the conveyor — queued departures reserve belt slots immediately.
3. Pack **8 matching toys** into each box to seal it. Leaving a full belt unable to complete a lap loses the attempt.
4. From **Level 2**, use the **Button Garland** tray:
   - **Hint** — points directly to a suggested box with an animated hand.
   - **Thimble** — circles single front toys so you can send just **one** toy instead of a full batch.
   - **Scissors** — snips exposed **Stitched Together** thread pairs on Level 3 (even when the belt is full).
5. Each attempt allows **1 information use** (Hint) and **1 board change** (Thimble or Scissors). Restart restores both uses.

Progress (current stage and seed) persists automatically via `PlayerPrefs`. Open **Pause** to restart the same seed, tune Music / Sound Effects / Voice / Vibration / FPS target, or return home.

---

## 3-Tab Dashboard (`Levels` | `Toys` | `Power-Ups`)

`feature/n-level-dashboard` turns Plush Parade into a **seedless, ScriptableObject-driven N-level system** with dynamic **Toy** and **Power-Up** catalogs managed entirely in the custom **Level Dashboard** (`Plush Parade → Level Editor`):

<p align="center">
  <img src="Documentation/guide/level-dashboard.png" width="32%" alt="Levels tab inside the Level Dashboard">
  <img src="Documentation/guide/toys-dashboard.png" width="32%" alt="Toys tab inside the Level Dashboard">
  <img src="Documentation/guide/powerups-dashboard.png" width="32%" alt="Power-Ups tab inside the Level Dashboard">
</p>

- **Levels tab (`LevelAsset`):** One asset = one complete level (`RouteSpec` loop & docks, optional custom `BoardLayout` prefab, `ms/slot`, `StitchPolicy`, box contents, optional music/room overrides). Full CRUD + `↑/↓` reorder, `Duplicate`, `Delete`, live **Edit Layout** slot toggling, one-click **Remove N unmatched boxes**, seedless **Shuffle Colors**, **Check Solvable** (`SolvabilitySolver.cs` with copyable verified move steps), isolated **Test Level**, and **Play Level in Parade**.
- **Toys tab (`ToyCatalog` / `ToyDefinition`):** Add custom **Toy #8+** with zero Core edits (`NextId()` preserves IDs `1–7`), assign Prefab, `56×56` Portrait Texture, Call Clip, Swatch Color, and click **Bake Silhouettes** to regenerate a dynamic **4×N** linear distance atlas and sync `_Cols`, `_Rows`, and `_AtlasWidth` onto `Silhouette.mat`.
- **Power-Ups tab (`PowerUpCatalog` / `PowerUpDefinition`):** Dynamic `List<PowerUpDefinition> tools` (zero fixed `[5]` arrays) with `[Min(1)] stage`, `enabled`, `experimental`, `charges`, `56×56` Icon Sprite, `buttonFill` / `buttonEdge` colors, `modelScale`, and hint/description copy. Reorder, duplicate, disable, or delete entries without touching code (new mechanics still need one Core rule handler).
- **Read-only at runtime & auto-refreshing in Editor:** `asset.Convert()` builds an immutable `LevelDefinition` copy; `CampaignSave` and `GameBootstrap` adapt dynamically to `Campaign.Count`; `DashboardAssetWatcher` invalidates cached validation on external asset edits.

---

## Architecture

Game rules live in an embedded Unity package (`Packages/com.plushparade.core`) with **zero `UnityEngine` references**. Unity handles input, rendering, audio, animations, and level authoring through thin coordinator and presenter layers.

```mermaid
flowchart LR
    subgraph Core["PlushParade.Core (Pure C#, no UnityEngine)"]
        Defs["Definitions & Validators"]
        State["GameState & Snapshots"]
        Session["GameSession (Tick Engine)"]
        Powers["PowerUps (Allowances & Previews)"]
        Defs --> State --> Session
        Powers --> Session
    end

    subgraph Runtime["Unity Runtime Layer"]
        Boot["GameBootstrap (Flow, Settings, Tools, Garland)"]
        Gen["PuzzleGenerator"]
        Board["BoardPresenter & MovingBelt"]
        HUD["HudPresenter, HudView & WorkshopRoom"]
        FX["Feedback, GuardView & Silhouette"]
    end

    subgraph Data["Data & Editor Tooling"]
        Assets["Campaign & Level Assets"]
        Catalog["PowerUpCatalog & Prefabs"]
        Studio["LevelStudio & Inspectors"]
    end

    Assets --> Gen --> Session
    Catalog --> Boot
    Studio -.->|edits / previews| Assets
    Boot --> Session
    Session -->|ordered events| Boot
    Boot --> Board
    Boot --> HUD
    Boot --> FX
```

### Where to read the code

All 60 project C# scripts (Core, Runtime, Editor, and Edit Mode tests) plus `StylizedLitGUI.cs` (61 total) are documented with XML `<summary>` comments on types, fields, properties, and methods, inline step comments inside functions, and Unity `[Tooltip]` attributes on Inspector-visible fields (`PlushParade.Core` stays free of `UnityEngine` references and uses XML/inline comments only).

| Area | Entry points |
| --- | --- |
| Pure rules, clock & solver | [GameSession.cs](Packages/com.plushparade.core/Runtime/GameSession.cs), [GameState.cs](Packages/com.plushparade.core/Runtime/GameState.cs), [Definitions.cs](Packages/com.plushparade.core/Runtime/Definitions.cs), [SolvabilitySolver.cs](Packages/com.plushparade.core/Runtime/SolvabilitySolver.cs) |
| Power-up allowances & sims | [PowerUps.cs](Packages/com.plushparade.core/Runtime/PowerUps.cs) |
| Scene lifecycle & input | [GameBootstrap.cs](Assets/_PlushParade/Scripts/Runtime/GameBootstrap.cs), [GameBootstrap.Flow.cs](Assets/_PlushParade/Scripts/Runtime/GameBootstrap.Flow.cs) |
| Button Garland & catalogs | [GameBootstrap.Tools.cs](Assets/_PlushParade/Scripts/Runtime/GameBootstrap.Tools.cs), [GameBootstrap.Garland.cs](Assets/_PlushParade/Scripts/Runtime/GameBootstrap.Garland.cs), [PowerUpCatalog.cs](Assets/_PlushParade/Scripts/Runtime/PowerUpCatalog.cs), [ToyCatalog.cs](Assets/_PlushParade/Scripts/Runtime/ToyCatalog.cs) |
| Settings, FPS & saves | [GameBootstrap.Settings.cs](Assets/_PlushParade/Scripts/Runtime/GameBootstrap.Settings.cs), [FrameRatePolicy.cs](Assets/_PlushParade/Scripts/Runtime/FrameRatePolicy.cs), [CampaignSave.cs](Assets/_PlushParade/Scripts/Runtime/CampaignSave.cs) |
| Levels & route building | [LevelAsset.cs](Assets/_PlushParade/Scripts/Runtime/LevelAsset.cs), [RouteBuilder.cs](Assets/_PlushParade/Scripts/Runtime/RouteBuilder.cs), [PuzzleGenerator.cs](Assets/_PlushParade/Scripts/Runtime/PuzzleGenerator.cs) |
| Board, belt & workshop | [BoardPresenter.cs](Assets/_PlushParade/Scripts/Runtime/BoardPresenter.cs), [MovingBelt.cs](Assets/_PlushParade/Scripts/Runtime/MovingBelt.cs), [PackingView.cs](Assets/_PlushParade/Scripts/Runtime/PackingView.cs), [WorkshopRoom.cs](Assets/_PlushParade/Scripts/Runtime/WorkshopRoom.cs) |
| 3-tab Dashboard & baker | [LevelStudio.cs](Assets/_PlushParade/Scripts/Editor/LevelStudio.cs), [LevelStudio.Toys.cs](Assets/_PlushParade/Scripts/Editor/LevelStudio.Toys.cs), [LevelStudio.PowerUps.cs](Assets/_PlushParade/Scripts/Editor/LevelStudio.PowerUps.cs), [Inspectors.cs](Assets/_PlushParade/Scripts/Editor/Inspectors.cs), [SilhouetteBaker.cs](Assets/_PlushParade/Scripts/Editor/SilhouetteBaker.cs) |
| Audio & feedback | [Feedback.cs](Assets/_PlushParade/Scripts/Runtime/Feedback.cs), [DepartureCalls.cs](Assets/_PlushParade/Scripts/Runtime/DepartureCalls.cs), [GuardView.cs](Assets/_PlushParade/Scripts/Runtime/GuardView.cs) |

---

## Run in Unity

### Requirements
- **Unity `6000.7.0f1`** with **Android Build Support** (SDK, NDK, and OpenJDK)

### Quick start
1. Clone the repository and open the root folder in **Unity Hub**.
2. Open [`Assets/_PlushParade/Scenes/Parade.unity`](Assets/_PlushParade/Scenes/Parade.unity).
3. Switch the Game / Simulator view to a **portrait** aspect ratio (e.g., `1080 × 2280`) and press **Play**.

### Repeatable review setup
Select **Plush Parade** in the Hierarchy:
- Set **Fixed Seed** to `427` and **Start Level** to `2` (or `3` to jump straight to **Stitched Together**).
- Restore **Fixed Seed** to `0` and **Start Level** to `1` to return to normal saved campaign play.

### Development build extras
Enable **Development Build** in **File → Build Profiles → Android** (or in the Editor before Play Mode) to unlock:
- Live **FPS** counter and quick **WIN** shortcut in the safe-area header.
- **Tools** debug menu with preset Level 3 scenarios and experimental **Spyglass** (ghost lap forecast) and **Stopper** (skip next catch) tools.

These controls are compiled out / hidden in the `v1.0.0` release APK.

---

## Testing & Verification

Run the **PlushParade** Edit Mode suite via **Window → General → Test Runner → EditMode**:

| Suite | Location | Tests | Coverage |
| --- | --- | ---: | --- |
| Pure Core | [`Packages/com.plushparade.core/Tests/Editor`](Packages/com.plushparade.core/Tests/Editor) | 36 | Assembly isolation (no Unity refs), definitions, clock/ticks, reservations, releases, port ordering, power-up allowances |
| Unity Editor & Runtime | [`Assets/_PlushParade/Tests/Editor`](Assets/_PlushParade/Tests/Editor) | 65 | `LevelAsset` conversion & immutability, `RouteSpec` preset parity, Dashboard CRUD, `ToyCatalog` custom IDs, dynamic `PowerUpCatalog` entries, `SolvabilitySolver` proofs, dynamic N-level saves, portrait safe areas, front-end flow, Button Garland, workshop & departure calls |
| **Total** | | **101** | **100 passed + draft Level 4 flagged** |

Play Mode checks covered startup flow, settings persistence, pause/resume, same-seed restart, replay with a new seed, Hint pointing-hand cue, and single-toy Thimble releases.

### Build an APK yourself
1. Open **File → Build Profiles → Android** (`Assets/Settings/Build Profiles/Android™.asset`).
2. Confirm **Development Build** and **Build App Bundle** are **unchecked**.
3. Build [`Assets/_PlushParade/Scenes/Parade.unity`](Assets/_PlushParade/Scenes/Parade.unity) to an `.apk` (application identifier: `com.plushparade.game`).

### Known limitations & follow-ups
- **Physical Android profiling pending:** Frame pacing, static rail batching (`PARADE_BATCH_RAILS`), touch latency, haptics, and background/resume audio still need testing on physical hardware.
- **Bear voice clip unassigned:** Six of seven animal departure calls are included; Bear uses the wooden landing sound.
- **Experimental tools:** **Spyglass** and **Stopper** remain gated to Development Builds.

---

## Documentation

| Document | Contents |
| --- | --- |
| [**Documentation/index.html**](Documentation/index.html) | Full offline developer handbook — open directly in a browser (no server needed). Includes an interactive architecture map, numbered editor walkthrough, searchable script encyclopedia, FAQs, and screenshots. |
| [docs/README.md](docs/README.md) | Documentation index & working agreements |
| [docs/GAME_DESIGN.md](docs/GAME_DESIGN.md) | Rules, level progression & edge cases |
| [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) | Contracts, ownership & timing specification |
| [docs/ASSETS.md](docs/ASSETS.md) | 3D model, texture, shader, and audio register |
| [docs/DEV_LOG.md](docs/DEV_LOG.md) | Milestone history & verification notes |
| [docs/NEXT_SESSION.md](docs/NEXT_SESSION.md) | Hardware validation checklist & open items |
| [Quack-Sort-Observations.md](Quack-Sort-Observations.md) | Reference mechanic research notes |

---

## Credits & Licensing

- **3D Models & Workshop Art:** Original assets authored in Blender (source `.blend` files in [`Art/Blender/`](Art/Blender/)).
- **Menu & Launcher Artwork:** AI-generated illustrations tailored to the workshop theme.
- **Third-party Packages:** Bundled third-party shaders, tweening, and audio assets retain their respective original licenses. To keep the public repository clean and respect redistribution terms, unused Asset Store demo folders (`Assets/Lana Studio/` and unused tracks in `Assets/Free UI Click Sound Effects Pack/`) are excluded via `.gitignore`; only the three referenced UI/landing WAV clips are tracked.
- **Source Note:** Provided for review and portfolio evaluation. No open-source license has been assigned yet.

# Development log

## 001 · Research and project setup

- Read the [assignment](Assignment.pdf). Reviewed walkthroughs for levels 1–15 and played 6–15 on Android 2.5.0. [Device notes](../Quack-Sort-Observations.md) include the full-track recovery test.
- Selected a plush toy packaging workshop. Plush Parade is a working title. The obstacle, final art style and timing remain provisional.
- Initialized local Git on main and prepared the docs and ignore rules. No remote configured.
- Blender production and Unity architecture have not started. The first review is a pink bunny, open and wrapped box, belt and port.

## 002 · 2026-12-27 · First art study

Live Blender MCP found a clean startup scene. Kept it separate in Art/Blender/PlushParade.blend. Built T01, B01, B02, C01, C03 and C04 with Art/Textures/Parade.png. Lifted the cheek patches and daisy, curled one ear, reshaped the bow and opened the dock rail. At 71° elevation all eight faces read in Art/Previews/Phone.png. See Bunny.png and Parade.png alongside it. I-02 still needs mixed testing and I-05 needs interchange checks.

## 003 · 2026-12-27 · Roster, layouts and FBX review

- Added T02–T07 including optional cat, C01 dock variant, C02 and S01 to [the studio](../Art/Blender/PlushParade.blend). Adjusted frog pupils and fox cheek panels. Narrowed elephant ears after measuring 0.965 against the 0.95 cell pitch. Reduced visible grain across the base and broadened lighting for layout renders.
- Inspected [mixed greyscale](../Art/Previews/Mixed_Grey.png), [three boxes](../Art/Previews/Three.png), [six boxes](../Art/Previews/Six.png) and [dense greyscale](../Art/Previews/Six_Grey.png). These are static art tests. I-02 remains provisional, especially for low colour discrimination.
- Reimported T01, B01 and C02 in isolation before bulk export. The first reduced bunny showed broken topstitching and ear clipping. Switched to per-part reduction and lifted the lining. Inspected [the corrected import](../Art/Previews/RoundTrip.png). All 15 final exports matched bounds, origins and triangle totals on reimport. Each contained meshes only, UVs, nonzero polygon normals and one material with a resolved texture. See [measurements](ASSETS.md).
- Next review the look, dense layout and I-01 obstacle choice. No Unity work or publishing. I-05 awaits engine testing.

## 004 · 2026-12-27 · Unity art import

Imported 15 FBXs and the atlas into Assets/_PlushParade/Art via Unity CLI 1.4.0 with Pipeline 1.2.0 in Editor 6000.7.0f1. Graphify found template scripts only, checked against source and SampleScene. A script reload interrupted the first inspection. After readiness returned, verified 31 renderers with meshes and shared URP material, atlas binding, model dimensions, identity roots and four flap origins. All 16 source hashes matched. Console showed zero errors and warnings. No gameplay scripts, scenes or custom prefab wrappers added. Next use [the architecture handoff](ARCHITECTURE_HANDOFF.md).

## Future entries

Record the date, milestone, files changed, decisions, checks actually run, unresolved issue IDs and next action. For art reviews include paths to editable sources and previews.

## 005 · 2026-12-27 · Architecture agreement and UI handoff

- Recorded the agreed high-level architecture: pure C# gameplay simulation, authoritative session state, Unity presentation and coordination, explicit gameplay time, lightweight MVP UI and prefab-authored UI.
- Reworked the architecture handoff to distinguish agreed foundations from gameplay decisions that remain open.
- Added the Google Stitch UI design prompt in [UI_HANDOFF.md](UI_HANDOFF.md), and linked both handoffs from the docs index. Updated the plan to place UI design before detailed gameplay architecture.
- Documentation only. No Unity project files or gameplay code changed. Git status could not be read because the repository reports a different Windows owner; no Git configuration was changed.

## 006 · 2026-12-27 · Stitch review and milestone plan

- Reviewed the stitched HUD, recoverable belt feedback, restart policy, tactile button states and win/loss panels. Prepared the group finale and first-tap plus two alternative obstacle hints. See [UI specification](UI.md) and [milestones](PLAN.md).
- Preserved seven review sheets and nine transparent button studies under docs/UI. Stitch provided visual concepts. Production portraits will use the original Blender models. Browser previews simulated motion on the static six-box render. No Unity implementation, DOTween installation or Android validation in this pass.
- Graphify found no C# files in the current Assets tree. The earlier template scripts were already absent locally. Checked SampleScene references against package metadata for camera, light and volume. Graphify built graphify-out/current/graph.json from local document links, art inventory and saved scene references (77 nodes, 110 edges). Graphify explain confirmed the three scene references. The earlier preimport snapshot is historical. Keep generated graphs outside Assets and out of Git.
- Next chat is M1 only. Settle I-01 and I-03, define I-04 tests and document the detailed architecture before implementing.

## 007 · 2026-12-27 · M1 architecture and handoff

- Recorded the approved contracts in [architecture](ARCHITECTURE.md) and the [M2 handoff](M2_HANDOFF.md). Updated README, PLAN, GAME_DESIGN, ARCHITECTURE_HANDOFF, UI, ASSETS and ISSUES. M3 authors logical anchors and M5 adds visuals to the same prefabs.
- I-01 resolved. One buried Stitched Together link changes release eligibility and reuses ordinary transit. No equivalent in the documented first 15 levels. Later footage could not be verified. The user accepted that evidence limit. O01 remains unbuilt.
- I-03 resolved. Count reserved and moving toys once, permit individual departures, accept arrivals during release and allow normal source collection after a lap. Walked through two bunnies completing six with a spare source on paper.
- Defined I-04 tests for a complete blocked lap after final insertion, partial-capacity blockage and recovery on the last tick. No fixed timeout. M2 tests and M3 timing measurements remain pending, as do I-02, I-05, I-06 and I-07.
- Graphify detected no C# files under Assets, consistent with the local source inventory. Refreshed graphify-out/current/graph.json from document links, inventory and saved scene references outside Assets and Git. Graphify explain identified SampleScene's three references. Checked the saved GUIDs against the installed camera, light and volume script metadata and source declarations. No gameplay dependencies exist in the working Assets tree.
- Documentation only. No Editor operations, runtime tests, level replays or device checks. Next chat is M2 only. Existing template deletions and untracked .agents files are outside the milestone.

## 008 · 2026-12-27 · M2 simulation and Edit Mode verification

- Added the embedded [Core package](../Packages/com.plushparade.core) and Editor-only tests. GameSession owns reservations, movement, collection, completion and terminal events. See [M2 decisions and coverage](M2_HANDOFF.md#verified-in-m2).
- Unity CLI 1.4.0 connected to Unity 6000.7.0f1 with Play Mode stopped. Ran `unity recompile .` and `unity command test run --mode editor --filter-type assembly --filter PlushParade.Core.Tests --format json`. Final run passed 30 of 30, including a reflection check of the compiled Core references for UnityEngine and UnityEditor. Local output is in `Logs/M2-tests.json` outside Git. Final console status showed zero errors. Earlier compiles warned about static cleanup in the existing DOTweenModuleUtils.cs (UAL0010 and UAL0013).
- Two initial fixture failures exposed valid extra collections. Kept a different group at the departure port to test scattered vacancies and separated simultaneous crossings to test a collection that leaves a stitch unaffordable. Both passed after correcting the fixtures.
- Ran `graphify update Packages/com.plushparade.core --no-cluster` with GRAPHIFY_OUT set to the absolute workspace path for `graphify-out/m2`. Graphify reported 193 nodes and 455 edges. Checked GameSession links to GameState, BoxState, GameEvent and test construction against source. Compared Graphify's SampleScene findings with all three saved script GUIDs and installed metadata and declarations for Volume, UniversalAdditionalCameraData and UniversalAdditionalLightData. No gameplay scene reference.
- M3 remains pending. No levels, runtime coordination, presentation, art changes or device checks in M2. I-04 still needs layout timing measurements.

## 009 · User-directed playable game handoff

- The user replaced the M3-only stop with a continuous implementation run targeting a playable Level 1 first and the complete game afterward. See [current handoff](PLAYABLE_HANDOFF.md).
- This update covers planning and documentation only. No project code, levels or scenes were authored and no Unity tests were rerun. Preserve the observed ProjectSettings/ProjectSettings.asset modification.

## 010 · 2026-12-27 · Playable campaign

- Added the Parade scene, assets, layout tooling, GameSession coordinator, animation, HUD and replays. Preserved Core. Live Blender MCP rendered three result portraits.
- Verified 30 Core and 13 Runtime Edit Mode tests. Played three wins, a blocked loss, restart and a fresh run via Unity CLI. See [play instructions and waits](PLAY.md) for I-04 and I-06.
- Checked Graphify dependencies against source and scene GUIDs. Fixed inner clearance, bend spacing and Play Mode teardown. Mobile testing remains open.

## 011 · 2026-12-27 · Visual editing

- Added LevelStudio with board selection, toy palette, group editing, Undo, duplication, validation and isolated playtesting. Verified a pair addition, Undo and a test release on a temporary puzzle. Seven toy portraits came from live Blender MCP.

## 012 · 2026-12-27 · Portrait and handoff

- Integrated the Android profile and simulator definitions. Added portrait startup, shared safe-area sizing, full-width header and sliced meter caps. Removed conflicting experimental HUD scene overrides.
- All 30 Core and 21 Runtime tests passed, including eight portrait cases. Verified the meter in Play Mode and a three-tap Level 1 win. No current console errors. Hardware and build checks remain open under I-07.
- Next work is [sound and effects](POLISH_HANDOFF.md) using the assets the user supplies.
- The next session also covers a design discussion about runtime layout generation and shared editor previews. Existing prefabs remain active.

## 013 · 2026-12-27 · Generated campaign, presentation and handbook

- Replaced runtime level prefabs with generated routes and replay-checked puzzles. The editor shares the generator and can pin a campaign seed. The old catalogue remains for regression tests.
- Applied Stylized Lit across 15 models, added release outlines, moving trays, an animated tutorial, side confetti, tap bursts, landing smoke, camera shake, haptic hooks, click sounds and three stage tracks.
- Added the offline [handbook](../Documentation/index.html), search, script links, editor capture and interactive release example. AGENTS.md requires ongoing updates.
- Verified 54 Edit Mode tests including 32 seeds per stage. Prior Play Mode checks covered three wins, the finale, retry and new seeds. Subsequent checks confirmed preview counts, moving tread, paused motion and music transitions. The closing Unity console check showed zero errors and warnings. Hardware and player builds remain open.
- [Next session](NEXT_SESSION.md) explores the board surroundings, animal sounds and an optional nutcracker interaction. No gameplay changes were made during closeout.

## 014 · Developer handbook reference update

- Moved the local site into [Documentation](../Documentation/index.html). Supporting Markdown notes stay in docs. Updated project instructions and cross-links.
- Added a numbered editor map, an architecture walkthrough, a searchable script encyclopedia and developer FAQs. Gameplay and Unity assets are unchanged.

## 015 · 2026-12-27 · Maple Workshop prototype

- Created seven models and a shared atlas through Blender MCP. Parade uses S03 and three Inspector presets. GameBootstrap fits WorkshopRoom after the camera and clears the room with its route. Core, generator, Level Editor and player controls are unchanged.
- Graphify connected WorkshopRoom to GameBootstrap and Workshop.Configure. Verified source and saved Parade references. Compared seed 427 in Play Mode across all stages and a synthetic inset. The first pale tabletop blended with kraft boxes, so the review build uses a deeper rose maple finish.
- Checked 72 prop bounds across three stages and eight portrait profiles, all 14 box picks, a Level 1 release, Level Editor trial, Pin and undo. 55 Edit Mode tests passed. DOTween emitted UAL0010 and UAL0013 during earlier recompiles. Closing test console reported zero errors and warnings. One Level 3 sample added four draw calls and 12,288 triangles. Android hardware performance is unverified.
- Updated the [offline handbook](../Documentation/index.html#maple) and checked local links, navigation, FAQ, release example, editor map and script filtering in headless Edge. Await the visual review before audio and interactive prop work.

## 016 · 2026-12-28 · Maple Workshop refinement

- Preserved the rose-maple bench. Blender MCP added a locomotive, rings, button details, guard trim and a soft shadow atlas. S11 adds vertex alpha beneath boxes. MapleAtelier.blend preserves editable models. The camera keeps real-time shadows off. The brighter key light and baked shadows gave 161 draw calls on Level 2 versus 254 in the whole-scene shadow experiment. Level 3 rose from 162 to 174 calls versus the first prototype. Android performance remains open.
- WorkshopRoom, Workshop.Configure and Parade now include Companion and Packing Shade. Graphify confirmed the two consumers against source. Checked serialized references after reopening. At seed 427 all 14 box picks passed. Across eight portrait profiles, 95 visible props fit and one was hidden. Checked hint suppression and a live Level 1 release. All 56 Edit Mode tests passed. Existing DOTween static cleanup warnings appeared on recompile. Final console check showed zero warnings and errors.
- Verified the updated handbook locally in Edge, including navigation, release example, editor map, FAQs, script filtering and linked files. See the [comparison](../Documentation/index.html#maple) and [review handoff](NEXT_SESSION.md). The guard remains static pending visual approval.

## 017 · 2026-12-28 · Character audio and ready silhouettes

- Approved workshop retained. Sound supplied six calls, trimmed and balanced to short mono PCM. Sound blocked the bear clip. Slot 3 stays empty. BoardPresenter uses DepartureCalls to mark first transit IDs, including both stitched groups. Feedback uses three channels, a 140 ms start spacing, gain 0.39 and ±3.5% pitch variation. Core and the generator are unchanged.
- Replaced the runtime cotton outline clone with a separate textured quad. SilhouetteBaker projects the seven meshes at 64° and fills interior gaps before computing exterior distances. Rebuild via Plush Parade → Bake Toy Silhouettes after a mesh change. See [comparison](../Documentation/guide/outline-comparison.png).
- Graphify confirmed the BoardPresenter dependency. Checked the saved scene, clip order and shared material. Seed 427 captured all stages. Two frogs removed two rims, played one call on entry and left no pending sound after pause and reset. All 61 Edit Mode tests passed. Fixed a shader line-ending warning. The final shader check and live console showed zero current errors and warnings. The CLI history retains the earlier warning.
- Checked local handbook links, the three-second preview, search filter, FAQ, map and release example in Edge. Phone playback and Android profiling remain open. Next review the calls and rim before implementing the guard.

## 018 · 2026-12-28 · Interactive guard and milestone handoff

- Blender MCP in background mode saved a separate SalutingGuard.blend, split S06 at the shoulder and exported S12_Glint. GuardView schedules a 730 ms salute, small bounce, original Sound clack and three reusable glints. The contact shadow stays on the floor.
- GameBootstrap.Press gives controls and boxes priority. HudView protects non-button HUD regions. WorkshopRoom clips the screen target to the free slot. The guard has no collider or Core reference. Graphify found 414 nodes and 913 edges in the scripts graph. Checked the GuardView links against the C# and the saved guard, glint and clack references in Parade.
- The Unity CLI pointer simulation reached the guard through the Input System without a physics hit. Verified rapid taps, pause, hidden guard, board changes, blocked loss, retry and finale. Matched seed 427 tick traces with and without 30 guard salutes. Stages won at 22, 76 and 105 ticks. Checked 14 box picks and eight portrait profiles. 63 Edit Mode tests passed. Saved defaults remain Fixed Seed 0 and Start Level 1.
- Existing DOTween lifecycle warnings appeared during compilation. Accelerated replay caused a tween capacity warning. Normal-speed verification ended at the rest pose with no active stars or puzzle progress. The final live console had zero current errors and warnings. Tested the [offline handbook](../Documentation/index.html#guard) in Edge including preview playback, links, FAQs, script filter, map and release demo.
- The bear call is still missing. [Next session](NEXT_SESSION.md) covers Android performance, device audio and physical input. No player build or physical device verification in this pass.

## 019 · 2026-12-28 · Development build controls

- Added [FPS and WIN](../Documentation/index.html#development) to the safe-area header. DevelopmentHud uses existing sprites and fonts. GameBootstrap checks eligibility before opening the standard completion panel. Core and the saved scene are unchanged.
- Refreshed Graphify and checked HudView against Parade. All 63 Edit Mode tests passed. Unity CLI pointer checks at 1080 × 2280 covered all three stages, Replay, Next and Play Again. With Development Build off, both controls disappeared and a direct Win command was ignored. Restored the original disabled flag. Two DOTween lifecycle warnings during compilation. Final console clean.
- The user will build and test on Android. [Next session](NEXT_SESSION.md) starts power-up design.

## 020 · Power-up gameplay prototype

- Added a [temporary tray](../Documentation/index.html#next), shared allowances, simulation copies, bounded Hint, single-toy Thimble and exposed Scissors. Spyglass and Stopper are opt-in experiments. Added Level Studio trial controls, seven development scenario buttons and an Inspector catalog. The saved Parade scene gained only the catalog reference.
- The Unity CLI baseline passed 63 Edit Mode tests. The expanded suite passed 72, including predictions on five seeds per stage. At 1080 × 2280, simulated taps opened Tools, cancelled and used Thimble, cut at 20/20, previewed a lap and armed Stopper at A. The CLI warned that the manual Input System controls have no UI raycast receiver. Live state confirmed the actions. Two known DOTween lifecycle warnings appeared during compilation.
- Verified the handbook offline in Edge, including links, navigation, script filtering, the release demo and the allowance example. Await gameplay review before tray art. Device performance and physical input remain open.

## 021 · Sewing Tray review

- Gameplay approved. Captured the three boards at seed 427 with the official Unity CLI. Hid the prototype tray in Play Mode and captured alternate lower-prop states for levels 2 and 3. Restored Development Build. No scene or runtime changes.
- Added an [offline comparison](../Documentation/guide/tray-review.html) of three treatments. Checked controls, image loading, bounds, category locks and selection at 360 and 1180 CSS pixels wide. These are browser layout checks. The Unity captures use one 1080 × 2280 profile. Await visual approval before producing models.

## 022 · Button Garland integration

- Integrated option B with original Blender models and icons, articulated Scissors, contextual locks and locally saved lessons. See the [three Unity captures](../Documentation/guide/garland-review.png) at seed 427. Spyglass and Stopper remain development experiments. Test boards cannot advance the campaign and tool updates skip the menu when there is no active session.
- The official Unity CLI passed 78 of 78 Edit Mode tests in an isolated copy. A separate temporary Play Mode test passed from Home through a full-belt cut, pause and resume, charge reset, Hint and return home. Blade separation reached 34 degrees while simulation ticks stayed fixed. Two DOTween lifecycle warnings appeared during earlier compilation. The offline handbook passed 153 local reference checks and interactive examples in Edge.
- The three generated workshop sounds could not be transferred locally. Tool cues use the existing click until Sound fields are assigned. Android builds, frame pacing, touch, vibration and device audio remain for the [hardware review](NEXT_SESSION.md).


## 023 · 2026-12-29 · GitHub release, README & documentation audit

- Unlocked Hint, Thimble and Scissors from Level 2 with on-board cues (pointing hand for Hint, pulsing circles for Thimble and Scissors). All 90 Edit Mode tests (36 Core + 54 Editor/runtime) pass in Unity 6000.7.0f1.
- Excluded unused third-party Asset Store folders (`Assets/Lana Studio/` and unused files in `Assets/Free UI Click Sound Effects Pack/`) via `.gitignore`, keeping only the three referenced SFX WAVs tracked in Git.
- Verified `Build/PlushParade.apk` (42,836,887 bytes / 40.85 MB, `com.plushparade.game`, `versionCode 1`, `versionName 1.0.0`, ARM64-only, `minSdk 26`, `targetSdk 36`, non-debuggable, 0 corrupt ZIP entries, SHA-256 `B2B63CA6E612359C26505CDACB2EA9AD9ACDF85D5D9A8598A4A9156E392188D4`).
- Updated [README.md](../README.md), [developer handbook](../Documentation/index.html), [asset register](ASSETS.md), [project notes](README.md) and [release handoff](NEXT_SESSION.md) to fix stale test counts (78 → 90), unlock descriptions and broken image/asset links (`Art/Branding/Launcher.png`, `PowerUps/Materials/Enamel.mat`, `PowerUps/Icons/*.png`).
- Completed merge with `origin/main`, pushed to `tHEtRICKsTER-N/Plush-Parade`, tagged `v1.0.0` and published `PlushParade.apk` as a GitHub Release. Physical Android device validation and the Bear departure clip remain open.


## 024 · 2026-12-29 · XML docs, inline comments & Inspector tooltips

- Added XML `<summary>` comments on types, fields, properties and methods, inline step comments inside functions, and Unity `[Tooltip]` attributes on Inspector-visible fields across all 56 project C# scripts (`Packages/com.plushparade.core/`, `Assets/_PlushParade/`, and `Assets/StylizedShader/Editor/StylizedLitGUI.cs`): 795 `<summary>` tags, 244 inline `//` comments and 116 `[Tooltip]` attributes.
- Kept `Packages/com.plushparade.core/` completely free of `UnityEngine` references (XML and inline comments only) and left third-party `Assets/Plugins/Demigiant/DOTween/` untouched.
- Audited every script against `HEAD` to confirm zero logic changes (only comma-declared fields were split so each field could carry its own `[Tooltip]`, plus two `readonly` fields reordered in `PackingView.cs`).
- Updated [README.md](../README.md) and the [developer handbook](../Documentation/index.html) (`#script-map` clarity and 6 missing `#scripts` encyclopedia entries: `GameBootstrap.Art.cs`, `GameBootstrap.Flow.cs`, `GameBootstrap.Settings.cs`, `CampaignSave.cs`, `FrameRatePolicy.cs`, `FrontEndTests.cs`).
- Verified in Unity `6000.7.0f1` via Unity CLI: clean recompile with 0 errors (2 pre-existing DOTween warnings in `DOTweenModuleUtils.cs`) and **90 / 90 Edit Mode tests passed** in 1.26 s. All local links and assets in `Documentation/index.html` resolved with zero missing files.


## 024 · 2026-12-29 · Seedless N-level system & Level Dashboard (CRUD)

- On branch `feature/n-level-dashboard` (leaving `main` and `v1.0.0` untouched), replaced the hardcoded 3-level generator pipeline with a pure ScriptableObject-driven **N-level system**: one `LevelAsset` per level, listed inside `Campaign.asset` (`List<LevelAsset> levels`).
- Removed runtime seeds (`fixedSeed`, `Parade.Seed`, runtime `PuzzleGenerator.Generate`). Runtime calls `asset.Convert()` to produce an immutable pure-C# `LevelDefinition` copy and constructs fresh temp scene hierarchies; assets are never mutated at runtime.
- Added `StitchPolicy` (`None`, `Optional`, `Required`) to `PlushParade.Core.CampaignValidator`, eliminating hardcoded level-number rules.
- Added embedded `RouteSpec` / `DockSpec` inside `LevelAsset` (with optional `BoardLayout` prefab override), matching `Route1–3.prefab` identically and working with `MovingBelt.cs` unchanged.
- Added optional `musicOverride` / `roomOverride` with automatic cycling across default tracks and workshop room sets, plus dynamic `TotalLevels` progression in `CampaignSave` and `GameBootstrap`.
- Pinned Development Build scenarios to `Assets/_PlushParade/Data/Fixtures/ScenarioLevel3.asset`.
- Upgraded `LevelStudio` into the 2-pane **Level Dashboard** with full CRUD (`+ New Level`, `Duplicate`, `Delete` keeping or deleting the `.asset` file, `↑/↓` reorder), search, cached validation dots, `Edit Layout` canvas controls, seedless `Shuffle Colors`, isolated `Test Level`, and `Play Level in Parade`.
- Wired `Campaign.asset` and `ScenarioLevel3.asset` into `Parade.unity` via Unity CLI.
- All **95 / 95** Edit Mode tests pass (`36` Core + `59` Editor/runtime) in `1.57s`, Play Mode smoke test verified Levels 1–3 and Scenario Fixture with `AssetsUnchanged=True` and `0` console errors/warnings.
- Updated [Documentation/index.html](../Documentation/index.html), [docs/ARCHITECTURE.md](ARCHITECTURE.md), and [README.md](../README.md) with [level-dashboard.png](../Documentation/guide/level-dashboard.png).


## 025 · 2026-12-29 · Fix Level Dashboard ExitGUIException, add SolvabilitySolver & refresh handbook

- Fixed `ExitGUIException` triggered by calling `GUIUtility.ExitGUI()` inside `DrawLayoutToolbar`'s `Presets ▾` `GenericMenu` callbacks (`Change(..., exitGui: false)`).
- Added pure-C# bounded best-first [`SolvabilitySolver`](../Packages/com.plushparade.core/Runtime/SolvabilitySolver.cs) (exposed `GameSession.CloneForSearch()`) and wired a one-button **Check Solvable** action + **Copy Steps** inside the Level Dashboard. Verifies every solution on a fresh `GameSession` and distinguishes *verified solvable*, *proven unsolvable*, and *budget exhausted*.
- Verified solver performance on canonical Levels 1–3: Level 1 solved in `1 ms` (3 taps, 20 ticks, 14 states), Level 2 in `23 ms` (11 taps, 104 ticks, 214 states), Level 3 in `6 ms` (15 taps, 97 ticks, 56 states).
- Completed full update of [Documentation/index.html](../Documentation/index.html) (`#start`, `#rules`, `#flow`, `#levels`, `#editor`, `#maple`, `#front-end`, `#development`, `#guard`, `#scripts`, `#faq`, `#checks`) removing stale seed/`Pin`/`Unpin`/`Roll`/legacy references and documenting `SolvabilitySolver` and the 2-pane Level Dashboard.
- Test suite (`99` total): `98 / 99` passed (`1.46s`); the only failure is `CataloguePasses` flagging the user's in-progress draft `Level4.asset` (`Bunny total 7 must be divisible by eight.`), which was left untouched.

## 026 — ToyCatalog, dynamic 4×N silhouette atlas, dynamic PowerUpCatalog & 3-tab Dashboard

- Added [ToyDefinition.cs](../Assets/_PlushParade/Scripts/Runtime/ToyDefinition.cs) and [ToyCatalog.cs](../Assets/_PlushParade/Scripts/Runtime/ToyCatalog.cs) under `Assets/_PlushParade/Toys/` so custom Toy `#8+` can be added with zero Core code changes (`NextId()` preserves IDs `1–7` for existing `Species` YAML compatibility). `LevelValidator.Validate` accepts any positive species ID when `validSpecies` is unset.
- Upgraded [SilhouetteBaker.cs](../Assets/_PlushParade/Scripts/Editor/SilhouetteBaker.cs) and [Silhouette.shader](../Assets/_PlushParade/Art/Silhouette.shader) to bake a dynamic `4×N` linear distance atlas from `ToyCatalog.asset` and sync `_Cols`, `_Rows` and `_AtlasWidth` onto `Silhouette.mat`. Updated `BoardPresenter.cs`, `PackingView.cs`, `Feedback.cs`, `PuzzleGenerator.cs`, `LevelChecks.cs` and `Workshop.cs` to read through `ToyCatalog`.
- Upgraded [PowerUpDefinition.cs](../Assets/_PlushParade/Scripts/Runtime/PowerUpDefinition.cs) (`[Min(1)] stage`, `enabled`, `buttonFill`, `buttonEdge`, `modelScale`, `description`, `activateHint`, `emptyHint`), [PowerUpCatalog.cs](../Assets/_PlushParade/Scripts/Runtime/PowerUpCatalog.cs) (`List<PowerUpDefinition> tools`, `DefaultPath`), `GameBootstrap.Garland.cs` and `GameBootstrap.Tools.cs` to remove fixed `[5]` arrays and drive Button Garland styling/copy directly from data.
- Split the Dashboard into 3 tabs (**Levels** | **Toys** | **Power-Ups**) via [LevelStudio.cs](../Assets/_PlushParade/Scripts/Editor/LevelStudio.cs), [LevelStudio.Toys.cs](../Assets/_PlushParade/Scripts/Editor/LevelStudio.Toys.cs) and [LevelStudio.PowerUps.cs](../Assets/_PlushParade/Scripts/Editor/LevelStudio.PowerUps.cs). Added `DashboardAssetWatcher` external-edit cache invalidation, one-click `Remove N unmatched boxes`, lazy catalog auto-bind, dark checkbox labels and `56×56` `Portrait Texture` / `Icon Sprite` thumbnails.
- Edit Mode tests (`101` total: `36` Core + `65` Editor/runtime): `100 / 101` passed (`5.18s`); the sole failure remains `AssetTests.CataloguePasses` flagging the user's draft `Level4.asset` (`Bunny total 7`). Play Mode smoke check passed with `0` console errors/warnings.
- Updated [Documentation/index.html](../Documentation/index.html) and [README.md](../README.md) with fresh screenshots (`level-dashboard.png`, `toys-dashboard.png`, `powerups-dashboard.png`), updated script counts (`60` project C# scripts + `StylizedLitGUI.cs`) and dynamic catalog docs. Pushing `feature/n-level-dashboard` while keeping `main` / `v1.0.0` untouched.

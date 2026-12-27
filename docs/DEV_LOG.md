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
- Added the offline [handbook](index.html), search, script links, editor capture and interactive release example. AGENTS.md requires ongoing updates.
- Verified 54 Edit Mode tests including 32 seeds per stage. Prior Play Mode checks covered three wins, the finale, retry and new seeds. Subsequent checks confirmed preview counts, moving tread, paused motion and music transitions. The closing Unity console check showed zero errors and warnings. Hardware and player builds remain open.
- [Next session](NEXT_SESSION.md) explores the board surroundings, animal sounds and an optional nutcracker interaction. No gameplay changes were made during closeout.

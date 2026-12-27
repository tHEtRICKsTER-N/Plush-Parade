# Development log

## 001 · Research and project setup

- Read the [assignment](../Assignment.pdf). Reviewed walkthroughs for levels 1–15 and played 6–15 on Android 2.5.0. [Device notes](../Quack-Sort-Observations.md) include the full-track recovery test.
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

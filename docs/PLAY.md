# Plush Parade · Play and edit

Open [Parade.unity](../Assets/_PlushParade/Scenes/Parade.unity) in Unity 6000.7.0f1, select a portrait Game view such as 9:16 and press Play. The scene builds the selected board at runtime. The saved defaults are Start Level 1 and Fixed Seed 0. See the [developer handbook](../Documentation/index.html).

## Playing

- Tap or click a box. The group nearest the bridge leaves first. Waiting departures count toward the meter and lock their source until inserted. A source can still receive arrivals.
- Each toy takes the first empty box or matching front with room. Eight matching toys wrap automatically. Empty spare boxes are fine.
- The hand suggests an opening tap. Each box outlines the exact releasable count. The short stack can change position across seeds, so the original fixture solution only applies to its matching arrangement.
- A striped full meter can recover. After the last queued toy launches, one uninterrupted lap without collection or a legal release ends the level.
- On Level 3 the gold seam joins two groups. Clear the covering pair and make room for the displayed cost. Matching arrivals can raise it. One tap releases both groups in order.
- The circular arrow restarts immediately before progress. After progress it opens paused confirmation. Escape or Back opens the pause dialog. Keep Playing, outside tap or Back resumes. Replay starts the same level. Next Level advances. Play Again starts a new campaign.

## Editing

### Visual level editor

Open **Plush Parade → Level Editor** (Ctrl+Shift+L) or select a level and click **Open Level Editor**. The numbered buttons generate temporary boards. Enter a nonzero seed and choose **Apply**, or use **Roll**. **Pin** writes the applied seed for all stages. Save Parade to keep it. **Unpin** restores fresh campaigns. Manual edits to a generated preview disappear on regeneration. See [the illustrated walkthrough](../Documentation/index.html#editor).

- Click a box in the map or its letter. The first group is nearest the bridge. Click a toy portrait to add a pair at the back or Shift-click for one. The palette shows totals across the board.
- Change a species with its dropdown. Use + or − for one toy, arrows to reorder groups and × to remove a group. Copy and Paste replace contents while keeping box IDs. Stitch joins the selected group to the next one. The gold mark shows the seam.
- Fix red validation messages before testing. **Test level** uses a separate GameSession. Click boxes to release groups, pause or start over, then choose **Back to editing**. This simplified preview tests rules and leaves the asset unchanged. Use Play Mode for the full 3D presentation.
- In legacy asset mode, **Save** writes the selected test fixture. Ctrl+Z undoes edits. Changing layout syncs IDs and retains unmatched contents for review. Use Prefab Mode to move physical anchors.

### Legacy fixture and layout details

These steps maintain the regression catalogue. For a new playable stage, use the [fourth-level checklist](../Documentation/index.html#extend).

1. Select a level in [Data](../Assets/_PlushParade/Data). Duplicate to experiment, or use Assets → Create → Plush Parade → Level. Assign a layout and click Sync Boxes. Matching IDs retain contents. Resolve unmatched rows manually. Undo supports edits and sync.
2. Enter groups front to back. Use the up arrow to reorder. Merge adjacent identical species. Use positive counts, at most eight per box and eight per species for the intended puzzles. Odd counts work. On board three check Link to next on a buried group. Validate Level checks a standalone puzzle.
3. Replace references in Campaign.asset. Expectations stay with each of three positions. Validate Campaign adds placement and route checks. Tune difficulty with the contents, ports, slot count and milliseconds per crossing. Start Level selects a generated stage independently of this catalogue.
4. Duplicate a [layout prefab](../Assets/_PlushParade/Prefabs/Layouts). In Prefab Mode select its root and enable Gizmos. Order slots clockwise including the return to zero. Each unique dock ID uses one unit-scale box anchor and one slot transform. Local negative Z faces the opening. Move visible rails, bridges and platform with logical anchors. Size controls camera fit. Even spacing between ports resamples non-port slots. Inspect arrows, footprints and red clearance errors.
5. Plush Parade → Create Missing Campaign Assets uses deterministic authored recipes. Existing files and edited references are preserved. Reassign references if deleting and regenerating changes a GUID. Run from a saved scene.

## Verification · 27 December 2026

Run from the project root with the Editor open and Pipeline enabled.

~~~powershell
unity command script recompile --wait
unity command test run --mode editor --filter-type assembly --filter PlushParade.Core.Tests
unity command test run --mode editor --filter-type assembly --filter PlushParade.Runtime.Tests
unity command console status
~~~

54 Edit Mode tests passed, including three generated-stage cases covering 32 seeds each. The timings below describe the original saved fixtures. [Test-only JSON](../Assets/_PlushParade/Tests/Editor) contains ordered tick and box pairs. Tick zero precedes movement. Equal ticks use file order. The bound is inclusive. Recheck manually authored solutions after changing data or routes.

| Replay | Taps | Win tick | Longest reservation | Longest stretch without a legal tap |
|---|---:|---:|---:|---:|
| Opening | 3 | 22 | 720 ms | 0 ms |
| Recovery | 11 | 76 | 1440 ms | 540 ms |
| Prepared | 15 | 105 | 1440 ms | 0 ms |
| Early | 15 | 104 | 1440 ms | 360 ms |

At 180 ms per slot the laps last 2.52, 3.96 and 3.60 seconds. Other tap orders produced waits above two seconds. Tests also cover all openings, blocked loss, insufficient stitch space, catalogue order, conversion and malformed data.

Pipeline pointer clicks verified three wins, both Next Level transitions, full loss and retry, paused tick, restart, Replay, finale and Play Again. The final smoke run exited with zero current console errors. DOTweenModuleUtils produces two lifecycle warnings during compilation. Android build, physical touch, cutouts, suspension, greyscale and frame cost remain unverified.

## Portrait checks

The Android profile uses the global scene list. The project defaults to portrait. Device Simulator profiles supplied the iPhone 13 Pro Max, Galaxy S10e, iPad Pro 11 and Galaxy Z Fold2 cover and inner display rectangles. Additional cases use 1080 × 1920, 1536 × 2048 and a synthetic asymmetric cutout. Each case checks HUD bounds and all three board projections. The final 1080 × 2256 Play Mode run reached a Level 1 win by pointer. Half-full and striped full HUDs were inspected with simulated top and bottom insets.

These checks do not include physical device builds or live folding. See [remaining checks](ISSUES.md) and [next steps](NEXT_SESSION.md).

## Implementation and credits

GameBootstrap coordinates time, input and transitions. BoardPresenter maps transit IDs to PackingView pieces. HudPresenter maps state to HudView. The existing GameSession owns the rules. The Editor assembly contains creation and Inspector tools.

The UI uses uGUI Text with static instances of [Fredoka](https://github.com/google/fonts/tree/main/ofl/fredoka) SemiBold 600 v2.001 and [Nunito](https://github.com/google/fonts/tree/main/ofl/nunito) Bold 700 v3.602. SIL OFL notices are in [UI](../Assets/_PlushParade/UI). The nine button states come from the approved studies. The Editor generator draws the return arrow and panels. [DOTween license](https://dotween.demigiant.com/license.php) applies to the existing package. Decorative reference details including the daisy and pulsing bend arcs remain omitted.

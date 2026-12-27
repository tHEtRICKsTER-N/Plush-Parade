# Plush Parade delivery plan

**Next chat · [M2 only](M2_HANDOFF.md).** Work in order, one milestone per chat. [Start here](README.md) for project agreements and references.

## Completed groundwork

- Reviewed the [assignment](../Assignment.pdf), studied levels 1–15 and played 6–15 on Android. [Observations](../Quack-Sort-Observations.md) distinguish evidence from proposals.
- Produced original models, shared atlas, three- and six-box previews and verified 15 FBX imports. M1 chose Stitched Together. Its model is due in M4.
- Agreed on a scene-independent session, explicit time, Unity presentation and passive MVP views. Completed the [Stitch design handoff](UI.md). Implementation and device verification remain ahead.
- M1 approved the [architecture](ARCHITECTURE.md), resolved I-01 and I-03 and defined the [I-04 tests](M2_HANDOFF.md). Later-level obstacle overlap remains unverified.

## One milestone per chat

| ID | Deliverable | Finish when |
|---|---|---|
| M1 | Complete · detailed architecture and documentation | [Architecture](ARCHITECTURE.md), [rules](GAME_DESIGN.md), [issues](ISSUES.md) and [M2 handoff](M2_HANDOFF.md) record the approved design. No implementation |
| M2 | Pure C# simulation and tests | Run scene-independent tests for mixed boxes, odd vacancies, reservations, partial release, re-entry, arrival order, conservation, recovery at expiry, loss, restart, spare boxes and the chosen obstacle. No UnityEngine in the core |
| M3 | Editable level data and validation | Author logical layout prefabs with ordered slot and box anchors. Create three increasingly difficult ScriptableObject levels across at least two layouts, obstacle only in level 3. Replay a documented winning sequence for each with the real simulation. Reject malformed data. Close I-06 and measure I-04 queue and lap waits on both layouts |
| M4 | Obstacle art and result portraits | Use live Blender MCP for the selected obstacle and three result compositions. Export and verify in Unity via official CLI. Update asset register, credits and previews. Check against [UI references](UI.md) at phone size |
| M5 | Board assembly and portrait framing | Add production meshes, ports and lighting to the M3 layout prefabs. Replay solutions after logical changes. Verify openings, silhouettes, rim highlights, belt direction, opposite ports, bounds and six-box fit in colour and greyscale. Resolve I-02 |
| M6 | Playable board and runtime coordination | Connect taps, explicit simulation time, release, travel, capture, lamps, wrapping and obstacle presentation. Exercise all authored levels and restart mid-animation. No state drift or double collection. Close remaining I-05 checks |
| M7 | UI foundations and production assets | Prepare sprites, TMP fonts, licensing, DOTween and safe-area canvas. Build shared prefab primitives. Verify all three button shapes, cancellation, text fit, nine-slicing and touch sizes in isolation |
| M8 | Gameplay HUD, hints and restart | Bind passive views and presenters. Test all belt states and recovery, lamps, first tap and selected obstacle hint, immediate restart, confirmation, resume and app suspension, including while full |
| M9 | Results and complete game flow | Integrate all three results, DOTween transitions and input gates. Demonstrate Replay, Next Level, loss retry and direct level 3 finale. Play Again starts level 1 cleanly. Check repeated runs |
| M10 | Android validation and submission | Run tests and play through all levels on device. Verify safe areas, timing, touch, performance and build. Record limitations, AI use, asset credits, run and level-editing instructions. Check local Git and assignment scope |

## How to close a milestone

1. Start with current Git status, the last [log](DEV_LOG.md) entry and relevant [issues](ISSUES.md). Preserve unrelated work. Use the tool rules in [README](README.md).
2. Check the finish criteria with evidence. Mark anything untested explicitly. Refresh Graphify for Unity code work outside Assets and compare with source and saved references.
3. Update the relevant docs, asset inventory if changed, development log and **Next chat** pointer. Keep commits local and scoped. Report results and remaining risks, then stop before the next milestone.

No main menu, shops, lives, ads, boosters, saving or unrelated features. Prefer a small polished game.

## Paste into the next chat

> Plush Parade, Unity 6000.7.0f1 URP, E:/Work/UnityTests/Assignment. Work on M2 only. Follow the supplied AGENTS.md instructions and docs/README.md. Read Assignment.pdf, Quack-Sort-Observations.md, docs/PLAN.md, ARCHITECTURE.md, GAME_DESIGN.md, M2_HANDOFF.md, ISSUES.md, UI.md and the latest DEV_LOG.md. Implement only the pure C# session and scene-independent tests in Core and Core.Tests. Follow the M2 acceptance matrix, run tests, verify Graphify against source and saved references, update docs, commit locally and prepare the M3 handoff. Stop before authoring levels or implementing Unity presentation.

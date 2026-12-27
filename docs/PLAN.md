# Plush Parade delivery plan

**Next chat · M1 only.** Work in order, one milestone per chat. [Start here](README.md) for project agreements and references.

## Completed groundwork

- Reviewed the [assignment](../Assignment.pdf), studied levels 1–15 and played 6–15 on Android. [Observations](../Quack-Sort-Observations.md) distinguish evidence from proposals.
- Produced original models, shared atlas, three- and six-box previews and verified 15 FBX imports. The obstacle remains open.
- Agreed on a scene-independent session, explicit time, Unity presentation and passive MVP views. Completed the [Stitch design handoff](UI.md). Implementation and device verification remain ahead.

## One milestone per chat

| ID | Deliverable | Finish when |
|---|---|---|
| M1 | Detailed architecture and obstacle decision, documentation only | Write docs/ARCHITECTURE.md and update [rules](GAME_DESIGN.md) and [issues](ISSUES.md). Resolve I-01 and I-03, define I-04 tests. Walk a tap through reservation, travel, collection, wrap and result. Pick one original obstacle with evidence, finalize its hint, define time, source re-entry, pause, restart, animation sync, data validation, assembly boundaries and tests. No implementation |
| M2 | Pure C# simulation and tests | Run scene-independent tests for mixed boxes, odd vacancies, reservations, partial release, re-entry, arrival order, conservation, recovery at expiry, loss, restart, spare boxes and the chosen obstacle. No UnityEngine in the core |
| M3 | Editable level data and validation | Author three increasingly difficult levels across at least two layouts, obstacle only in level 3. Replay a documented winning sequence for each with the real simulation. Reject malformed data. Close I-06 and tune I-04 against measured routes |
| M4 | Obstacle art and result portraits | Use live Blender MCP for the selected obstacle and three result compositions. Export and verify in Unity via official CLI. Update asset register, credits and previews. Check against [UI references](UI.md) at phone size |
| M5 | Board assembly and portrait framing | Build reusable model prefabs, ports, lighting and board layout from level data. Verify openings, silhouettes, rim highlights, belt direction, opposite ports, bounds and six-box fit in colour and greyscale. Resolve I-02 |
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

> Plush Parade, Unity 6000.7.0f1 URP, E:/Work/UnityTests/Assignment. Work on M1 only from docs/PLAN.md. Follow AGENTS.md and docs/README.md. Read Assignment.pdf, Quack-Sort-Observations.md, docs/ARCHITECTURE_HANDOFF.md, GAME_DESIGN.md, ISSUES.md, UI.md, ASSETS.md and the latest DEV_LOG.md. Discuss the remaining gameplay decisions with me one at a time, starting with the original level 3 obstacle. Separate observations from proposals. Document the agreed design, interfaces, test cases and level authoring in docs/ARCHITECTURE.md and update related docs. No Unity implementation in this milestone. Verify and commit only the agreed documentation locally, report the M2 handoff and stop.

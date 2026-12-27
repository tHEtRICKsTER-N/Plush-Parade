# Plush Parade · Playable game handoff

**Archived brief.** See [current play instructions](PLAY.md) and [next session](POLISH_HANDOFF.md). The instructions below document earlier work.

The user directs priorities. Build the complete codebase in one implementation run, targeting completion before 10 p.m. local time on the requested day. Start implementing immediately in the next chat. The former M3-only boundary and one-milestone-per-chat sequence are superseded. Ask a card only for a genuine unresolved decision. Keep code, animation and game quality high.

## First playable checkpoint

1. Check local time, Git status, existing work and tools. Preserve unrelated changes, especially ProjectSettings/ProjectSettings.asset seen during planning. Use the official Unity CLI for all Editor operations. Locate and read its official unity:unity-cli skill before connecting. Read the official Pipeline skill for a running Editor in Library/PackageCache/com.unity.pipeline@*/.claude/skills/unity-pipeline/SKILL.md. Both executables unity and graphify were found during planning. The CLI skill location still needs confirmation. Diagnose and report missing tools before substituting. Use Graphify outside Assets and Git, checking results against source, prefabs and saved scene references. Only use live Blender MCP for Blender work. Keep Git local.
2. Preserve the embedded pure C# Core, its 30 existing tests and GameSession authority. Read M2_HANDOFF, ARCHITECTURE, GAME_DESIGN, ASSETS, UI and the assignment for contracts and quality checks. The prior 30/30 result is historical. Do not repeat the planning interview.
3. Implement level ScriptableObjects, a catalogue, logical layout prefabs, conversion, validation and a deterministic Editor level creator/generator that can create the authored campaign from explicit recipes. This interpretation of generator avoids a random puzzle generator or solver. Preserve existing edits on regeneration. Runtime loads saved assets.
4. Get Level 1 playable early. Use the existing toys, boxes, conveyor models and material, a portrait camera, lighting and a saved gameplay scene with serialized references. Wire tap/click, real fixed-tick simulation, visual departure queues, smooth travel around bends, arrivals, sealing and wrapping, occupancy, first-tap guidance, victory and restart. Verify actual interaction in Play Mode, including a win and clean restart. Avoid a static demo. Keep this checkpoint working while continuing.
5. Continue through Levels 2 and 3, stitch presentation, rejection feedback, recovery and loss, pause, restart, next level and finale. Follow UI.md and ART_DIRECTION.md for polish. Keep views passive, presenters separate, and the coordinator responsible for time, input and event delivery. Animations must follow Core state and cancel cleanly on restart. No duplicated simulation, generic frameworks, global bus, boosters, shops or saving.

## Settled campaign targets

| Level | Clockwise centerline loop | Slots | Boxes | Intended win |
|---|---|---|---|---|
| 1 | 10 × 6 | 14 | One above, two below | 3–4 taps |
| 2 | 14 × 8 | 22 | Two above, three below | 9–12 taps |
| 3 | 10 × 10 | 20 | Two above, two below, two staggered inside facing opposite sides | 13–16 taps |

Use eight of each species and complete pairs initially. Individual movement and odd counts remain valid. Level 1 has Bunny and Frog with eight vacancies. Each opening tap alone must produce a match. A candidate is two boxes each with two bunnies in front of four frogs, plus four bunnies in the third. Verify it before relying on it. Level 2 adds Chick, Bear and Elephant. Start full, forgiving but genuinely losable. Level 3 adds Fox. Start full with one covering pair, two linked pairs of different species and one remaining pair in the stitched box. Reward preparing destinations while allowing early-release recovery. Tune exact contents and ports manually against Core without per-board approval. Prioritize clearance and portrait readability. The existing 16.6-square base is too short for estimated depths of 22.26, 24.26 and 26.26. Adapt the presentation without damaging originals and check inward dock arrows.

## Architecture and editing

Under Assets/_PlushParade use PlushParade.Runtime in Scripts/Runtime, PlushParade.Editor in Scripts/Editor and PlushParade.Runtime.Tests in Tests/Editor. Put data under Data and layout prefabs in Prefabs/Layouts. Keep UnityEditor out of player code. Use the explicit clockwise slot list for capacity and wraparound. Each stable box ID references a unique physical slot with a read-only resolved index. Copy into immutable Core definitions without mutating source assets. Pass the catalogue position separately to CampaignValidator.

Provide a lightweight Inspector with front-to-back group rows, link-to-next, occupancy, species totals, inline errors and Undo. Explicit Sync Boxes preserves matching IDs, adds missing empty entries and flags unmatched contents for manual resolution. Separate Validate Level and Validate Campaign. Exactly three catalogue positions hold replaceable puzzle references and editable expectations that stay with the position. Tune difficulty directly via data without presets. Warn on deviations from intended species, box count, capacity, complete rows and replay tap range.

Use Editor Gizmos for arrows, indices, ports, box IDs, footprints and clearance issues. Reject malformed references, IDs, counts, intervals, routes, overlaps, ports and campaign ordering or stitch violations. Reject empty or solved campaign boards. Reuse Core validators and report independent errors with level, box and field context. Check bends and wraparound. Warn above 15% spacing deviation from the route average. Start at 180 ms per slot, editable per level. Aim below 1.5 s source waits and 1 s forced waits. Review either above 2 s.

## Evidence and delivery

Run named Unity Edit Mode tests only for automated replay verification. Store test-only JSON with ordered tick and box ID pairs and a final tick bound. Tick zero precedes movement. Preserve same-tick order, require accepted winning taps and bounded victory. Check all Level 1 openings, Level 2 full recovery and blocked-lap loss, Level 3 prepared and early-release wins and separate insufficient-space rejection without mutation. Test conversion immutability and malformed assets. Report actual Core and Runtime test counts, Play Mode results, timing and remaining gaps separately. Update docs, issues I-04 and I-06, editing instructions and development log. Keep commits local and scoped. Never push. Give exact play instructions and identify anything unverified.

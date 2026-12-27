# M2 handoff · Pure C# simulation and tests

**Archived brief.** See [current play instructions](PLAY.md) and [next session](POLISH_HANDOFF.md). The instructions below document earlier work.

[Architecture](ARCHITECTURE.md) defines the contracts. [Game design](GAME_DESIGN.md) separates observations from decisions. The starting point is imported art and approved documentation. M1 added no simulation, assemblies, levels or running tests.

## Original scope and order

1. Inspect Git status, [agreements](README.md), [plan](PLAN.md), [issues](ISSUES.md) and latest [log](DEV_LOG.md). Preserve unrelated work. Read the installed official unity:unity-cli skill before connecting to the Editor. Use the official Unity CLI for Editor operations. Use Graphify for Unity impact analysis outside Assets, verify against source and saved references, and report any missing tool before substituting.
2. Introduce only PlushParade.Core with No Engine References and PlushParade.Core.Tests. Build immutable definitions and validation, then fresh session state and read-only access. Construct fixtures directly without scene objects.
3. Implement release and reservation, then belt stepping, collection and wrapping decisions, loss and ordered events. Add tests alongside each behaviour. Use the [worked four-tick example](ARCHITECTURE.md#follow-one-tap) as the first end-to-end case.
4. Run the scene-independent suite, capture actual runner output and report failures or gaps. Verify assembly references, refresh Graphify, update documentation and prepare M3. Keep Git local and scope the commit.

Leave Unity authoring, layout prefabs, level solutions and Runtime assemblies to M3. Leave models, animation and UI integration to later milestones. No solver or dependency framework.

## Acceptance matrix

This matrix records the requested coverage. See the verification notes below. Use small legal fixtures with balanced species totals. Partial board examples below describe relevant state only. Check conservation per species, unique active transit IDs and occupied ≤ capacity after every action and tick.

| Area | Required checks |
|---|---|
| Definitions | Reject invalid counts, adjacent duplicate groups, invalid species totals, duplicate ports and IDs, bad interval, invalid stitches and missing level 3 stitch. Accept spare boxes and repeated sets. Two sessions from one definition remain independent |
| Ordinary release | Buried tap selects front. At 14/18 release four of six, at 17/18 release one of four. Remainder requires another tap. Rejection changes nothing |
| Reservations | At 12/18 two eligible taps of four reserve four then two. Reject same-source retap until its queue drains. Count each toy once across queue, insert and collect |
| Ports | Collect into newly exposed mixed group during departure. Empty before matching wins. Skip wrong, sealed or full box. Accept a port opened mid-lap. Skip launch crossing and allow compatible source exactly N ticks after insertion |
| Ordering | Two ports collect independently in one step. Collect before insertion at a shared departure and arrival point. A newly inserted toy never collects in that step. Repeated drain is empty |
| Stitch | Expose only after clearing the ordinary front. Reject one short and accept exact cost. Matching arrival raises both cost and free space by one. Reserve both runs and break once. Insert front first through scattered gaps. Collect individually |
| Elapsed time | At 200 ms per step, compare 450 ms, 3 × 150 ms and 9 × 50 ms. Match state, event order and 50 ms remainder. Check zero, negative input and a long advance across terminal state |
| I-04 expiry | Full with reservations warns but never loses while pending. Count zero on last insertion. At N−1 remain active. On N collect before expiry or emit one loss. Repeat below capacity with only an unaffordable stitch. No loss while a tap is legal |
| I-04 recovery | Recover early, recover on tick N and re-block from zero. A collection that still leaves no legal release resets the lap. Withhold elapsed time to model pause. Actual app and dialog tests belong to M8 |
| Victory and restart | Check last collection → seal → one win, spare empty box, two sets of one species and no premature result with a queue outstanding. Replace mid-release or mid-warning with a fresh session. Restore seam, contents, clock, progress and empty events |
| Terminal behaviour | Later taps cannot reopen play. Later advances cannot duplicate the result. IDs may restart in a new session. Verify stale visual callbacks separately in M6 |

M3 will replay authored solutions and measure the longest reservation wait plus one full lap on each layout. Keep these timings separate from rule correctness.

## Verified in M2

The [embedded package](../Packages/com.plushparade.core) contains PlushParade.Core and PlushParade.Core.Tests. All 30 Edit Mode cases passed. See [log 008](DEV_LOG.md) for commands and checks.

- Construct immutable LevelDefinition data with a positive TimeSpan interval. LevelValidator reports all independent errors. Use CampaignValidator.Validate(level, number) before starting a campaign session. It also checks numbered stitch placement. Standalone definitions can expose a stitch immediately.
- GameSession.State is live. Use State.Snapshot() for historical comparisons. Preview and TryRelease share the same decision. Priority is terminal, unknown ID, sealed, busy, empty, full, then insufficient stitch space. Rejections emit no events.
- Advance time before ordered taps. DrainEvents() returns each batch once. A session starting fully sealed emits one LevelWon at tick zero without completion events. Both outcomes freeze the clock with zero remainder.
- Below capacity, an uninterrupted blocked lap cannot occur with one stitch. With no pending departures or legal taps, only the stitched box can hold unsealed toys. Its two species each require at least eight unsealed toys by conservation. That leaves at least two unsealed boxes, one empty, and toys in transit. An empty box must collect within a lap unless another collection already reset it. ClockTests verifies partial recovery with valid sessions and exercises expiry independently through the same BlockedLap rule. Full loss is covered end to end.

## Next chat prompt

> Plush Parade, Unity 6000.7.0f1 URP, E:/Work/UnityTests/Assignment. Work on M3 only following AGENTS.md and docs/README.md. Review the assignment, docs/PLAN.md, ARCHITECTURE.md, GAME_DESIGN.md, ISSUES.md, M2_HANDOFF.md and latest DEV_LOG.md. Use the verified Core package for editable level data and logical layout prefabs. Validate three levels across at least two layouts, replay winning sequences and measure I-04 waits. Keep Git local and preserve unrelated files. Stop before art and presentation.

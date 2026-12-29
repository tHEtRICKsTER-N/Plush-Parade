# Plush Parade architecture

> **Update (`feature/n-level-dashboard`):** Runtime now loads standalone `LevelAsset` ScriptableObjects from `Campaign.levels` (`List<LevelAsset>`) with zero seeds. Each `LevelAsset` holds its own `RouteSpec` (plus optional `BoardLayout` prefab), `StitchPolicy`, boxes, and optional music/room overrides; `Convert()` yields an immutable `LevelDefinition` copy so assets are never mutated at runtime. Manage levels in the 2-pane **Level Dashboard** (`Plush Parade → Level Editor`).

[Current implementation](PLAY.md) · [Script encyclopedia](../Documentation/index.html#scripts) · [Next session](NEXT_SESSION.md)

M1 design for Unity 6000.7.0f1 URP. Approved for the [M2 handoff](M2_HANDOFF.md). M2 implemented the [Core simulation and Edit Mode tests](M2_HANDOFF.md#verified-in-m2). GameBootstrap now coordinates the running game. LevelStudio tests a separate GameSession. PortraitFrame shares safe-area geometry between the HUD and camera. See [rules and evidence](GAME_DESIGN.md), [UI behaviour](UI.md) and [milestones](PLAN.md).

## Why this structure

The game separates a deterministic rules layer from Unity presentation and uses Model–View–Presenter for the HUD and board. GameBootstrap coordinates the two. An accepted tap reserves space before any toy finishes its jump, so two rapid taps cannot claim the same slot. The editor trial, generator and game all use GameSession, which lets a test replay the same decisions without loading Unity objects. BoardPresenter also handles picking and object creation. Verify motion and input in Play Mode in addition to running rule tests.

See the [architecture walkthrough](../Documentation/index.html#flow) and [FAQ](../Documentation/index.html#faq).

## Follow one tap

Consider a legal endgame with two bunnies in A, six in B, all other sets sealed and an empty belt. For this example the belt has eight slots. A is at index 0 and B is at index 2. Travel increases the index modulo eight. No other port intervenes.

| Moment | Session action | Reserved / moving | Player sees |
|---|---|---|---|
| Tap A after tick 0 | Accept both, assign two transit IDs, empty A and lock its outgoing taps | 2 / 0 | HUD 2/8, departure starts |
| Tick 1 | First bunny enters at 0 after collection | 1 / 1 | First jump onto belt |
| Tick 2 | First reaches 1, second enters at 0. Unlock A | 0 / 2 | HUD still 2/8 |
| Tick 3 | First reaches B and merges. B holds seven | 0 / 1 | HUD 1/8 |
| Tick 4 | Second reaches B. Collect, seal B, then declare win. A is a valid spare | 0 / 0 | Gate input, finish wrap, then show one result |

The session already knows the outcome when the wrap begins. The presenter switches from the hinged B01 to B02 for the closed parcel because the short flaps cannot span the lid. Levels 1 and 2 offer Replay or Next Level. Level 3 goes directly to Game Complete and Play Again starts a new run at level 1.

## Ownership and references

```text
GameBootstrap.Load → RouteBuilder + PuzzleGenerator → temporary LevelAsset
                                      ↓
                              LevelDefinition → GameSession
                                                    ↓
GameBootstrap.Update → TryRelease / Advance → Deliver and drain events
                                                    ↓
                        BoardPresenter + HudPresenter + Feedback
```

The saved scene supplies board, camera, HUD, art and Feedback references. GameBootstrap owns the seed, session, scene input, pauses and transitions. GameSession alone mutates puzzle state. BoardPresenter owns the generated layout and disposable mesh and outline material. MovingBelt samples the same tick fraction for tray and passenger. PackingView animates seats and parcels. HudPresenter maps Preview counts to outlines and HUD cues. Feedback handles music, effects and haptics.

LevelStudio builds a temporary route and uses the same generator for preview. Pin writes only the applied seed to the scene. The M1 design and M3 fixtures below document the original contracts. The [runtime walkthrough](../Documentation/index.html#flow) describes the current implementation.

| Assembly | References and purpose | First needed |
|---|---|---|
| PlushParade.Core | Plain C# with No Engine References. Definitions, validation, state, rules and outcomes | M2 |
| PlushParade.Core.Tests | Core and test infrastructure. Scene-free rule fixtures with no Unity objects | M2 |
| PlushParade.Runtime | Core and Unity. Asset conversion, coordinator, board, MVP and rendering | M3 onward |
| PlushParade.Runtime.Tests | Runtime, Core and test infrastructure. Edit Mode asset checks and replay | M3 onward |

Production assemblies never reference tests. Keep UnityEditor APIs out of player assemblies. Use folders and namespaces within Runtime. Add editor-only tooling only for a demonstrated authoring need.

## Core contract

Names describe responsibilities. M2 can choose concrete C# signatures consistent with this contract.

| Member | Behaviour |
|---|---|
| GameSession(definition) | Start a fresh session with independent groups, empty slots and queues, zero elapsed remainder and blocked count, no progress and a fresh ID counter. Validate before play |
| TryRelease(boxId) | Apply one request synchronously. Return acceptance with actual count or a reason such as unknown box, terminal, sealed, busy, empty, full or insufficient stitch space. Include required and free counts for feedback. Rejection changes no gameplay state |
| State | Read-only current groups, stitch and costs, port indices, queues, belt occupants, capacity, eligibility, progress, status, tick and fractional progress. Never expose writable arrays. Capture a copy for historical comparisons |
| Advance(elapsed) | Consume nonnegative gameplay duration, run due ticks in sequence and preserve remainder. Zero is a no-op. Reject negative input. Stop at terminal state |
| DrainEvents() | Transfer ordered records since the previous drain exactly once, including multiple ticks and taps. A second drain without actions is empty. No callbacks into the rules |

Use focused state objects for boxes, conveyor and pending departures. ReleaseRules, CollectionRules and LevelValidator can be small functions. Use the same eligibility calculation for previews, tap decisions and loss detection. No duplicate rule implementation in presenters.

**State invariants.** Each box owns a front-to-back list of contiguous species counts, at most eight toys total. A sealed box retains its eight as completed inventory and is ineligible for both operations. Store a stitch on the boundary after its first group. Each accepted toy gets a sequential session-local transit ID and species in its source queue. Retain that ID on the belt and through collection, then retire it. An ID occupies one queue or one moving slot, never both.

- Occupied = queued + travelling. Free = slot count minus occupied. Both HUD and rules use this number. Empty physical slots can be reserved.
- For each species, open boxes + sealed boxes + queues + belt equal its starting total. Count sealed contents once. Check after every operation and tick in tests.
- A completed session emits one result. Reject later taps and ignore positive time. Never infer a win from animation or an empty belt alone.

## Release and arrival

1. A tap anywhere selects the exposed group. For an ordinary group take the smaller of its count and free capacity. Leave the rest for another tap. No pair rounding.
2. If the front group is stitched to the next, calculate their current total. Reject unless both fit. On acceptance remove the seam, reserve all and queue the front group before the second. Each uses the next available gap independently. No contiguous space requirement.
3. Remove accepted toys and reserve their capacity in the same operation. Mark progress on first acceptance. A source with pending departures rejects further outgoing taps without buffering. Other boxes may release. The source can immediately collect into the new front or into an empty box.
4. At an arriving port, an unsealed box with room accepts the toy if empty or its exposed species matches. A matching arrival increases the front count. When stitched, update cost immediately. One such collection increases free capacity and cost by one each. Never attach a stitch to an individual transit ID.
5. Use the first eligible crossing even if a later port would seal a box. Skip the launch port at insertion. After a full lap apply normal eligibility there without checking history. An arrival that seals a box disables that box, but any previously reserved departures must still leave.

## Tick, input and results

Use a positive fixed interval in the level definition. Use integer duration units consistently in Core and retain conversion fractions at the Unity boundary. GameSession accumulates elapsed time. For example 450 ms at a 200 ms interval produces two steps and 50 ms remaining. These are fixture values. Movement speed awaits M3 tuning.

Each active frame advances gameplay time before new board taps in received order. Process every elapsed tick even after a long frame, stopping on a result. Never backdate a tap. At equal time the crossing wins. Collect events in operation order and update the HUD from current state.

| Tick phase | Contract |
|---|---|
| Advance | Move all occupants together from i to (i + 1) modulo N. No toy moves twice |
| Collect | Visit fixed ports in ascending index for reproducible event order. Unique indices make concurrent arrivals independent. Remove accepted toys and update boxes |
| Seal | Lock each newly complete set of eight and report it once |
| Insert | At each port in index order, pop at most one queued toy if the slot is now empty. Reuse a just-freed slot. Unlock outgoing taps when the queue drains |
| Resolve | Check victory first, then recovery or loss. Publish ordered facts for this tick |

**Victory.** Every toy belongs to a sealed set, with no moving or pending toy. Empty spare boxes and repeated sets of a species are valid.

**Warning and loss.** At capacity show “Full · Wait” immediately. If there is free capacity but no legal release because the stitch cannot fit, show “No room · Wait” with the true count. Temporary departure locks alone are not evidence of deadlock. Keep moving. For the near-full cue start with one or two free spaces as a tuning proposal based on the [UI example](UI.md). Blocked feedback takes priority.

- While reservations remain, never count blocked ticks. The tick that inserts the final reservation starts the observation period at zero.
- On an unfinished board with no pending toys and no legal release, count the next N conveyor advances. Check every collection before expiry. Any collection resets progress, including on advance N. If still blocked, start a fresh period at zero. A legal release becoming available clears the blocked state.
- If all N steps pass without collection or a legal release, emit one loss. The board cannot improve by waiting because each moving toy has passed every port against unchanged box contents. This applies even below capacity. A player who simply waits while a move is legal never loses for inactivity.
- Show Out of Space with Restart. Discard elapsed time during suspension or confirmation. No independent three-second timer or predictive solver.

## Presentation and lifetime

Tag outcomes with tick and relevant box, slot, species and transit IDs. ReleaseAccepted identifies the ordered batch and seam removal. ToyEnteredBelt, ToyCollected, BoxCompleted and LevelWon or LevelLost describe transitions. Tick progress plus slot order drives motion. Rejected taps use their return reason. State is sufficient to reconstruct the board without replaying history.

Interpolate along the authored path, including the last-to-first segment. Allow incoming and outgoing arcs at the same port. After a stall skip obsolete movement and reconcile to current state. Retain wrapping and result feedback. Freeze gameplay input on a terminal outcome, finish the last winning wrap, then show one result. On rebind, cancel obsolete sequences and ignore callbacks from an earlier session even when IDs repeat. Keep UI feedback on unscaled time while foregrounded. DOTween never advances the session.

| Trigger | Coordinator action |
|---|---|
| Restart before any accepted release | Immediately replace the session |
| Restart after progress | Gate board input and freeze gameplay and board tweens. Keep the HUD visible under confirmation |
| Keep Playing, outside tap or Android Back | Dismiss once. Resume only if foregrounded and active |
| App suspends or resumes | Track separately from the dialog. Preserve remainder, queues and blocked ticks. Discard background elapsed time and stale input. Return to the previous dialog if open |
| Confirm, retry or replay | Discard pending input/events and old animations. Create a new session from the unchanged definition, rebind reusable views, then enable input. Never reload the scene |
| Advance or Play Again | Load the next validated definition or start a fresh run at level 1. Gate duplicate submissions |

Run-level guidance history survives level restarts. Use the [approved hint and dismissal rules](UI.md). Keep the seam visible until use, even after the strip is hidden.

## Legacy level authoring and validation

M3 creates editable ScriptableObject levels and reusable logical layout prefabs. M5 adds the [production art](ASSETS.md) to those prefabs. Derive N from ordered slot anchors, including the wraparound segment. Use stable box IDs mapped to one box anchor and unique fixed port index each. Stagger inner and outer ports. A board's geometry never enters Core. Capacity changes require editing anchors and replaying solutions.

| Layer | Inputs and checks |
|---|---|
| Unity authoring | Ordered three-level catalogue, layout reference, motion interval, stable box IDs and contents. Require all anchors, matching box IDs, ordered closed route, distinct port positions and usable spacing around corners. Check against toy and dock dimensions at actual scale |
| Conversion | Copy logical values into immutable LevelDefinition, including level identity, slot count, interval and each box's ID, port and ordered species/count groups with optional link to next. Report level, box and offending field on failure. Never mutate source assets |
| Core validation | Reject empty puzzles, invalid interval or capacity, missing or duplicate IDs, duplicate or out-of-range ports, unknown species, nonpositive counts, sums above eight, adjacent identical groups and species totals not divisible by eight. Allow empty boxes. Treat complete initial sets as sealed. Flag already solved authored boards during campaign review |
| Obstacle validation | No seam in levels 1–2. Exactly one in level 3, initially behind an ordinary group. Require a following different species and initial combined cost within capacity. Reject dangling, overlapping or repeated links |
| Campaign verification | At least two distinct layouts, increasing challenge, eight per species initially. Exercise blocked and successful stitch use. Replay one winning path per level and review whether the obstacle actually affects planning |

M3 test fixtures store ordered (tick, box ID) taps and a bounded final tick outside production data. Tick zero precedes movement. Advance to each tick, apply same-tick taps in recorded order, require every tap accepted and assert victory by the bound. Re-run after data or layout changes. A replay proves one solution. Difficulty, legibility and waiting time need playtesting.

See the [M2 acceptance matrix](M2_HANDOFF.md) for scene-free tests and [issues](ISSUES.md) for remaining verification.

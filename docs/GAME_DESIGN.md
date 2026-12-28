# Plush Parade game design

All three boards have winning [replays](PLAY.md). See [generated levels](../Documentation/index.html#levels) and the [next presentation brief](NEXT_SESSION.md).

M1 rules for three portrait puzzles. See [architecture](ARCHITECTURE.md) for the tick order, public contract and worked endgame.

## Player rules

- Tap any part of a box to release the exposed species group. Eight toys fit. Paired rows are visual. Individual toys can leave and arrive. Take as many as fit and tap again for any remainder.
- Count waiting departures and moving toys once each. Reserve immediately. A source blocks further releases until the last queued toy enters but can receive compatible arrivals right away.
- Each empty slot passing the port takes one waiting toy after collection. Travel in one direction. At each crossing enter the first unsealed box with room that is empty or exposes the same species. An earlier empty box beats a later match. The source is eligible after a complete lap.
- Eight matching toys seal a box. Pack every toy to win. Empty spare boxes are valid. The belt and all queues must be empty.
- Full capacity blocks releases. Keep travelling and collecting. Once no reservations remain and no release is legal, allow a complete lap. Any collection resets the observation period, including on the last tick. Lose after one uninterrupted blocked lap even if the only remaining stitch costs more than the free spaces. There is no fixed timeout.
- Follow [UI flow](UI.md) for pause, restart, hints and results. Restart creates a fresh puzzle from the original definition. Play Again begins a new run.

## Level 3 · Stitched Together

Place one visible gold thread between adjacent different species groups behind an ordinary front group. For example, from the opening place two bears, two bunnies stitched to two frogs, then two chicks. The bears must leave first. The seam becomes actionable when the first linked group reaches the opening.

Show “Stitched groups leave together. Make room for both.” Outline both groups and show the actual combined cost. A matching arrival grows the front group, the cost and the available belt space by one. If short, emphasize cost and free count without changing the puzzle. On acceptance reserve both groups at once and cut the thread. Queue bunnies before frogs in this example. Gaps on the belt are allowed.

**Why this obstacle.** A single release condition reuses existing toys, travel and collection. Oversized Plush would require four compatible destination spaces, special transit and unpacking, with extra corner-clearance and stranding risks. Check the gold seam and numeral at six-box phone scale and in greyscale in M4–M5. The unused oversized hint is retired.

**Evidence limits.** [Gameplay research](../Quack-Sort-Observations.md) covers walkthroughs for levels 1–5 and Android play for 6–15. Hidden Ducky conceals groups. The stitch keeps groups visible and changes release cost. No equivalent appeared in those observations. The [store description](https://apps.apple.com/ca/app/quack-sort-loop-puzzle/id6791110153) provides no exhaustive obstacle list. Later footage could not be verified. Possible overlap beyond level 15 remains an accepted risk.

Level 15 supports partial release and recovery, level 14 shows odd occupancy, and levels 8 and 10 support checking destinations during travel. Single-toy releases, ties, re-entry, discrete slots and the blocked-lap test are Plush Parade decisions. The reference observations do not establish those exact rules.

## Current generated stages

| Level | Layout idea | Boxes / species | Belt slots | Decision |
|---|---|---|---|---|
| 1 | Compact oval | 3 / 2 | 14 | Expose a match |
| 2 | Wide loop with outside ports | 5 / 5 | 22 | Make room for a large group |
| 3 | Staggered ports and inner boxes | 6 / 6 | 20 | Plan around one special group |

The stage fixes the route. The seed varies stack contents and species. Each generated puzzle must pass a simulation replay. Restart keeps the seed. Play Again rerolls unless pinned.

Author eight of each species initially. The validator allows positive multiples of eight. Capacity comes from ordered slot anchors. M3 verifies at least two layouts, increasing challenge, a meaningful stitch decision and a winning replay for each board. See the [acceptance matrix](M2_HANDOFF.md#acceptance-matrix).

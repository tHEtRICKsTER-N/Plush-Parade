# Game design draft

The player makes one decision at a time. Which box should open next? Releasing a group creates space on the board and uses space on the conveyor. The newly exposed group can immediately attract toys already in motion.

## Proposed rules

1. A box holds eight toys in four pairs. Highlight the contiguous group of one species nearest its opening. A tap anywhere on the box selects that group.
2. Release up to the remaining belt capacity. Leave excess toys in the box until another tap. For a first pass, release complete pairs and reserve their slots before animation. Decide how to handle one free slot in [I-03](ISSUES.md).
3. Travel in one direction. At each port, take the first eligible destination with space. Empty boxes accept any species. Mixed boxes accept the exposed species. Re-evaluate on arrival. This is our proposed tie-break rule.
4. Eight matching toys seal the box. It stops accepting input. Win when all toys are packed and the belt is empty. Spare empty boxes are valid.
5. While continuously full, show a warning and accumulate gameplay time. Block new releases but keep movement and collection active. Reset immediately when space opens. Resolve arrivals before checking expiry. Pause freezes the countdown. Start testing at three seconds and tune against travel time.
6. Follow the [UI flow](UI.md). Restart immediately before the first accepted release and confirm after progress. Freeze gameplay during confirmation. On loss offer Restart. Levels 1 and 2 offer Next Level and Replay. Winning level 3 goes straight to Game Complete with Play Again from level 1.

The [device tests](../Quack-Sort-Observations.md) confirmed partial release and recovery at full capacity. The three-second threshold is a design hypothesis. The first 15 levels do not establish all later obstacles.

## Starting values to playtest

| Level | Layout idea | Boxes / species | Belt slots | Decision |
|---|---|---|---|---|
| 1 | Compact oval | 3 / 3 | 14 | Expose a match |
| 2 | Long rounded rectangle, inside and outside ports | 5 / 5 | 22 | Make room for a large group |
| 3 | Staggered ports and inner boxes | 6 / 6 | 18 | Plan around one special group |

These are tuning targets. Contents and winning paths still need design and validation.

## Obstacle candidates

- **Oversized Plush** takes four slots as one indivisible bundle. It needs four available belt slots and four compatible receiving spaces. On arrival it unpacks into four standard toys. Show a four-slot badge. Check for stranded bundles and ensure the oversized silhouette clears corners.
- **Stitched Together** joins adjacent groups of different species with a gold thread. Require room for both before release. Break the thread at the port, then let each group sort normally. Preview both groups and the combined cost on the box.

## Acceptance examples

| Setup and input | Expected result |
|---|---|
| Tap a buried bunny behind four chicks | Only the chicks leave |
| Six frogs exposed at 14/18 | Four leave. Two remain until tapped again |
| Open a matching port mid-lap | Moving toys may enter it |
| Two valid ports | First eligible port along the direction of travel wins |
| Full for 2.9 s, then space opens | No loss. Next full interval starts at zero |
| Matching arrival exactly at expiry | Collection frees space before the loss check |
| Continuously full for the configured duration without arrivals | One loss event |
| All sets packed, one box empty | Win |
| Restart mid-release | Restore original contents, clear reservations and warning time |

For every move, count regular toys plus the equivalent contents of bundles across boxes, belt and completed sets. The total must stay constant.

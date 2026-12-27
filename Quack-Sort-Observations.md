# Quack Sort gameplay observations

The table records the starting boards in MalleOlti’s [levels 1–10](https://www.youtube.com/watch?v=Yflt9nudIeo) and [levels 11–20](https://www.youtube.com/watch?v=Gzjnit6mr5E) walkthroughs. Times are chapter starts. The recordings span multiple builds. The Android phone was running 2.5.0 and started on level 6.

| Level | Time | Pools | Loop limit | What changes |
|---|---|---:|---:|---|
| 1 | [0:00](https://www.youtube.com/watch?v=Yflt9nudIeo) | 2 | 14 | Four yellow ducks in each pool. One tap combines them into a full set. |
| 2 | [0:36](https://www.youtube.com/watch?v=Yflt9nudIeo&t=36s) | 3 | 14 | One mixed pool feeds two half-full pools. The yellow group blocks access to blue. One pool ends empty. |
| 3 | [1:17](https://www.youtube.com/watch?v=Yflt9nudIeo&t=77s) | 3 | 12 | Three full pools, three colours. Each front group blocks a colour needed elsewhere. Pipe ends connect the track. |
| 4 | [1:40](https://www.youtube.com/watch?v=Yflt9nudIeo&t=100s) | 3 | 14 | Two pools outside a ring and one inside. Small pairs can combine into larger groups before the next tap. |
| 5 | [2:09](https://www.youtube.com/watch?v=Yflt9nudIeo&t=129s) | 4 | 18 | Figure eight with four outside pools. Alternating pairs bury useful colours. |
| 6 | [2:54](https://www.youtube.com/watch?v=Yflt9nudIeo&t=174s) | 5 | 22 | Two pools above and three below. A six-duck group can free a destination but consumes substantial space. |
| 7 | [3:41](https://www.youtube.com/watch?v=Yflt9nudIeo&t=221s) | 6 | 24 | Two pools each hide six ducks. Clearing the front reveals the next group. |
| 8 | [4:41](https://www.youtube.com/watch?v=Yflt9nudIeo&t=281s) | 6 | 18 | Six parallel pools, three with hidden backs. Same pool count as 7, six fewer spaces. |
| 9 | [5:24](https://www.youtube.com/watch?v=Yflt9nudIeo&t=324s) | 6 | 16 | All six pools contain hidden ducks, sometimes between visible groups. Three exit orientations. |
| 10 | [6:13](https://www.youtube.com/watch?v=Yflt9nudIeo&t=373s) | 7 | 24 | Two interior pools face opposite directions. Five exterior pools are visible throughout. |
| 11 | [0:00](https://www.youtube.com/watch?v=Gzjnit6mr5E) | 7 | 28 | Alternating left and right exits plus two at the bottom. Three pools have hidden sections. |
| 12 | [1:02](https://www.youtube.com/watch?v=Gzjnit6mr5E&t=62s) | 8 | 28 | Winding path, three hidden sections and a column-shuffle tutorial. |
| 13 | [2:42](https://www.youtube.com/watch?v=Gzjnit6mr5E&t=162s) | 8 | 26 | Five pools have hidden middle rows with visible colours behind them. |
| 14 | [3:50](https://www.youtube.com/watch?v=Gzjnit6mr5E&t=230s) | 8 | 22 | Five pools each hide six ducks. Six pools sit inside the loop and two outside. |
| 15 | [5:14](https://www.youtube.com/watch?v=Gzjnit6mr5E&t=314s) | 7 | 18 | T-shaped route with pipe ends, four partly hidden pools and a colour-removal tutorial. |

## What the player controls

The player chooses which pool to open. The white outline marks the continuous group of one colour nearest the opening. On level 6, tapping a green duck at the back released the two blue ducks at the front. Each duck counts individually against the loop limit.

The game handles collection. A partly filled pool can receive a match even while other colours remain behind its exposed group. On level 6, a purple pair joined another pair in a mixed pool. This changed the next release from two ducks to four. An empty pool can take a new colour. Eight blue ducks circulated until a pool emptied, then filled it and completed the set.

Eight ducks of one colour produce a checked, completed pool. A win requires sorting all ducks. Empty spare pools are allowed, as the level 2 ending shows.

## Why the game gets harder

Level 3 starts with no vacancies. Releasing a group creates room while exposing a different colour. A second release can expose a match for ducks already moving. The decision is whether the space created will be useful before the track fills.

Levels 7–9 isolate the cost of uncertainty. With 48 ducks on each board, the track can hold half of them on level 7, then 37.5% on level 8 and one third on level 9. More of the board is hidden at the same time. Levels 12–14 repeat the capacity reduction on boards with 64 ducks.

On the phone, releasing the yellow pair in level 7's upper hidden pool exposed a blue pair while four ducks remained hidden. The game calls this obstacle Hidden Ducky. Concealing colours until the group in front moves would duplicate an existing obstacle.

## Device tests on Android 2.5.0

I cleared levels 6–15 on the phone. Levels 1–5 are walkthrough observations only. After the first failed attempt on 7, I used one life to restart and completed 7–15 without another failure. The home screen showed level 16 unlocked. The two guided booster uses were marked free.

### When a full loop recovers

On level 15, six purple and eight orange ducks were circulating. The lower-left pool had six green ducks in front of a hidden pair. The upper-right pool had two green ducks and six vacancies.

| Action | Loop | Lower-left pool | Upper-right pool |
|---|---|---|---|
| Before tapping | 14/18 | Six green, two hidden | Two green |
| Tap once | 18/18, red | Two green, two hidden | Two green |
| Wait without tapping | 14/18 | Two green, two hidden | Six green |
| Tap the remaining green pair | Returns to 14/18 | Pink pair revealed | Eight green, complete |

The group split exactly at the available capacity. The two left behind needed a second tap. They continued to hide the pink pair until then. The full meter was a warning, and play continued while the four moving ducks found their destination.

On level 7 the meter reached 24/24, turned red and then showed “Out of Space” without another tap. The exposed yellow group had ducks left behind. I could not establish whether the game had reserved the remaining vacancies for ducks already moving. The two tests support checking whether the track can free space automatically before declaring a loss. They do not establish a precise time delay or whether the game simulates a full lap.

### Destination choice and timing

- On level 8, two pools had exposed purple ducks and free slots. The moving purple ducks joined the lower pool along the right-hand track, even though the upper pool also had room. The upper pool was the original source of the purple group before the orange group in front of its remaining purple pair was removed. This supports first eligible opening along the route. It does not rule out a preference against returning to the source.
- On level 10, cyan ducks were already circulating when an interior pool emptied. They filled it and completed the set. A valid destination need not exist at the instant of release.
- On level 14, the meter briefly read 17/22 while ducks were moving. The displayed occupancy changes by individual ducks even though the stationary groups were in pairs.

### Progression details

- **Level 7** revealed the same colours in the hidden positions checked after restarting. One replay cannot establish how every level is generated.
- **Level 9** had just 16 spaces for 48 ducks. Waiting for matches to settle before releasing another six-duck group kept the board playable.
- **Level 12** offered a free Shuffle on a selected pool. A visible blue pair moved between two hidden pairs and stayed visible.
- **Level 14** was explicitly labelled Hard. Five pools each hid six ducks, for 30 hidden ducks out of 64.
- **Level 15** offered a free Color Clear. It removed the cyan ducks, including hidden ones, and left usable space in several pools. Six completed pools and one empty pool won the level.

## Useful tests for an original puzzle

1. Tap a buried colour and check that only the exposed group moves.
2. Give a mixed pool an exposed match and verify that its buried colours stay put.
3. Open a matching destination after a release and verify that moving pieces can enter it.
4. Leave four spaces for a six-piece group. Check that the remaining two stay selectable and continue to conceal the next group.
5. Compare a full track with a pending match against a full track with no possible automatic exit.
6. Complete all sets with an empty spare pool and verify that the result is a win.


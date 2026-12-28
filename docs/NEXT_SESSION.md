# Next session · Power-ups

[Handbook](../Documentation/index.html) · [Guard setup](../Documentation/index.html#guard) · [Asset register](ASSETS.md) · [Instructions](../AGENTS.md)

The approved workshop, exterior silhouettes, six animal calls and interactive guard are integrated in Parade. The scene starts on stage 1 with Fixed Seed 0. The guard uses the separate SalutingGuard.blend rig. Its clack and stars are independent of puzzle inputs. Feedback.calls[3] remains empty. If a bear recording is supplied, add Bear.wav, assign slot 3, save and check the mix.

## Design power-ups in the next chat

Start with the [seven candidates](../Documentation/index.html#next). Propose at least three new ideas and recommend a small first set based on strategy, clarity, difficulty, animation cost and mobile performance. Show two or three safe-area layouts. Use interactive question cards in batches to settle mechanics, limits, replenishment, targeting, cancellation, unlocks, feedback and testing. Summarize the decisions and wait for explicit plan approval before implementation. Any economy features need separate approval.

Compare Hint and Shuffle with a new option such as a spare belt slot for one lap. Agree on effects, limits and UI before implementation. Distinguish a requested hint from the existing tutorial. Preserve seeded replay, valid stitched pairs and level solvability. Keep rule changes in Core and effects in presentation. No power-ups have been implemented in this pass.

## Suggested checks on hardware

The user will make the [development build](../Documentation/index.html#development). Check the FPS sample and WIN on the device. WIN opens the completion panel directly. Play through normally to verify the rules. Confirm the release header has neither control.

- Use the installed Unity CLI skill and official CLI. Refresh Graphify outside Assets and verify against source and Parade.unity. Preserve local changes.
- Profile frame time, memory and draw calls on a lower-end Android device. Review safe areas, the small Level 1 guard, the Level 3 bottom hint, real touch, haptics and audio after suspension. Compare seed 427 with the handbook captures.
- Verify the three wins, retry, blocked stitch and finale. Check the guard during pause and after repeated taps. An accelerated multi-replay stress check grew DOTween capacity. Watch for recurrence during normal play. The latest Edit Mode suite passed 63 tests.
- Keep the local handbook, register and development log current. Check links and interactions offline. Player builds and physical Android tests remain open.

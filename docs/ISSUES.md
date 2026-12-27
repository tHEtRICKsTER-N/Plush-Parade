# Open decisions and risks

**Next review** · [Workshop and toy audio](NEXT_SESSION.md). Keep new props clear of ports, the gold stitch and touch targets. Compare repeated group taps against the music and landing sounds. Physical haptics, audio balance, frame cost and device builds remain unverified.

I-07 · Eight portrait projection cases pass across all three layouts. The [device matrix](PLAY.md) covers static safe areas. Verify physical cutouts, fold transitions, touch targets, pause and frame time on hardware during polish.

| ID | When | Question | How to close |
|---|---|---|---|
| I-02 | First art study | Can eight toys fit without hiding the front group? | Inspect bunny ears, front cutout and mixed silhouettes in a dense portrait preview. Record approved dimensions. |
| I-05 | Asset handoff | Will the art survive export? | Reimport one box, bunny and bend before exporting the set. Verify Unity materials and pivots later. |
| I-07 | M7–M10 | Can guidance, warnings and result views fit safely and remain interactive? | Verify [UI acceptance checks](UI.md), pause, touch cancellation, licenses and repeated game flow on Android. |

I-02 · Provisional fit at 0.95 × 1.026 spacing. Eight faces visible in Phone and Mixed. Ears overlap some paws in projection. Elephant narrowed to 0.912. Six_Grey shows weak species separation at the densest scale. Review with the player before locking the framing.

I-05 · Blender round trip and Unity import verified in logs 003–004. Remaining checks include visual appearance under game lighting, flap motion, opposing ports and device cost. B01 needs a transition to B02 because its short flaps cannot span the lid.

## Resolved design decisions

- **I-04 · Playable campaign.** [Timing results](PLAY.md) cover all three routes. Recovery and full blocked-lap loss pass. Other tap orders can exceed the target source wait.
- **I-06 · Playable campaign.** Four bounded JSON wins passed across three levels. Both stitch strategies and insufficient-space rejection passed. All three boards were won in Play Mode.

- **I-01 · M1.** [Stitched Together](GAME_DESIGN.md) adds one visible buried link and a combined release cost. The [UI](UI.md) retires the alternative. No equivalent was observed in levels 1–15. Later-level overlap remains unverified and accepted. M3 must demonstrate blocked and successful use. M4–M5 check readability.
- **I-03 · M1.** [Individual releases and reservations](ARCHITECTURE.md#release-and-arrival) allow one free slot. Count reserved and moving toys once each. Block outgoing taps only on the departing source. Accept compatible arrivals immediately. Returning toys can collect at their source after one lap. M2 Edit Mode tests passed.

When resolving a row, add the decision, evidence and milestone to the [log](DEV_LOG.md). Keep the ID stable for cross-references.

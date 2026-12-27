# Open decisions and risks

| ID | When | Question | How to close |
|---|---|---|---|
| I-02 | First art study | Can eight toys fit without hiding the front group? | Inspect bunny ears, front cutout and mixed silhouettes in a dense portrait preview. Record approved dimensions. |
| I-04 | M2–M3 | Does every blocked belt get a full opportunity to recover? | [M2 boundary cases](M2_HANDOFF.md#acceptance-matrix) include last insertion, final-tick collection, partial blockage and no legal release. M3 measures reservation wait and lap duration on both layouts. |
| I-05 | Asset handoff | Will the art survive export? | Reimport one box, bunny and bend before exporting the set. Verify Unity materials and pivots later. |
| I-07 | M7–M10 | Can guidance, warnings and result views fit safely and remain interactive? | Verify [UI acceptance checks](UI.md), pause, touch cancellation, licenses and repeated game flow on Android. |
| I-06 | Level validation | Can each board be solved without boosters? | Store a reproducible winning sequence per board and test the obstacle in both legal and blocked states. |

I-02 · Provisional fit at 0.95 × 1.026 spacing. Eight faces visible in Phone and Mixed. Ears overlap some paws in projection. Elephant narrowed to 0.912. Six_Grey shows weak species separation at the densest scale. Review with the player before locking the framing.

I-05 · Blender round trip and Unity import verified in logs 003–004. Remaining checks include visual appearance under game lighting, flap motion, opposing ports and device cost. B01 needs a transition to B02 because its short flaps cannot span the lid.

## Resolved design decisions

- **I-01 · M1.** [Stitched Together](GAME_DESIGN.md) adds one visible buried link and a combined release cost. The [UI](UI.md) retires the alternative. No equivalent was observed in levels 1–15. Later-level overlap remains unverified and accepted. M3 must demonstrate blocked and successful use. M4–M5 check readability.
- **I-03 · M1.** [Individual releases and reservations](ARCHITECTURE.md#release-and-arrival) allow one free slot. Count reserved and moving toys once each. Block outgoing taps only on the departing source. Accept compatible arrivals immediately. Returning toys can collect at their source after one lap. Design resolved, tests pending M2.

When resolving a row, add the decision, evidence and milestone to the [log](DEV_LOG.md). Keep the ID stable for cross-references.

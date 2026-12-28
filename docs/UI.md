# Plush Parade · UI specification

## Implemented portrait layout

The current uGUI prefab uses a safe 1080 × 1920 reference scaled by the smaller safe dimension ratio. The full-width lavender header extends behind the top inset with a darker hem. Controls remain inside the safe rectangle. The board reserves 348 reference units above, 248 below and 18 on each side. Screen or safe-area changes refit the camera and HUD.

The groove, animated occupancy and warning tab use nine-sliced capsules. The fill grows from the left. At very low occupancy the diameter shrinks to preserve the true width. A mask keeps full stripes inside the curve. Keep these bounds clear in the [next session](NEXT_SESSION.md).

TapGuide draws a pulsing hand until a release is accepted. TapSplash draws the pointer burst. Both require CanvasRenderer and ignore raycasts. Front outlines follow GameState.Preview while the gold seam identifies the linked groups. HudView launches side confetti on stage wins and the finale. See the [presentation guide](../Documentation/index.html#presentation).

## Original visual specification

[Project index](README.md) · [Milestones](PLAN.md) · [Stitch project](https://stitch.withgoogle.com/projects/18011811815530096460)

The approved direction combines the sewn patch, cream packaging and conveyor instrumentation. HUD v2, restart flow, button feedback and the level win and failure designs were reviewed together. Use the finale and guidance below as the working designs for implementation review. M1 selected Stitched Together. The older sheet includes both design options. The screenshots are design references on a static [six-box board](../Art/Previews/Six.png). Occupancy examples are illustrative. No runtime, device validation or production sprite import is implied.

## During play

![HUD v2 normal, near full and recoverably full](UI/SewnHUD.png)

Keep the level patch, belt count and restart target stationary. Count occupied slots against the level's capacity, including reserved departures exactly once. The fraction is occupancy, not completion. Show the same count that drives release eligibility. Never animate a stale number.

| Example | Meter and tab | Board feedback |
|---|---|---|
| 4/18 | Mint fill, no tab | Quiet mint lamps |
| 16/18 | Amber fill, triangle and “2 spaces left” | Amber lamps and short arcs on both bends |
| 16/18 with only a four-slot stitch available and no pending departures | Keep the true fraction and show “No room · Wait” | Emphasize stitch cost and available space |
| 18/18 | Striped coral, hourglass and “Full · Wait” | Coral lamps, gentle 1.8 s pulse confined to bends |

Use the actual free count with singular/plural. Two spaces is a design example. Tune the near-full threshold against the release rules. One free space admits one ordinary toy. If the only move is an unaffordable stitch, keep the true count and show “No room · Wait”. Only the simulation can declare loss. While full, block new releases, continue travel and collection, and clear the full treatment as soon as capacity returns. No countdown. After pending entries finish, a complete lap without legal releases or collections causes loss. A collection resets the lap even at expiry. A change of state updates the tab in place without moving the board. Preserve arrows, ports and animal silhouettes in greyscale.

## Contextual guidance

![First tap and historical obstacle studies](UI/Guidance.png)

One nonblocking strip at a time, centered below the board inside the safe area. Use the bottom gutter, never cover an opening. On short screens let the text wrap, reserve its height and fit the board in the remaining region. Keep warning feedback at the top.

- Level 1 first entry: “Tap a box. The front group goes first.” Outline the contiguous group nearest the port with a light rim and dark edge. Pulse once. Let the player choose any eligible box. Dismiss on the first accepted release. A rejected tap keeps the hint. Avoid a forced tutorial or persistent flag. Show once per run, not on every restart.
- In Level 3 keep the buried gold thread visible. When first exposed, outline both groups and show “Stitched groups leave together. Make room for both.” Show the current combined slot cost and update it after matching arrivals. The Oversized Plush panel in the review sheet is retired.
- Dismiss the obstacle strip on successful use or a subsequent accepted move after the player has seen it. Retain the on-box cost cue until resolved. On insufficient room, briefly emphasize the relevant cost and free count. No second modal.

## Restart and outcomes

| [Restart confirmation](UI/RestartPhone.png) | [Level complete](UI/WinPhone.png) | [Level failed](UI/RetryPhone.png) | [Game complete](UI/FinalPhone.png) |
|---|---|---|---|
| ![Restart](UI/RestartPhone.png) | ![Win](UI/WinPhone.png) | ![Loss](UI/RetryPhone.png) | ![Finale](UI/FinalPhone.png) |

- Before any accepted release, restart immediately. Once progress exists, freeze gameplay time, including the loss grace interval and board tweens. Preserve the dimmed HUD. “Restart level?” and “You’ll lose your progress on this level.” Lavender Restart resets the same level. Mint Keep Playing, outside tap and Android Back resume exactly once. Block input through the overlay.
- On a win finish the last wrap, hide HUD and show one result. Levels 1–2 use “Level Complete!” on pink, lavender Replay for the same level, mint Next Level for the next. Level 3 goes directly to “Game Complete!” on gold with “All 3 levels complete!” and only Play Again, starting a fresh run on level 1.
- On confirmed loss hide HUD and show lavender “Out of Space!” with “There wasn’t enough room for the next group.” One mint Restart, without confirmation. This copy covers both full and partially blocked belts. Result backdrops never resume a concluded session.
- No menus, progression storage, economy, stars or extra screens. Gate repeated submissions during transitions. Keep app suspension distinct from dialog pause.

## Layout and visual tokens

All dimensions are logical pixels at 360 × 640. Multiply by three at 1080 × 1920. Start with a screen-space uGUI Canvas, Scale With Screen Size, reference 1080 × 1920, width match for portrait. Recompute safe-area anchors and board fit on size changes. Allow extra vertical room on tall devices. Keep the dimmer full bleed and all controls safe.

| Element | Starting dimensions |
|---|---|
| HUD | 12 side inset, 8–12 gaps, 92 × 56 patch, 150 × 56 meter, 50 × 56 restart, 12-high track and up to 28 extra for warning |
| Guidance | Up to 320 × 78, 42 icon backing, 12 inner margin, 16 bottom inset |
| Panels | 316 wide, 28 radius, 8 inset seam, 20–24 content inset, 12–16 gaps. Fit content and cap artwork before reducing type |
| Buttons | 108 secondary or 152 primary, 50 face + 6 depth allowance, 25 radius, 12 horizontal gap, at least 48 × 48 hit area |
| Depth | Upper-left highlight 1–2, downward tinted edge 5, soft shadow offset 3–5. Bake into sliced sprites where practical |

| Role | Palette |
|---|---|
| Board, rail and text | Powder #BBD1F5, slate #354660, plum #3E2347, muted #6B4D74 |
| Panel and overlay | Ivory #FFF8F0, seam #DFC9B6, plum #231537 at 47% |
| Patch and victory | Blush #F4A3B8, berry #C45478, gold #FFC451 |
| Interactive | Lavender #C9B6E4 with #957EB8 edge, mint #5ED9B8 with #39A88B edge |
| Capacity | Mint #5ED9B8, amber #F5BF42, coral #EF7181 with diagonal stripes |

Use Fredoka SemiBold for headings 26–29, belt 20, level 16 and buttons 17–18. Use Nunito Bold for body 16–17, helper 15–16. Check actual TMP metrics, punctuation, ×, numerals and longest strings. Use open counters, no heavy outlines. Rounded plum icons with consistent stroke weight. Include text or pattern alongside colour. Keep the daisy and stitching decorative.

## Buttons and DOTween

![Rest, pressed and rebound studies](UI/ButtonStudy.png)

[Nine transparent design frames](UI/ButtonSprites/) are grouped by HUD, Restart and KeepPlaying. The last two names describe shapes and colours. Reuse lavender for secondary actions and mint for all primary actions. Keep icons and TMP labels separate. At 3× the round key is 150 × 168, short pill 324 × 168 and long pill 456 × 168. Preserve caps in nine-slicing and leave round keys unsliced.

On pointer down swap to Pressed, sink the content 4 px and hold. On valid release show Rebound after about 40 ms with content 1 px above rest, then restore Rest after 105 ms. Cancel, drag off, disable or lose focus resets without action. Keep the hit target fixed. Invoke once. Hide the outgoing view only after feedback. Use the same interaction on every game button.

| Transition | Suggested DOTween sequence |
|---|---|
| HUD and hints | Settle HUD in 300 ms, tween fill 150 ms, reveal or retract tag in 200/180 ms, hint fade 160 ms |
| Restart | Fade dimmer 150 ms, scale 0.9 to 1 over 240 ms OutBack, settle medallion in parallel. Close 150 ms InQuad |
| Level win | Dim 160 ms, panel at 40 ms for 280 ms, ribbon at 160, portrait at 240, buttons at 380 for 200. Light confetti |
| Failure | Dim 160 ms, gentle OutCubic rise 240 ms, portrait at 120, explanation at 160, button at 220. Ready by 380 ms. No shake |
| Finale | Dim 160 ms, panel at 40 ms for 320, gold ribbon unfolds at 160, portrait at 250, caption at 360, button at 460 for 200. Confetti behind for about 3 s |

Use unscaled UI sequences while gameplay is paused. Keep a handle per view, cancel stale tweens on hide or rebind, reset transforms and input gates. Never advance the simulation from a tween. Keep particles bounded and decorative. Avoid expensive blur, full-screen effects and permanent pulsing.

## Unity handoff and inventory

Author prefabs in the Editor with serialized references. Use a small UI root with safe HUD and guidance anchors, full-screen dimmer, dialog anchor and result anchor. Passive views own TMP fields, images, click events, animation and focus. Presenters map session snapshots to text, fill and states and forward actions to the runtime coordinator. It owns level transitions and time control. The session owns rules. No generated HTML or runtime hierarchy builder.

- HUD prefab with level patch, daisy, capacity groove, fill, stripe overlay, warning tab and round restart. Use [C04 lamps](ASSETS.md) for the environmental cues.
- Shared tactile button, instruction strip, modal shell and ribbon title. Supply nine-sliced panel, shadows, stitches, inner tabs and pink, lavender and gold ribbons. Icons: clockwise arrow, triangle, hourglass, tap, gold thread and dynamic cost badge. Add a group rim, confetti pieces and heart tag. Batch compatible sprites together.
- Restart dialog plus one configurable result view with optional copy and secondary action. Separate portrait, title, buttons and confetti for animation. Use the [original models](ASSETS.md) for production renders via live Blender MCP. Win uses T01 and B02. Loss uses T01, T02, T04 and C01. Proposed finale uses T01–T06 around B02. Keep transparent layers only where animation needs them. Stitch illustrations are placeholders.
- License preflight: bundle matching copyright and SIL OFL 1.1 notices for [Fredoka](https://github.com/google/fonts/blob/main/ofl/fredoka/OFL.txt) and [Nunito](https://github.com/google/fonts/blob/main/ofl/nunito/OFL.txt). Record exact weights, versions, sources and [DOTween terms](https://dotween.demigiant.com/license.php) before distribution. Draw original icons or record source and license. No fonts or third-party runtime packages installed here.

Check fast taps, cancellation, mid-release restart, full recovery, app pause, level 3 direct finale and fresh replay. Test at 360-wide equivalent, short and tall portrait, cutouts, greyscale and on Android. Validate frame cost and readability with six boxes. No screenshot proves these runtime checks.

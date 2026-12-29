# Next session · Power-ups

[Handbook](../Documentation/index.html) · [Guard setup](../Documentation/index.html#guard) · [Asset register](ASSETS.md) · [Instructions](../AGENTS.md)

The approved workshop, exterior silhouettes, six animal calls and interactive guard are integrated in Parade. The scene starts on stage 1 with Fixed Seed 0. The guard uses the separate SalutingGuard.blend rig. Its clack and stars are independent of puzzle inputs. Feedback.calls[3] remains empty. If a bear recording is supplied, add Bear.wav, assign slot 3, save and check the mix.

## Checkpoint 3 · Button Garland integration

[Button Garland rules and scenarios](../Documentation/index.html#next). The player approved gameplay and chose option B. The [Unity comparison](../Documentation/guide/garland-review.png) shows the three stage layouts. The ribbon uses Blender icons and three main tools. Enable Development Build and use Tools to try Spyglass and Stopper. Each attempt permits one information use and one board change.

Try Thimble, cancel and reselect it. Confirm the one-toy reservation and Scissors lock. Try a full-belt cut before loss, then compare Spyglass with a real lap. Use the Level Studio trials to test custom layouts. Record stage, seed, tick and command order. Debug scenarios use the original Level 3 recipe.

The five prefabs and their icons are assigned in the catalog. Keep the East and West blades and fixed Pivot on Scissors. Verify the cut on the full-belt scenario and check the shared lock. Settings → Sound Effects controls activation feedback. Vibration follows its own preference. Use Reset tool lessons in Tools to replay introductory prompts.

Sound generated the three original clips but the local file transfer runtime failed to start. The catalog still uses the existing click fallback. Recover the original recordings from Sound history when transfer is available, import short mono WAVs and assign each Sound field. Check the mix alongside the departure calls.

## Release status · v1.0.0

Hint, Thimble and Scissors now unlock together from Level 2 with on-board visual cues (animated pointing hand for Hint and pulsing toy circles for Thimble and Scissors). The non-development ARM64 Android APK (`Build/PlushParade.apk`, 40.85 MB, `com.plushparade.game`, `versionCode 1`, `versionName 1.0.0`, `minSdk 26`, `targetSdk 36`, SHA-256 `B2B63CA6E612359C26505CDACB2EA9AD9ACDF85D5D9A8598A4A9156E392188D4`) passed ZIP integrity and `aapt` manifest verification and is published as the `v1.0.0` GitHub Release.

## Suggested checks on hardware

For profiling with the optional FPS sample and WIN shortcut, make a separate [development build](../Documentation/index.html#development). Confirm the release APK has neither control.

- Use the installed Unity CLI skill and official CLI. Refresh Graphify outside Assets and verify against source and Parade.unity. Preserve local changes.
- Profile frame time, memory and draw calls on a lower-end Android device. Review safe areas, the small Level 1 guard, the Level 3 bottom hint, real touch, haptics and audio after suspension. Compare seed 427 with the handbook captures.
- Verify the three wins, retry, blocked stitch and finale. Check the guard during pause and after repeated taps. An accelerated multi-replay stress check grew DOTween capacity. Watch for recurrence during normal play. The Edit Mode suite passed 90 tests (36 Core + 54 Editor/runtime).
- Keep the local handbook, register and development log current. Check links and interactions offline. Physical Android device testing and the missing Bear call remain open.

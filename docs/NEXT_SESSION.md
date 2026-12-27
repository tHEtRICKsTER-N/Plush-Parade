# Next session · A toy workshop around the conveyor

[Developer handbook](index.html) · [Level 2 reference](guide/level-two-reference.png) · [Project instructions](../AGENTS.md)

The current campaign is playable. The next ideas are proposals for a separate pass. No room, animal calls or tappable background toy has been added yet.

## Start with the player's view

Open Parade in portrait and compare all three generated routes with the supplied Level 2 screenshot. The flat blue surround leaves room for character, especially above and below the platform. The yellow rectangle in the reference marks a screen boundary. Keep it out of the art.

Try a small workshop floor or play mat around the board, with a low shelf, toy blocks or a spool near the edges. Check the simplest version first. Keep decorative colors quieter than the toys, ports, cyan chevrons and gold stitch. Preserve the safe area, header, bottom hints, result cards and camera fit. For new models, use the live Blender MCP connection and preserve existing scenes.

## Give each group a voice

Try a short soft meow for a cat group, then decide on the remaining species. A useful first experiment is one cue when the first toy in an accepted batch enters the belt. BoardPresenter.Apply receives ReleaseAccepted and ToyEnteredBelt. Track the first transit ID from the batch and use its species when it launches. Feedback can play the cue separately from the existing landing click. Decide how a two-species stitch should sound. Check rapid taps, rejected taps, pauses and restarts for repeats or stale cues. Use supplied or original sound effects and record their sources.

## Optional interaction

Try one nutcracker beside the board. A tap could produce a short salute and wooden clack, with a small puff or sparkle. Give HUD and box taps priority. Ignore decoration taps during dialogs and avoid blocking the conveyor. Keep decorative input independent of GameSession, reservations and win conditions. Clean up props and animations when the board changes.

## Review before expanding

- Compare the same pinned seed before and after on all stages and narrow and tall screens. Check the tutorial, links, blocked moves, pause, retry and finale.
- Verify one sound per intended action, clear music and UI, and no extra releases when interacting with scenery.
- Check frame time and haptics on hardware when available. Re-run the Edit Mode tests, check the console and refresh the handbook and asset register.

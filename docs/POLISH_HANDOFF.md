# Plush Parade · Runtime layout discussion, sound and effects

> Archived planning brief. The runtime generator, editor previews, shader, music and feedback are now implemented. See the [current handbook](../Documentation/index.html) and [next session](NEXT_SESSION.md).

The three-level campaign, authoring tools and portrait HUD are playable in Unity 6000.7.0f1 URP. Open [Parade.unity](../Assets/_PlushParade/Scenes/Parade.unity). Read [play and editing instructions](PLAY.md), [architecture](ARCHITECTURE.md), [UI](UI.md) and the workspace agreements. Past milestone prompts are archived.

## Discuss runtime level generation before changing the workflow

The user wants to explore generating levels in code at runtime while keeping a clear map in Level Studio. Discuss the design next chat. The current prefabs remain in use.

Today Workshop creates the layout prefabs in the Editor. LevelAsset stores the group rows, speed and a layout reference. BoardPresenter instantiates that layout at runtime, then binds the toys and boxes. LevelStudio projects the prefab anchors into a clickable map.

Consider a shared deterministic layout builder. A saved recipe could describe dimensions, ordered slots, dock sides and offsets, stable IDs and facing. Both the preview and runtime would consume the same resolved geometry. The runtime could assemble the existing modular art while the editor shows the map without requiring a saved prefab per route. Decide how much manual control creators want, whether irregular paths need explicit points and how existing layouts should migrate. Distinguish generating geometry from generating puzzle contents. Preserve GameSession authority, port order, clearance checks, portrait fit and winning replays. Compare the three existing boards before retiring any prefab.

## Sound and effects

The user plans to supply sound clips, artwork, shaders or effects in the next chat. Review those files and their intended use first. No sound or new particle package was added in this pass. Use particles or shaders where they improve feedback and preserve readability. Keep Git local. Use the official Unity CLI and Pipeline skills, Graphify outside Assets and Git, and live Blender MCP for Blender work.

- Follow the existing GameBootstrap.Deliver event stream once. GameSession owns gameplay. Avoid draining its events a second time. Keep audio, particles and material animation in presentation.
- Candidate cues include accepted releases, stitch break, belt entry, collection, parcel wrapping and outcomes. Check the existing DOTween wrap and HUD timing. Avoid stacking one loud sound per toy during a burst. Check the scene for an AudioListener before adding one.
- Stop old effects on restart, level change and teardown. Respect pause, suspension and the final wrap. Avoid covering the exposed group, ports, occupancy or cost badge. Check mobile URP compatibility and overdraw.
- Use the [test commands](PLAY.md). Current baseline is 30 Core and 21 Runtime Edit Mode tests. Recheck pointer play, pause, retry, Next Level, finale and Play Again after adding effects.

## Portrait baseline

The supplied Android profile inherits the global scene list with Parade first. Portrait is the project default and mobile runtime orientation. The installed simulator device definitions inform tests. PortraitFrame reserves separate safe regions for controls, warning tab, board and guide. Only background decoration extends behind system insets.

The layout tests cover ordinary phones, a tall Galaxy, iPhone, tablets, asymmetric insets and both Fold2 screens. Real Android and iPad hardware, fold transitions, hinge occlusion, OS overlays, performance and deployment still need testing. Keep the simulator package and Android profile in source control.

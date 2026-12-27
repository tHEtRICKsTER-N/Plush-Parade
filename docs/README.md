# Plush Parade

**[Play the campaign and edit levels](PLAY.md)** · Open Assets/_PlushParade/Scenes/Parade.unity and press Play. Earlier milestone prompts below are historical.

A portrait mobile puzzle set in a toy packing workshop. Tap a box to send plush animals around a conveyor. Collect eight matching toys and watch the box wrap itself.

**Next chat · M3 only** · Editable level data and validation. Read the [M2 results](M2_HANDOFF.md#verified-in-m2) and [architecture](ARCHITECTURE.md). The [Core package](../Packages/com.plushparade.core) contains the simulation and its Edit Mode tests.

| Document | Purpose |
|---|---|
| [Plan](PLAN.md) | Milestones, scope and completion criteria |
| [Game design](GAME_DESIGN.md) | Proposed rules, levels and test cases |
| [Art direction](ART_DIRECTION.md) | Visual targets and phone-scale review |
| [Asset register](ASSETS.md) | Models, dependencies and handoff requirements |
| [Issues](ISSUES.md) | Decisions and risks to resolve |
| [Development log](DEV_LOG.md) | Progress and evidence |
| [Blender handoff](BLENDER_HANDOFF.md) | Blender production prompt |
| [UI specification](UI.md) | Screens, transitions, prefab responsibilities and production assets |
| [Original UI brief](UI_HANDOFF.md) | Historical design prompt |
| [Architecture](ARCHITECTURE.md) | Approved contracts, ownership, timing and verification |
| [Architecture agreement](ARCHITECTURE_HANDOFF.md) | Historical foundation before M1 |

Read the [assignment](Assignment.pdf) for the submission requirements. The [gameplay research](../Quack-Sort-Observations.md) distinguishes firsthand observations from walkthroughs.

## Working agreements

- Keep Git local. Do not add a remote or publish the project.
- Use only the live Blender MCP connection for Blender work. Preserve existing user scenes.
- For later Unity Editor operations, read the installed official unity:unity-cli skill before connecting and use the official Unity CLI. Use Graphify for Unity dependency and impact analysis, keep graphs outside Assets and verify findings against source and saved scene references. Diagnose and report missing tools before substituting a workflow.
- After each milestone, update the asset register, unresolved issues and development log. Record actual outputs and verification separately from plans.

# Plush Parade

A portrait mobile puzzle set in a toy packing workshop. Tap a box to send plush animals around a conveyor. Collect eight matching toys and watch the box wrap itself.

**Current milestone** · The core art is imported under Assets/_PlushParade/Art. Begin the [architecture discussion](ARCHITECTURE_HANDOFF.md) before implementing gameplay. The obstacle is still open.

| Document | Purpose |
|---|---|
| [Plan](PLAN.md) | Milestones, scope and completion criteria |
| [Game design](GAME_DESIGN.md) | Proposed rules, levels and test cases |
| [Art direction](ART_DIRECTION.md) | Visual targets and phone-scale review |
| [Asset register](ASSETS.md) | Models, dependencies and handoff requirements |
| [Issues](ISSUES.md) | Decisions and risks to resolve |
| [Development log](DEV_LOG.md) | Progress and evidence |
| [Blender handoff](BLENDER_HANDOFF.md) | Prompt for the next chat |

Read the [assignment](../Assignment.pdf) for the submission requirements. The [gameplay research](../Quack-Sort-Observations.md) distinguishes firsthand observations from walkthroughs. Keep both at the repository root so existing links continue to work.

## Working agreements

- Keep Git local. Do not add a remote or publish the project.
- Use only the live Blender MCP connection for Blender work. Preserve existing user scenes.
- For later Unity Editor operations, read the installed official unity:unity-cli skill before connecting and use the official Unity CLI. Use Graphify for Unity dependency and impact analysis, keep graphs outside Assets and verify findings against source and saved scene references. Diagnose and report missing tools before substituting a workflow.
- After each milestone, update the asset register, unresolved issues and development log. Record actual outputs and verification separately from plans.

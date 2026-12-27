# Plush Parade

**Next session** · [Workshop setting, animal sounds and optional toy interaction](NEXT_SESSION.md) · [Level 2 reference](guide/level-two-reference.png)

**[Open the developer handbook](index.html)** in a browser. It works offline and covers the generated campaign, Level Editor, gameplay, presentation, audio and tests.

Open Assets/_PlushParade/Scenes/Parade.unity and press Play. The [generator notes](GENERATED_PLAY.md) include music prompts. See [play and edit instructions](PLAY.md) for the current workflow and earlier verification records.

| Document | Purpose |
|---|---|
| [Plan](PLAN.md) | Milestones, scope and completion criteria |
| [Game design](GAME_DESIGN.md) | Rules, generated stages and test cases |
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

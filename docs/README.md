# Plush Parade

**Next session** · [Power-up design and Android validation](NEXT_SESSION.md) · [Power-up candidates](../Documentation/index.html#next)

**[Open the developer handbook](../Documentation/index.html)** in a browser. It works offline and covers the generated campaign, Level Editor, gameplay, presentation, audio and tests.

[Architecture](../Documentation/index.html#flow) · [Numbered editor guide](../Documentation/index.html#editor) · [Script encyclopedia](../Documentation/index.html#scripts) · [FAQs](../Documentation/index.html#faq)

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

- Publish source and release builds to [tHEtRICKsTER-N/Plush-Parade](https://github.com/tHEtRICKsTER-N/Plush-Parade). Exclude unused third-party Asset Store packs via `.gitignore` (keeping only the three referenced SFX WAVs tracked).
- Use only the live Blender MCP connection for Blender work. Preserve existing user scenes.
- For later Unity Editor operations, read the installed official unity:unity-cli skill before connecting and use the official Unity CLI. Use Graphify for Unity dependency and impact analysis, keep graphs outside Assets and verify findings against source and saved scene references. Diagnose and report missing tools before substituting a workflow.
- After each milestone, update the asset register, unresolved issues and development log. Record actual outputs and verification separately from plans.

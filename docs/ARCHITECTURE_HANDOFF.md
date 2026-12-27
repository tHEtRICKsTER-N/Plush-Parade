# Plush Parade architecture discussion

We are building Plush Parade, an original portrait mobile puzzle in Unity 6000.7.0f1 with URP. Work in E:\Work\UnityTests\Assignment. Start with Assignment.pdf, Quack-Sort-Observations.md and docs/README.md, PLAN.md, GAME_DESIGN.md, ART_DIRECTION.md, ASSETS.md, ISSUES.md and DEV_LOG.md. Inspect the current project and imported art in Assets/_PlushParade/Art. The 15 FBXs share one material. The original level 3 obstacle is undecided.

This chat starts with discussion only. Do not implement or edit files until we agree. Separate assignment requirements, observed reference behaviour and proposed rules. Recommend the smallest architecture that supports three data-driven levels across two or more layouts, scene-independent rules, unit tests and polished presentation. Explain tradeoffs and avoid unnecessary frameworks.

Walk through one tap from release through belt travel, collection and box completion. Show who owns state, time, capacity and reservations, how animation stays in sync, and how pause, restart, win and loss work. Address odd vacancies, source re-entry, a full belt with a pending match and both obstacle options. Propose level authoring and validation, Unity scene and prefab responsibilities, folders and assembly boundaries, tests and an incremental build order. Start with a concise recommendation and the first decision we should make together.

Keep Git local. Follow AGENTS.md. Read the installed official Unity CLI skill before connecting and use the official Unity CLI for Editor operations. Use Graphify for dependency and impact analysis outside Assets and verify against source and saved scene references. Diagnose and report unavailable tools before substituting. Use live Blender MCP exclusively for Blender work.

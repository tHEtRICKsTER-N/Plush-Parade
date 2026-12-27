# Plush Parade UI design handoff

**Archived brief.** See [current play instructions](PLAY.md) and [next session](POLISH_HANDOFF.md). The instructions below document earlier work.

Historical brief. The design pass is complete. Use the [UI specification](UI.md) and [current plan](PLAN.md) for new work.

---

We are developing Plush Parade, an original portrait mobile puzzle game in Unity 6000.7.0f1 with URP.

Workspace: E:\Work\UnityTests\Assignment

I have three years of Unity development experience. This technical assignment expects AI-assisted development. Help me demonstrate sound engineering judgment by reviewing, directing and validating the work.

## Start with the project

Before designing, read:

- docs/Assignment.pdf
- Quack-Sort-Observations.md
- docs/README.md
- docs/PLAN.md
- docs/GAME_DESIGN.md
- docs/ART_DIRECTION.md
- docs/ASSETS.md
- docs/ISSUES.md
- docs/DEV_LOG.md
- docs/ARCHITECTURE_HANDOFF.md

Inspect imported artwork under Assets/_PlushParade/Art and visually review the Blender previews, especially Phone.png, Parade.png, Mixed.png, Three.png, Six.png and Six_Grey.png under Art/Previews.

The existing art includes seven plush species, open and wrapped gift boxes, modular conveyor parts, a workshop platform and one shared atlas and material. The level 3 obstacle is undecided. Respect existing Unity assets and their meta files.

## Game concept

Plush Parade is a portrait mobile puzzle in a toy packing workshop. Players tap open gift boxes to send exposed groups of plush animals around a conveyor. Matching toys automatically collect into compatible boxes. A box wraps itself when it contains eight matching toys. Players win by sorting all toys. Conveyor capacity creates strategic pressure and a possible loss condition.

The assignment requires three increasingly difficult levels, at least two layouts, editable level data, scene-independent rules with unit tests, one original obstacle in level 3, and win, lose, restart and next-level flow.

## Agreed architecture

- A pure C# simulation owns the puzzle rules and active session state.
- Unity handles input, runtime coordination and presentation.
- Gameplay time is explicitly supplied to the simulation.
- UI uses lightweight Model-View-Presenter (MVP) with passive Views.
- UI is authored as reusable Unity prefabs with serialized references.
- Google Stitch is for visual design exploration and handoff. Its generated frontend code is not production Unity UI.
- Keep the solution simple, readable, testable and maintainable. Detailed gameplay rules remain to be agreed in the architecture discussion.

## This chat's scope

Use Google Stitch MCP to design the UI and establish a cohesive visual system. Inspect available Stitch capabilities, create a dedicated project named Plush Parade, use existing artwork as visual reference where supported, and iterate on actual designs with me. If a needed capability is unavailable, explain the specific limitation before choosing a substitute.

Do not implement Unity gameplay or UI code and do not modify the Unity project. After I approve the designs, document the final UI specification in the project.

## Visual direction

Create a polished casual mobile game interface that belongs in our handmade toy workshop. Complement the existing plush models and kraft gift boxes with warm cream, soft pink, mint, powder blue and lavender. Explore rounded forms, subtle depth, soft shadows, tactile buttons, fabric details, stitches, ribbons, tags and friendly readable typography. Keep decoration restrained so the 3D puzzle board remains the focus.

Avoid generic dashboards, website layouts, visual clutter, excessive gradients, glass effects, glossy plastic styling, tiny text, reference-game imitation and decorative elements that compete with gameplay.

## UI screens and states

Design these within assignment scope:

1. Gameplay HUD with level indicator, conveyor occupancy/capacity, clear normal, warning and full states, restart control and essential feedback.
2. Level complete screen with celebration, Next Level and restart/replay.
3. Level failed screen with clear friendly messaging and prominent Restart.
4. Final completion screen after level 3 with a satisfying ending and Play Again.
5. Minimal first-level guidance if needed, a capacity warning and contextual level 3 obstacle introduction after the obstacle is chosen.

Discuss whether restart confirmation is useful before adding it.

Do not add menus, level selection, currency, lives, shops, ads, boosters, daily rewards, saving or star ratings without a clear gameplay purpose.

## Mobile and Unity constraints

Design in portrait, using 1080 × 1920 as the reference where supported. Check readability around 360 pixels wide, safe areas and cutouts, touch target comfort, one-handed interaction, accessible contrast and space for the six-box board. Do not obscure important gameplay.

The result must be practical to recreate with Unity uGUI, TextMeshPro, sprites, nine-sliced images, layout components and reusable prefabs. Consider mobile rendering cost and asset reuse.

## Collaborative process

Work one design decision at a time.

1. Assess the assignment, existing art and UI challenges.
2. Propose two or three distinct visual directions with strengths, tradeoffs and fit. Use Stitch to create visual explorations for comparison.
3. After I choose a direction, design and iterate on the gameplay HUD in board context, including normal, near-full and full capacity.
4. Design the result screens using the approved visual language.
5. Provide a design system and Unity handoff.

The handoff should cover palette with HEX values, typography and licensing, buttons and states, icons, spacing, panel treatments, capacity feedback, transitions, reusable components, prefab composition recommendations and required UI assets. Explain MVP responsibilities for Views and Presenters at a practical level.

Keep Git local. Follow AGENTS.md. For any future Unity Editor operation, read the installed official Unity CLI skill first and use the official Unity CLI. Use Graphify for Unity code dependency and impact analysis, keep generated graphs outside Assets and verify findings against source and saved scene references. Diagnose unavailable required tools before substituting. Use live Blender MCP exclusively for Blender operations.

Begin by reviewing the project and artwork, then share your assessment and the first Stitch visual explorations.

---

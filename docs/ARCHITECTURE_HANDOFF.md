# Plush Parade architecture agreement

## Agreed foundation

Plush Parade uses a pure C# gameplay simulation as its rules authority. A gameplay session owns the mutable state for the active puzzle. Unity handles input, runtime coordination and presentation. The core simulation must run without a Unity scene so it can be exercised by unit tests and used for automated level validation.

The simulation receives elapsed gameplay time explicitly. Unity requests actions and advances time, then presents the accepted outcomes and current state. Presentation must not decide gameplay outcomes.

## UI decisions

- Use a lightweight Model-View-Presenter (MVP) approach for UI.
- Keep UI Views passive. They own serialized Unity UI references and visual interaction details. Presenters handle UI display logic and translate user actions into requests.
- Author UI as reusable Unity prefabs with serialized references rather than building the full hierarchy through runtime C#.
- Design and review the visual language with Google Stitch MCP before Unity UI implementation. Stitch output is a design reference and specification for recreating the UI in Unity.

## Design principles

- Keep one authoritative owner for mutable gameplay state.
- Keep the gameplay core independent of UnityEngine.
- Make gameplay time explicit and controllable in tests.
- Use explicit, small dependencies and clear responsibilities.
- Add abstractions only when they solve a concrete project need.
- Keep the project focused on the assignment: three increasingly difficult, data-driven levels; at least two layouts; scene-independent rules; unit tests; one original level 3 obstacle; and win, lose, restart and next-level flow.

## Decisions still open

The high-level foundation is agreed. Detailed gameplay rules and implementation choices still require discussion before gameplay code begins. In particular, settle release granularity, capacity reservations, destination selection, source re-entry, loss timing, animation synchronization, level authoring and validation, obstacle choice, assembly boundaries and test coverage. Distinguish observed reference behaviour from proposed rules and test assumptions against the assignment.

The original level 3 obstacle remains undecided. The candidates in the game design draft are Oversized Plush and Stitched Together.

## Project working agreements

- Keep Git local. Do not configure a remote or push.
- Follow AGENTS.md. Before Unity Editor operations, read the installed official Unity CLI skill and use the official Unity CLI. Use Graphify for Unity code dependency and impact analysis, keep generated graphs outside Assets, and verify findings against source and saved scene references. Report unavailable required tools before substituting.
- Use live Blender MCP exclusively for Blender operations.
- Do not begin gameplay implementation until the detailed architecture has been discussed and documented.

## Next chat

Use [M1](PLAN.md) to finish the detailed architecture and choose the obstacle. The [UI specification](UI.md) defines restart, pause, warnings, result flow and DOTween ownership. Resolve the simulation contracts those views need before implementation.

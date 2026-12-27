# Plush Parade architecture agreement

**Archived brief.** See [current play instructions](PLAY.md) and [next session](POLISH_HANDOFF.md). The instructions below document earlier work.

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

## M1 outcome

This is the historical foundation. The [approved architecture](ARCHITECTURE.md) supersedes the open design questions. [Game design](GAME_DESIGN.md) records Stitched Together and the evidence limit. Continue with the [M2 handoff](M2_HANDOFF.md).

## Project working agreements

- Keep Git local. Do not configure a remote or push.
- Follow AGENTS.md. Before Unity Editor operations, read the installed official Unity CLI skill and use the official Unity CLI. Use Graphify for Unity code dependency and impact analysis, keep generated graphs outside Assets, and verify findings against source and saved scene references. Report unavailable required tools before substituting.
- Use live Blender MCP exclusively for Blender operations.
- Do not begin gameplay implementation until the detailed architecture has been discussed and documented.

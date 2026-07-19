---
name: build-paper-man-unity-demo
description: Implement, integrate, diagnose, or verify gameplay and production tasks for the Paper Man Unity project. Use for the five-minute dual-character Demo, including artist/paper-person control switching, 2.5D movement, line-resource drawing, body-state abilities, cabinet puzzle flow, scene integration, play-mode validation, performance, or Windows builds.
---

# Build Paper Man Unity Demo

## Start from project evidence

1. Read `The-GET-main/Rules/RULE.md`.
2. Read `docs/PaperMan_GDD.md`.
3. Inspect the current target scene, scripts, and dirty worktree.
4. Separate implemented, unverified, and planned behavior.

Treat `Assets/PaperScene/Scene/Prototype_MeetingRoom.unity` as the current prototype evidence, not automatically as the final scene.

## Work milestone by milestone

Convert each request into one observable result and one stop rule. Prefer this order:

1. Control ownership and active camera.
2. Paper movement and platform contact.
3. Drawing, resource, and body state.
4. Reset and checkpoint recovery.
5. Cabinet connection and completion.
6. UI, audio, art, performance, build.

Implement the smallest change that satisfies the current milestone. Do not build later milestones early.

## Preserve the dual-line design

- Keep both characters in one physical room.
- Let the artist alter reality or draw.
- Let the paper person traverse artwork.
- Require a paper action before the artist completes the real action.
- Keep walls non-playable; use created 2D surfaces only.
- Make drawn length and paper body share one resource.
- Keep `R` recovery available without scene reload.

## Respect the five-day scope

Prioritize the complete five-minute route over additional rooms or systems. Treat the ladder/arm state, elaborate animation, particles, save data, controller support, and extra exit conditions as cuttable unless the GDD priority changes.

Avoid general quest frameworks, event buses, custom editors, or data abstractions for the six-step Demo flow.

## Integrate team assets safely

- Scene art delivers correctly scaled prefabs, materials, and collider requirements.
- Concept art delivers paper-body states, artwork backgrounds, UI, and VFX textures.
- Keep gameplay colliders and logic roots stable while replacing visuals.
- Verify imported assets in the target scene before changing gameplay around them.

## Use Unity MCP carefully

Use Unity MCP only when its session is connected and the Paper man project is the active instance. Prefer it for scene inspection, Console reads, Play-mode checks, and reversible component edits.

If MCP is unavailable, inspect serialized scene and source files. Do not claim Play-mode success from file inspection alone; give the user the exact Unity verification step.

## Verify every change

For code or scene work, check in proportion to risk:

- C# compiles without new errors.
- Serialized references remain assigned.
- The changed mechanic works in Play mode.
- `Tab`, `E`, and `R` retain their defined behavior.
- Reset cannot leave the paper person trapped.
- The full route remains finishable.
- No unrelated files were changed.

For final acceptance, run the Windows build from a clean launch and complete three consecutive playthroughs.

## Protect the workspace

- Follow the repository rules exactly.
- Preserve unrelated user edits.
- Do not refactor adjacent code.
- Do not add packages without approval.
- Do not commit unless requested.
- Report anything still unverified.


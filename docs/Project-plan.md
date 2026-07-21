# Paper Man — Project Plan / Prototype Map

## Project intent

**Paper Man** is a five-minute dual-perspective puzzle-platformer set inside a single artist's studio. The player switches between an artist moving through a three-dimensional room and a paper person travelling across selected, human-made flat surfaces within that room.

The project is not trying to simulate a whole studio or build a long sequence of escape-room puzzles. Its prototype asks one focused question: **can a physical change in the room, combined with a visible sacrifice in the paper person's body, make the player understand the relationship between two layers of space?**

The artist is emotionally stuck rather than simply imprisoned. The paper person can be read as a small externalized piece of the artist's capacity to imagine and act. This gives the mechanic a thematic direction without requiring a fully explained narrative.

## Experience goals

The intended emotional movement is:

`confinement → curiosity → playful discovery → deliberate trade-off → small release`

The player should first notice that the exit cannot be used directly. Switching to the paper person reframes the room: artworks are no longer decoration, but places that can be entered and traversed. Once drawing becomes available, the player should realize that making a path also weakens the character who needs to walk it. The final cabinet interaction should make the two perspectives feel mutually necessary.

## Design pillars

1. **One room, two spatial readings.** The artist operates in the physical studio; the paper person operates on selected 2D works placed inside that same room. The wall itself never becomes a generic playable platform.

2. **One material, two meanings.** A line is both a route and part of the paper person's body. Spending it creates a useful platform while reducing capability, so the resource is felt rather than displayed as a detached meter.

3. **Actions cross the boundary.** Paper-world progress must enable a real-world interaction, and a real-world adjustment must alter paper-world adjacency. The cabinet is the smallest planned example of this reciprocal relationship.

4. **Readable before rich.** In a five-day student production, each puzzle beat must communicate itself through layout, contrast and immediate feedback. Optional complexity is less valuable than a short route that a new player can complete unaided.

## Prototype map

The final studio layout is deliberately not fixed yet. The map below describes functional relationships, not a final floor plan or asset placement.

```text
                         PHYSICAL STUDIO

 [Exit door: unavailable]        [Pen: artist can collect]
          |                                  |
          |                                  v
          |                        drawing becomes available
          |                                  |
          v                                  v
  establishes confinement             [Artwork A / Paper start]
                                             |
                                     basic movement tutorial
                                             |
                                     paper progress / cue
                                             v
                              [Artist changes cabinet-door state]
                                             |
                            real-world alignment changes adjacency
                                             |
                                             v
                             [Artwork A] ===== seam ===== [Artwork B]
                                   draw a limited route       paper goal
                                             |                   |
                                             +--------+----------+
                                                      v
                                   artist can complete cabinet interaction
```

The cabinet is a prototype of a broader design language: an ordinary studio object changes how two created surfaces relate. Later versions could explore other relationships (power, keys, hidden materials, overlapping works), but they are not assumed for this demo.

## Intended five-minute route

| Beat | Player action | What it is intended to teach or test |
|---|---|---|
| 1. Establish the block | The artist approaches the studio exit and receives a clear unavailable-state response. | The room is bounded; direct escape is not the solution. |
| 2. First paper traversal | The player switches to the paper person and crosses an already-complete short route. | Switching control and 2.5D movement are legible before resource pressure appears. |
| 3. Gain the drawing tool | The artist returns to the room and picks up a pen. | A physical interaction can unlock a paper-world possibility. |
| 4. Create a route | The artist draws across a marked artwork area, using a limited shared line resource. | A route has a visible cost; the player can experiment and use reset. |
| 5. Reconfigure the room | The artist closes or otherwise aligns a cabinet door carrying part of an artwork. | Object state in 3D changes adjacency in the flat worlds. |
| 6. Complete the loop | The paper person reaches the goal across the aligned seam; the artist performs the resulting cabinet interaction. | Neither character alone solves the puzzle; the demo ends on a clear local release. |

This route is a design target, not a promise that every beat is already implemented. Resource thresholds, exact obstacle shapes and the final art sequence should be adjusted through playtesting rather than over-specified before the first playable pass.

## Interaction model

| Mode | Primary actions | Design purpose |
|---|---|---|
| Artist | Move, look, interact, switch, draw after obtaining the pen, reset. | Observe the room, change object relationships and create routes. |
| Paper person | Move left/right, jump, switch, reset. | Traverse readable line platforms and reveal the consequences of resource use. |

Drawing is limited to explicitly marked artwork surfaces. It can bridge a gap, but it cannot become unrestricted level-editing. A single reset action clears player-drawn lines and restores the attempt, protecting the short demo from soft-locks and encouraging concise experimentation.

## Scope and production choices

The existing `Prototype_MeetingRoom` scene is technical evidence for systems such as control switching, paper movement, drawing, line platforms and cabinet connections. It is **not** the intended final room, route or visual composition. The production scene will be assembled separately from modular art and stable gameplay anchors.

For the first playable version, the team should prioritize:

- clear switching and camera framing;
- reliable paper movement, jumping and platform contact;
- one understandable drawing/resource decision with reset;
- one real-world / paper-world cabinet relationship;
- interaction feedback, basic UI and a clean five-minute route.

The following ideas remain optional until the core route is stable: elaborate arm/ladder states, additional exit conditions, multiple rooms, dense environmental storytelling, advanced VFX and a more complex narrative conclusion.

## Team workflow

| Role | Primary deliverables | Dependency / handoff |
|---|---|---|
| Lead programmer / designer | Flow state, switching, drawing/resource logic, scene integration and final acceptance. | Publishes stable gameplay anchors and interaction requirements. |
| Supporting programmer / designer | Paper camera support, UI and feedback hooks, playtest support and isolated systems. | Integrates against the lead's stable interfaces; reports blockers early. |
| Environment artist | Modular studio, cabinet/door, props, lighting, materials, colliders and prefabs. | Keeps cabinet pivots, playable artwork carriers and interaction props as separable objects. |
| Concept artist | Paper-person states, artwork backgrounds, UI/VFX graphic language and visual reference. | Supplies readable contrast for paths, goals and drawable areas. |

Daily integration should protect the only playable main scene. Art can be developed in prefabs or isolated scenes, while programmers use explicit placeholder anchors until approved assets arrive. After the midpoint, new mechanics should be treated as cuts unless they directly repair clarity or completion.

## Evidence and open questions

The repository currently contains a prototype scene and scripts for several core mechanisms. File inspection alone does not prove an uninterrupted Play-mode route, so the project should treat complete playthrough, console cleanliness and Windows build behavior as verification work rather than assumed facts.

The first playtest should answer these questions:

1. Does the player immediately understand which character is currently controlled?
2. Can the player see where drawing is allowed and what it costs?
3. Is the cabinet alignment readable as a change to paper-world connectivity?
4. Does the reset feel like a planning tool rather than a punishment?
5. Which body-state change is the smallest version that creates a meaningful decision without obscuring movement?

If these answers are unclear, the team should simplify the route before adding more content.

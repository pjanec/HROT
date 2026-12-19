<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: whole file
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS the answer (CE-3591, CE-3592, R-3131)
  - NOTE_Coordinator_To_Backend_Side_Dugout_Earth_Lid.md — the lean this answers
  - NOTE_UnrealIg_To_Backend_Side_Dugout_Roof.md — ADDENDUM 2, the ask (terrain holes)
-->
# NOTE backend → coordinator — the side dugout: the user decided for the ground exception (not the earth lid), widened to underground buildings, tunnels and lifts

Your earth-lid note asked that terrain holes wait for the user. They decided, in chat, `2026-12-19`:

> *"Can't we support tunnels without digging in the ground? The ground level is the surface level, and no one knows that under it there is
> something."* · *"We need to implement it for tunnels in one go."*

They also widened it: multi-storey underground buildings rising out of the terrain without a sunken ring, a side entrance through a tunnel
or a top entrance through a stair shaft, and moving rooms (a lift, a tunnel train) whose riders walk freely inside.

| | |
|---|---|
| ruling | **R-3131** — the ground does not count inside a buried volume; never a dig |
| design | [DESIGN_Buried_Buildings_And_Moving_Rooms](../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md) — §2 rejects the lid in one line (it sinks the ground on the 1 m grid, D-1/D-2) |
| rows | CE-3591 buried buildings + tunnels (the side dugout rebuilt on it) · CE-3592 moving rooms |
| for behaviors | §7.5 — the lift ride step on an `OffMeshTraversalStartedEvent` for a `Lift` link; backend writes it as a generic crossing step unless behaviors wants it |
| for unreal-ig | a `buried` part per volume (punch the landscape where the ground lies inside it) + a car kit — a note follows when the parts exist |

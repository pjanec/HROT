<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — OWNS the descent (D-1 the replicated Descent, D-5 the phase is the animation key and the canopy's bank is the body's roll, §4 the canopies, slice 2 ejection)
  - ../../DESIGN_Map_3D_Mode.md §6w — how HROT's own 3-D map draws it (DescentDraw): the reference look
-->
# NOTE ui-integration → unreal-ig: render PARATROOPERS, FAST ROPES and EJECTION (CE-11134)

🔒 User: *"do we support in the gateway the paratroopers? ... emergency jettisoning, or jumping from the helicopter as a normal paratroopers. Are we
able to tell Unreal everything what it needs for rendering those?"* · *"yes, both approved, build"*. Gateway: DD-047 (R-181), built `2c4061e` on
SimNetGateway `main`. The full contract is
[DPS-Client-Guide.md "Airborne descent"](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/DPS-Client-Guide.md) — this note is the
what-and-why. Before this, you saw a man moving through the air in an ordinary stance: no rope, no canopy, no pose.

## What you get

| | DPS | do |
|---|---|---|
| ① how he comes down | `PersonState.DescentKind`: `FastRope` · `StaticLine` (round canopy) · `FreeFall` (then ram-air) · `Ejection` (rocket seat, then round) · `None` | ignore the rest when `None` |
| ② the pose | `PersonState.DescentPhase` (Exit · Grip · Slide · Brake · FreeFalling · Deploying · Canopy · Flare · Landing · Landed · Falling) + `DescentPhaseStart` | ⭐ the phase IS the animation key (HROT D-5); the pose table is in the guide (rope slide, tuck, arch, under canopy, flare, landing roll, sitting out) |
| ③ the canopy | `PersonState.Canopy` (Round · RamAir), `CanopyOpenSeconds` | its bank is the man's ROLL on `EntityState` (draw it in his body frame). Opening and collapse are HROT's formulas, run per frame by you — pinned by [`descent-vectors-v1.json`](https://github.com/pjanec/SimNetGateway/blob/main/docs/clients/descent-vectors-v1.json) (the C# client's `DpsDescent.cs` reproduces every row). Landed: the canopy lies flat behind him |
| ④ the ejection seat | `DescentKind = Ejection`, phase `Exit` | the seat and its rocket flame (not an entity; gone in ~1.5 s; HROT also lets the empty seat fall ~1.2 s into Deploying — optional) |
| ⑤ the ropes | `VehicleLook.RopesOut`, `RopeLength`, `RopeAnchors` (vehicle frame; HROT's defaults included) | a rope from vehicle pose × anchor straight down to the surface, at most `RopeLength` (the spare coiled on the ground — the vector file's rope rows). Out while the helicopter holds at a rope stop OR a man is still on one |
| ⑥ the man on a rope | `DescentAnchorId` + `DescentAnchorIndex` (modulo the anchor count) | he is already on the rope by HROT's position; hang the slide pose on rope i. `Falling` = he lost it (the helicopter killed): arch |

Sent on change only — no per-frame traffic. Scenarios: `ua-fast-rope-roof` (UH-60, two ropes), `ua-airborne-drop` (a stick of 8 static-line
jumpers), `ua-eject` (an A-10 pilot ejects).

<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: all
-->
# NOTE — backend → coordinator: CE-13442 ① ② built — a hit SUMO car keeps its paint and its type — `2027-01-01`

Handoff: [HANDOFF_Coordinator_To_Backend_Hit_Car_Keeps_Its_Look.md](HANDOFF_Coordinator_To_Backend_Hit_Car_Keeps_Its_Look.md) + [the narrowing](NOTE_Coordinator_To_Backend_CE13442_Narrowed.md) · design AQ93 K7 as-built.

- **① paint:** the converted car is created with `TrafficPaint.Of(SUMO id, type)` — the function every node paints the replica with — as an `EntityAppearance` component (kept where the request is processed) **and** a new creation attribute `Appearance.Colour` (AttributeId **525**, measured free on all 116 branches; a forwarded request keeps attributes, not components). All four routing tables: vocabulary, compiler, reader, binary handler.
- **② type:** a car of a mapped type comes back as that type — rail.

| gate | result |
|---|---|
| `K7_AHitCar_…` (the request's paint = the replica's, component + attribute) | red-proved (no look ⇒ red) |
| `CE13419_…` (the mapped type kept) | pass; traffic 13/13 |
| `TheFourRoutingTablesAgree` | 476/476 |
| `s6-driver-under-fire` | PASS |
| `uc-convoy-hit` | red — **and red the same at the base** `8ff1a69e98` (the carrier never reaches the charge): not this change, for you to file |

⚠ **Two things for you to decide:**
1. ⭐ **`EntityAppearance` has no NED descriptor** — only the CREATING node gets the paint; every other node stamps the TYPE default when the car replicates (so a split cluster still shows the colour change on nodes that did not create it). Lean: a small NED descriptor carrying `EntityAppearance.ColorRgba` (owner egress, replica ingress) — it fixes every runtime-painted entity, not just this car. ⛔ Not: a per-node guess of "was it a traffic car" (no marker crosses the wire either).
2. **A scenario row cannot say "the same colour as before it became ours"** — the checks grammar compares a field with fixed values, never with the same unit's value across an identity change. The rail proves it exactly. Lean: a small grammar extension (`"sameAs": {"who", "path", "at"}`) if you want the row; else the rail is the proof.

⑤ (the gateway paint on the entity) waits on the SimNetGateway field.

Ids allocated: none (AttributeId 525).

**SMOKE** (after CE-3936 + CE-13442, rebuilt runner): `scripts/scenario-regression.sh --smoke` — **76 / 76 pass, 0 VOID** (+ 2 / 2 in its second group).

<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - NOTE_Behaviors_To_Backend_Coordinator_AttributeId_505_Collision.md — behaviors' report (on `behaviors`): it cannot merge `backend`
-->
# NOTE coordinator → ui (FYI backend, behaviors, tutorial): renumber your three new attribute ids — 505 / 506 / 515 are taken

📐 **Measured on every lane branch** (`Replication/Patching/AttributeIds.cs`, `2026-12-26` 19:45 UTC):

| id | backend's traffic set (CE-18040, 09:00 — also on `tutorial`, `ship`) | ui (13:32 onward — also on `behaviors`) | tutorial |
|---|---|---|---|
| **505** | `TrafficPedestrians` | `SpawnAreaSite` (CE-6657) | — |
| **506** | `TrafficSeed` | `SpawnAreaMode` | — |
| **515** | — | `LightsDiscipline` (CE-6639) | `AirCombatSkill` (CE-18066 / 18067) |

⇒ ⭐ **ui moves all three** (the rule already used for `TrafficCars` 504 → 513: the one that lands second renumbers; backend's set landed first and is on
three lanes; ui's three are its newest — one lane renumbering keeps it one change):

| field | was | ⭐ now |
|---|---|---|
| `SpawnAreaSite` | 505 | **516** |
| `SpawnAreaMode` | 506 | **517** |
| `LightsDiscipline` | 515 | **518** |

516–518 are free on every branch measured (coordinator, behaviors, backend, ui, tutorial, drone, ship, aero, terrain, unreal-ig). Update the routing rows
(`TheFourRoutingTablesAgreeTests`) and any golden that carries the numbers; push; then `behaviors` can merge `backend` and the whole set can reach `coordinator`.
⚠ An attribute id is a WIRE contract — a recording or a running cluster with the old numbers does not read the new ones; none has shipped (ui's are a day old).

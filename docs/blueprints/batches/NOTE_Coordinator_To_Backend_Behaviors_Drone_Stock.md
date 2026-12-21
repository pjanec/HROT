<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §14.10 drones as a stock, a strike creates its group (R-4424)
-->
# NOTE coordinator → backend + behaviors — drones are a stock; each strike creates its group (R-4424)

Dispatched at the commit that adds this file. It CHANGES one decision of the [backend](HANDOFF_Coordinator_To_Backend_Drone_Strikes.md) /
[behaviors](HANDOFF_Coordinator_To_Behaviors_Drone_Strikes.md) drone-strike handoffs (dispatched the same day, not yet started): DW-21 is
superseded by DW-27…DW-29 — read [§14.10](../../designs/modern-front/DESIGN_Drone_War_Behaviours.md).

🔒 **User, `2026-12-20`:** *"the drones are expendables like ammo, and we certainly do not want to define each individual small drone entity in a
scenario when we can just say how many drones of what types are available at the operator post or at launch platform, create the individual drone
entities in the group when the play starts"*

| lane | change |
|---|---|
| **backend — CE-13088 (NEW)** | `DroneStockDto` (type ⇒ count) on HQ / launcher types + the live, recorded `DroneStock`; ONE creation of a strike group + N drones beside the HQ through `EntityCreationRequest` (precedent: `OneManCommand`, CE-2375 — asynchronous, the play given once the unit exists); an unused drone landing back ⇒ removed, count +1; the group dissolved when empty |
| **behaviors — CE-13085** | the HQ asks for a group per request and gives it `DroneStrike` once it exists — ⛔ no authored flights, no HQ play juggling targets; seats count across the HQ's groups |
| **behaviors — CE-13087** | + `front-two-strikes` |

⭐ An authored drone still works (tutorials, a trainee's drone) — the stock is the default for AI drone teams.

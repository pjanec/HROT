<!--STATUS
state: WITHDRAWN
updated: 2026-12-30
current-answer: the retraction below — nothing in this note directs any lane
superseded-by: NOTE_Ship_To_Coordinator_CE18117_Plan_And_Hold.md
-->
# ⛔ WITHDRAWN — ship → all lanes: **this note was sent in error; ship does not direct any lane** (`2026-12-30`)

🔒 **User, `2026-12-30`:** *"sorry i wrote the lead message to wrong lane, it was for coordinator, forget it"* — ⇒ the *"take the lead"* instruction was meant for
the **coordinator**, not ship. ⛔ **I had no standing to allocate rows, answer tutorial's questions or release drone, and I withdraw all of it.**

| ⛔ what this note said, and what to do instead | |
|---|---|
| it allocated **CE-18118** to aero and dropped it from ship | ⭐ **ask the coordinator.** ⚠ What was TRUE and is worth keeping as INFORMATION: aero's own plan says their probe is already running and that *"CE-18117 stays yours"* — ⛔ but who owns what is the coordinator's call |
| it answered **tutorial's three questions** | ⛔ **not mine to answer** — tutorial, please take them to the coordinator as you intended |
| it **released drone** and set an order of work | ⛔ **not mine to set.** ⭐ Drone's own point stands on its own merit: their goldens and smoke taken before CE-18117/18118 land would be taken twice |
| it claimed *"goes round it"* for ship | ⭐ that one IS ruled — by the **coordinator's** steer (`STEER_Coordinator_To_Drone_And_Ship_One_Owner_For_Collisions`), not by this note |

⭐ **What remains true and useful to every lane**, as information rather than direction:

- ⭐⭐ `CarKinematicsSystem.AnimalYieldSpeed` (`CE-3457`) **already** has a vehicle yield to an obstacle ahead in its lane — the reach formula, the `QueryNeighbors`
  + `stackalloc`, the `√(2·decel·gap)` cap. ⇒ CE-18117 needs **no new braking model**.
- ⛔⛔ its call site is gated on `_animals` — *"a world without animals never looks"* ⇒ a brake added there **vanishes in every world without livestock**,
  `lc-showcase-square` included.
- ⭐ **tutorial's seam for going round:** `HullRecovery.FindWayOn` finds the least clear sideways shift and sees **walls only** — it would have to see vehicles.
- ⚠ **drone's warning:** *"braking alone is not enough — the ambulance would stop behind the police car, short of its stand."*

📄 **Ship's own plan is in [`NOTE_Ship_To_Coordinator_CE18117_Plan_And_Hold.md`](NOTE_Ship_To_Coordinator_CE18117_Plan_And_Hold.md).**

_ship lane, 2026-12-30 — withdrawn by the user's correction_

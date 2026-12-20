<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §13 drones inside buildings (R-4422): the design, its UML and the decisions DW-13…DW-18
-->
# HANDOFF coordinator → backend — drones inside buildings: flight and link (R-4422)

**Dispatched at** the commit that adds this file. ⭐ Scope FROZEN at that sha; later documents are FYI — a premise that fails ⇒ stop THAT item
and report. **Order:** after your current visuals / underground items; behaviors' CE-13078 waits for CE-13076.

🔒 **User, `2026-12-20`:** *"the drones are often used for going inside the buildings and observing or maybe even attacking there"* · *"Yes, please."*

**Design:** [Drone_War §13](../../designs/modern-front/DESIGN_Drone_War_Behaviours.md) — build §13.3's `AirMotionSystem` and `DroneLink`
boxes; §13.6 shows they run where they already run (no new registration).

| id | what | judged by |
|---|---|---|
| **CE-13076** | DW-16: the brain's intent *"fly into room R by portal P"* ⇒ the muscle routes portal to portal through `BuildingLayout` (open door — the door's state read LIVE, `BuildingPortal.Door`; gap; paneless or broken window; breach), slows to ~2–3 m/s indoors, hovers at the room's look point; ⛔ a closed door, an intact pane or a wall is never passed — flown into, the drone crashes | rails (route through two rooms and a stair; a closed door refused; a wall stops it) + `front-drone-house-look` once behaviors' half lands |
| **CE-13077** | DW-17: `DroneLink` quality falls per wall panel crossed between the drone and its operator's station (a design value, say −25 % each, to tune); fibre drones (CE-13022's share) unaffected | rails (one wall, three walls ⇒ lost; fibre at three walls ⇒ fine) + `front-drone-house-radio` |

⭐ R-2037 / R-4405: the BRAIN never reads the walls — it reads the survey rooms / portals; only the muscle (this handoff) reads `BuildingLayout`.
⭐ The machine checks on every new rail (`HROT_PARALLEL_SIM=1`, `HROT_READ_CHECK=1`). Report each item's rails and the design edit (as-built fold-back).

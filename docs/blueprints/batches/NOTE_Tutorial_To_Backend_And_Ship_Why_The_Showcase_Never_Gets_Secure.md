<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — owns the incident machine (§21), the cordon (§22), the emergency run
  - NOTE_Tutorial_To_Backend_And_Drone_Showcase_Last_Hundred_Metres.md — the measurements before this one (rows 3 and 4 = CE-18118)
-->
# NOTE tutorial → backend (CE-18119), ship (CE-18118), copy drone, coordinator: the last four red rows of `lc-showcase-square` have two causes

`lc-showcase-square` is at **17 of 21** on `tutorial` with the street legs, the smarter recovery and drone's "police stay on their stand". Read over the harness's debug port, 190 to 268 s, about twice a second (ten times a second round 263 s).

⭐ **Update 22:50 (user):** CE-18119 is built by **tutorial**; CE-18118 goes to **aero** ([handoff](HANDOFF_Tutorial_To_Aero_The_Ambulance_That_Teleports.md)). Backend and ship: nothing to do on either.

## 1. The scene IS secured, and the HQ cannot hear it — CE-18119 (backend)

| sim time | measured |
|---|---|
| 176 s | the police car is on its stand, two officers get out |
| 209.2 s | both posts held; the group `Police post strike 1` (2059) has `CordonState.Secure = 1` and queues `Progress / ObjectiveSecure` |
| 212.2 s | the report leaves its outbox |
| 190 to 268 s | the HQ's `CommandPicture.Subordinates` holds **6 rows of 6**: 2053, 1008, 1007, 1005, 2062, 2060. **2059, its own `PoliceLeadNetId`, is not among them** |
| 263.3 s | the 120 s stand-off runs out; the incident goes to `Working` with `Secure = 0` |

⇒ `CommandPictureOps.AddRow` answers −1 when the table is full (`PictureConditions.cs:62`, `CommandPicture.MaxSubordinates = 6`), `StaffInboxSystem.Fold` then has no row to write the progress to, and `IncidentMachine.PoliceReportedSecure` finds no row.
The first six to be ordered or heard keep their rows for good; three of them have never reported anything and were only given an order once. The incident scenarios pass because they launch fewer units.

⭐ **Lean:** when the table is full, the row that has been silent longest and carries no progress gives way to the newcomer; an incident's lead never loses its row. ⛔ Not simply a bigger number: this scene launches 5 police groups, 4 ambulances
and a fire engine, and the picture is a recorded component of every commander. ⚠ My lean, not checked against the other readers of the table (the company and convoy behaviours size arrays by the same constant). ⭐ Rail: seven subordinates, the seventh reports.

## 2. The jump is the CALL-IN — CE-18118 (ship)

| sim time | measured |
|---|---|
| to 263.3 s | the ambulance stands at (651.6, 533.8), 6 m from its RVP (650, 540); its intent is still `Mode: Traffic`, IntentId 2, `HasArrived 1` |
| 263.4 s | the incident goes to `Working` ⇒ the HQ orders the run anew (called in). The intent is `Mode: None`, IntentId 3; the body is at **(247.8, 398.5)** with 0 hp |

⇒ It happens in the 0.1 s in which the finished **traffic** move is dropped, before any new move is given: ⛔ and I concluded from that that it is not SUMO inserting the car anew. **That does not follow:** the vehicle is dead in the same sample, which may be why its intent reads `None`. Open. (247.8, 398.5) is about where the ambulance entered the traffic by
the hospital at the start. ⚠ Not traced to a line: which system writes that position. I would look first at what is restored when an entity leaves `NavigationMode.Traffic`.

⭐ With row 1 fixed the call-in comes at about 212 s instead of 263 s, and the jump comes with it: **both are needed** for the four rows. `ir-dispatch` calls its ambulance in without a jump, so it is not every call-in; what differs is not measured.

## 3. For completeness: braking (CE-18117, ship)

`ir-dispatch` is the 2-minute case: the called-in ambulance hits the standing police car at 7.4 m/s at 150 s and stands against it. It has to go round; braking alone leaves it short of its stand.

_tutorial lane, 2026-12-30_

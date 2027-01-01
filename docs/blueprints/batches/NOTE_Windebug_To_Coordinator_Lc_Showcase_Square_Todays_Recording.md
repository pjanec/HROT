<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: §0 first (two premises to correct), then one section per handoff item
related-designs:
  - ../../RUNBOOK_Replay_Analysis_Over_Http.md — HOW this was measured
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — OWNS the responders' behaviour
-->
# NOTE — windebug → coordinator: `lc-showcase-square`, measured from TODAY's recording — CE-13437 (`2027-01-01`)

## 0. ⛔ Two premises to correct first

**① The handoff names yesterday's recording.** The user confirmed the run to analyse was made today.

| | `874488ff…` (named in the handoff) | `769686e5-ca3c-4a7c-8848-d5669e22e485` (**measured here**) |
|---|---|---|
| started (its metadata) | `2026-12-31` 10:13 UTC | `2027-01-01` 09:50 UTC |
| HROT-live checkout then (its reflog) | `0aeb0fde93`, not `14413f1406` | `14413f1406` |
| terrain | `demo-city-roads` (the scenario file at that commit) | `demo-city-green` (in the recording) |

The earlier note's ram car and `Fear` numbers come from yesterday's run. The ram car result holds today; the fear result does not (②). Its metadata was never finalised, but it opens by id. Sim time ends at 785.6 s. Network ids differ from the earlier notes after about 2071.

**② ⛔ CE-13435: the crouch / prone is NOT fear in this run. It is the soldiers' under-fire movement.** Behaviors has started on the fear premise, so please steer them.

## ② The medics (behaviors, CE-13435)

**Stance.** Paramedic 2092, sim 214–240 s: `Fear.Value` **0** throughout, `UnderFireMove.Threatened` **1**, `Phase` alternating `Moving` / `Down`, and `StanceIntent` alternating `Crouched` / `Prone` with it. Paramedics 2109, 2110, 2120 and 2121 have fear 0 in every 6 s sample of the run.

- **Cause:** `TacticalGait.Threatened` (`LocomotionMoveTo.cs`) is true for ANY remembered contact that is "in the fight" and for any anonymous sound. It never asks whose side the contact is on. The contacts listed for 2092, 2121 and 2110 are other medics, casualties, bystanders and unidentified footsteps; each one whose side I read is `Neutral`.
- ⇒ Turning off the civilian fright reaction for responders would not fix this.
- Fear does occur: 2075 / 2076 reach 0.91 (frights at 271 and 300 s), but above 0.3 in only 4 % of samples.

**Who treats whom** (`CasualtyClaim`):

| sim s | medics | same man |
|---|---|---|
| 264–268 | 2093, 2109, 2110 | 1845 — **already dead** (health 0 at 264 s) |
| 328–331 | **all seven living medics** | 1845, dead |
| 332–about 375 | **all seven** | 1809; 2075 is still on him at the last sample |

- The claims exist but are taken together with the same timestamp, so none sees another's. They are also re-taken continuously: **10,162** claim changes in the run.
- Drone's CE-15056 (the farther medic lets go) targets this. ⚠ Please have it checked with seven medics, and with a dead man as the target.
- By code, not measured: a casualty who is already stabilised goes straight to the stretcher with no claim (`MedicalResponseBehavior.Waiting`).

## ① The jam (aero, CE-13434)

**Two vehicles are given the same stand, twice:**

| stand | vehicles | result |
|---|---|---|
| (710, 400) | ambulances 2117 and 2070 | 2117 takes it at 285 s. 2070 ends at (724, 397) |
| (720, 400) | police 2072 and 2115 | 2072 takes it at 81 s. 2115 ends at (719, 394) |

- **They also share the rendezvous** (650, 510): 2070, 2104, 2106, 2115, 2117.
- **First contact found: sim 271–272 s at that rendezvous**, 2070 with 2115, about 5 m apart: health 320 → 295 and 300 → 260.
- **60 s later (330 s):** 2070 stands with its centre **3.0 m** from police car 2072, and stays so to the end. 2115 is beside them.
- **Why nobody backs off:** each run has reached leg 4 (`Working`), so it counts as arrived and has no move to recover. 2070, 2106 and 2117 are still there, empty, at the last sample. Each waits for a casualty.

## ③ Siren / beacon (backend, CE-3936)

- **1,900** `VehicleLights.Emergency` changes over all vehicles; 261 on 2070 alone.
- Of every 4th flip of 2070 (66 sampled), **56 are on leg 3 (`ToStand`)**, road-use flags 128. On legs with flags 192 (priority) it is nearly steady.
- **Cause:** two writers disagree. `EmergencyRunBehavior.SetBeacon` sets beacon + siren on leg 3; `LightRuleSystem.EmergencyOf` keeps them only for the crew's switch or a priority move, and clears them.
- Once parked (leg 4) the 6 s samples read 0: beacon off too, where your steer wants beacon only.

## ④ The ambulance reversing over a medic (no row)

**Ambulance 2089 kills paramedic 2092 at sim 359–360 s, near (735, 412).**

| sim s | |
|---|---|
| by 336 | casualty 1022 is aboard and 2089 is already leaving (leg 5); 2092, who loaded him, is still walking to board (step 3) |
| 336–356 | 2089 manoeuvres near (730–757, 405–416), forward and back; 2092 follows it on foot |
| 357–360 | 2089 reverses at −2.0 m/s and closes from 10.2 m to 1.0 m. 2092: health **100 → 0** |
| to 362 | it keeps reversing |

CE-18137's rule covers setting off, not this. CE-15056 (wait for the medic) should remove this case. ⛔ Reversing into a person on foot stays open: it needs a row.

## ⑤ No firefighters (tutorial, CE-13436)

The engine 2085 carries **nobody** (`PassengerBuffer.Count` 0 at every sample), though its commander 2084 did order it to fight (`Phase 1`, `EngineWorking 1`). All five of its seats are defined without a crew (`NedTkbCatalog.cs`, `Truck_FireEngine`); the ambulance's cab seats start with medics. Tutorial's `81c3973e27` ("rides with its crew") addresses exactly this.

**Ram car 2058 (today's run):** one health change in the run (frame 9270), 150 / 300, `Destruction None`, still present at 785 s, the end of the recording.

## ⑥ Spot reports and US aggregates (no row)

- **Who:** the responder UNITS (2069, 2084, 2086, 2103, 2116) send `Spot` to dispatch (1530). By 400 s, 2116 had numbered 620 reports and 2069 281.
- **About what:** in the samples at 300 and 400 s, mostly the **ram car at (703, 441)**. It is `Hostile` and never removed, so it stays a contact. Removing it should cut many of them.
- **Aggregates:** each responder group is created as `Unit_InfantrySquad` (TKB 302; `DroneStrikeGroups.cs:167`), whose DIS type is a US infantry squad, 11.1.225.1.2.1. ⇒ It needs a civil unit type.

## Limits

- Timelines are 6 s samples to 783 s; only the moments in the tables were read more finely. Other vehicle contacts may exist.
- I did not measure which generator sends each spot report.

## Gaps in the debug API

- `POST /replay/search` returns `networkId: null` for most hits when unfiltered, so each unit needs its own search (about 15 s on this file).
- `GET /exercises` does not list a recording folder copied in from elsewhere. `POST /replay` opens it by id.

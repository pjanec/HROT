<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole report
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §21.6e (as built)
-->
# REPORT backend → coordinator: police first aid and the CCS chain — CE-13360 / 13361 / 13362 (`2026-12-30`)

Answers [HANDOFF_Coordinator_To_Backend_Police_First_Aid.md](HANDOFF_Coordinator_To_Backend_Police_First_Aid.md) (scope frozen at `b5e5eddc2f`). Cross-lane edits, said in
the commit: aero's `SecureSceneBehavior` / `MedicalResponseBehavior`, the civilians' `CivilianBehavior.Casualty`, behaviors' `IncidentScene`, the FDP toolkit's
`IncidentPicture` (the CCS) and `CasualtiesGenerator` (`OfferStabilised`).

| row | outcome |
|---|---|
| **CE-13360** police first aid | ✅ **DONE** — a step of the HQ's own cordon order only (`firstAid` + `ccs`; an authored cordon never asks for casualties). The nearest cordon man treats a P1 (the one treatment step: Stabilised, bleeding stops), carries him to the CCS (`CarryCasualty`, ⛔ no new carry), goes back to his post. ⛔ never in a fire's danger (C3). 📐 a P1 with the type's bleed is reached at ~65 s, stabilised and at the CCS by 90 s, **never dies**, before any medic; the scene goes secure with the other man on a post (C1 holds) |
| **CE-13361** walking wounded | 🟡 **BUILT** — ⭐ *why the medic followed him:* the triage offers the wounded in one tier whether he lies or walks, and the treatment step re-issues its walk to wherever he is. Now, at an incident, a wounded man away from the CCS is told `CmdMove` (addressed) and passed over; he asks his collection point again and walks to the **published** CCS (the incident now places a `CCS <id>` marker — the gap you named). 📐 told, at the CCS at 235 s; `ir-blast-civilians` PASS. ⛔ not yet treated there (KNOWN RED row) |
| **CE-13362** the CCS hand-over | 🟡 **BUILT** — `FindWaitingCasualties` (the same generator, `OfferStabilised`; ⛔ no second ranking): a medic with room takes the first living man waiting at the CCS; a stabilised man goes straight to the stretcher. 📐 the police's P1 is **aboard the ambulance at 199 s**. ⛔ **then the ambulance cannot leave its stand** — see below |

## ⛔ The blocker on the last step — reported, not chased (R-106)

The ambulance with the P1 aboard reaches `ToExitRoad` and its own-path move to the rendezvous **fails every ~3 s without moving a metre** (trace: issued OK,
Running ~3 s, Failure, retried). ⭐ **It is not this work**: in `ir-dispatch`, before any of today's changes, the empty ambulance also reached this same
scene-plan stand (152, 167) and **never left it** (measured in the CE-13351 capture: Idle at (152.3, 168.8) to the end), while the police car drives the
identical own-path exit from its own stand. ⇒ a defect of that stand (the scene plan's `FindVehicleStand` answer) or of the run's exit from it. ⭐ Lean: its own
row — measure the vehicle's pose at the stand against the road / the hull test first.

## Also for you

- ⭐ The handoff's **IED wounded band**: on `living-town` the bomb kills within ~5 m and leaves everyone 12–26 m away unhurt (four bystanders, health 100 to the
  end) — a scene's casualties have to be authored. ⭐ It is the damage model's; I could not name its owner with confidence — please route it.
- ⭐ Seen in passing: the police car's run leaves its stand for home as soon as it arrives (`WaitsForCasualty` 0 ⇒ the Working leg goes on at once), so the
  crew's car drives away while its crew hold the cordon. Not changed here.
- [NOTE to ship](NOTE_Backend_To_Ship_FindEngineStand_Golden.md): `FindEngineStand`'s golden is stale since their CE-13350.

## Gates (the contract)

| # | gate | result |
|---|---|---|
| 1 | rails | ✅ `SecureSceneBehaviorTests`, `TreatCasualtyTests`, `SquadManeuverTests.CE133*`/`CE2615`, `EmergencyRunTests`, the civilian suites: **115 / 115** · `Fdp.Toolkits.Tests` casualty suites **13 / 13** |
| 1 | red-proofs | ✅ `CE13360_*`: the gate dropped (7 cordon rails red) · the P1 filter dropped · the treat time out of the order · the return to the post dropped — each reds. ⚠ CE-13361 / CE-13362 are proved by the scenario rows and the goldens, not by new unit rails |
| — | the incident scenarios | ✅ `ir-incident-medics` every realism row (the P1 never dies, stabilised by a policeman before any medic, at the CCS, C1 holds, loaded at 199 s, the walking man goes to the CCS) · ⛔ its 2 KNOWN RED rows (above) · `ir-dispatch`, `ir-police-cordon`, `ir-no-run-over`, `ir-medics-treat`, `ir-blast-civilians`, `ir-fire-rescue`, `ir-fire-response`, `ir-incident-fire`, `ir-incident-helicopters`, `ir-command-handover` PASS · ⛔ `ir-triage-transport` red on ONE row, *he is still aboard the ambulance at the end* — NOT this: ship's CE-13348 / CE-13354 made the admission work (he is admitted at the hospital), which came in with the coordinator merge ([noted to ship](NOTE_Backend_To_Ship_FindEngineStand_Golden.md)) |
| — | parallel read check (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 --verify ir-incident-medics`) | ✅ the same rows, no undeclared read |
| 3 | goldens | ✅ two new flat-terrain goldens, purely additive: `FindWaitingCasualties` (the stabilised P1 first, then the wounded) and `FindCasualties` (only the wounded — it had none) · ⛔ `FindEngineStand` red and `FindPatrolRoadPoint` missing — both pre-existing, not this |
| 5 | clean tree | ✅ |
| 7 | tracker | `tracker-counts.py --check` ✅; ids: none allocated (CE-13360/61/62 are yours) |
| 9 | **SMOKE** | ✅ **78 / 78**, 0 VOID (`scripts/scenario-regression.sh --smoke`, at `f9a6fa87a4`) |

_backend lane, 2026-12-30_

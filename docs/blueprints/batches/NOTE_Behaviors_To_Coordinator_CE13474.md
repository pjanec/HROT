<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — behaviors → coordinator: CE-13474 — ② fixed, ③ done by CE-13462, ① needs a decision (`2027-01-02` 07:00)

| part | state |
|---|---|
| ✅ **② the hurt driver got into the CAB** | `Embarkation.SeatFor`: a man out of the fight or in custody already rode in the back (CE-13409, CE-13375); a WOUNDED man walking to an ambulance (told to, CE-15056) took the first free seat — beside the driver. ⇒ a wounded man boarding an ambulance-service vehicle takes a back seat (its rear doors). Rail `EmbarkNodesTests.CE13474_*` red-proved. `lc-showcase-traffic-accident`: "he is got out of his seat and into the ambulance" and "the ambulance takes him to the hospital" now PASS (both red at base `cd67fba3b`); `ir-traffic-accident` PASS. Commit `205da3533` |
| ✅ **③ a medic stranded** | CE-13462 ① (the crew leaves together) |
| ⚠ **① CPR beside the car, the driver inside** | ⛔ TRIED AND REVERTED: get a man DOWN out of his seat BEFORE treating him. 📐 `lc-showcase-traffic-accident`: treatment then waits the extrication, he bleeds out — "he is not dead when they take him" red at 119.75 s, with 3 more rows. ⭐ **Lean: keep the order (stabilise where he sits, then get him out — CE-13364, and what crews do with a trapped casualty) and change what is DRAWN: a medic treating a man SEATED in a vehicle plays a treatment at the open door, not CPR.** ⚠ HROT sends the gesture `Treating`; which clip it is — CPR — is the IG's. ⇒ either a second gesture kind (`TreatingAtDoor`, a byte on `EntityDemeanour`, no wire change) that unreal-ig maps to a standing clip, or the IG picks the clip from the casualty being seated. Needs the user / unreal-ig |

## Also for the owners (evidence only)

| | |
|---|---|
| `lc-showcase-traffic-accident`: "the police car stops in the wrecks' lane BEFORE them" red | the row checks a FIXED point `[480.5, 395.2]`; ship's `274d03db0` ("the showcase's wreck rests at the car's ordered stop", after base `cd67fba3b`) moved the wreck ⇒ the point likely needs moving with it |

## Gates

| gate | result |
|---|---|
| `EmbarkNodesTests` + `TreatCasualtyTests` | ✅ 80 / 80 under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; the new rail red-proved |
| `ir-traffic-accident` | ✅ PASS |
| `lc-showcase-traffic-accident` | ⚠ 1 red: the police car's point (above), after ship's change |
| smoke | ✅ **78 / 78 PASS, 0 VOID**, 06:22 → 07:32 (69 min), `scripts/smoke-run.sh` at `1ed487c79` (CE-13462 ①/② and CE-13474 ② together) |

Ids allocated: none.

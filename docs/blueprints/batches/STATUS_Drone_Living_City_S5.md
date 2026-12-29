<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 the queue, §2 where row 1 stands
-->
# STATUS — drone lane — **Living City S5 (helicopters)**, then the tutorial queue

## 1. The queue *(the hourly self-wake-up reads this file)*
⭐ **NOW:** [HANDOFF Living City S5](HANDOFF_Coordinator_To_Drone_Living_City_S5_Helicopters.md) — CE-13317 the watch orbit, CE-13318 the air ambulance. Dispatched `0ef05c3afd`, R-4456; started marker pushed.
⭐ **THEN** (R-4449, tutorials stay drone's): Tutorials Batch 1 · Batch 2 · Batch 3 · [T55 harbour attack](HANDOFF_Coordinator_To_Drone_Tutorial_T55_Harbour_Attack.md) · [smoke / flight reds](HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md) · [acro → drone hatch release](HANDOFF_Acro_To_Drone_Hatch_Release.md).

## 2. Row 1 — CE-13317 the watch orbit
| | |
|---|---|
| ✅ **design written** | [`DESIGN_Urban_Incident_Response` §22](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md) — INVENTORY, the premise correction, classDiagram + sequenceDiagram + module diagram, `build-state: READY-TO-BUILD`. 26/26 mermaid blocks parse |
| ⚠ **a premise measured FALSE** | IR-21's *"a thin behaviour over the EXISTING `AirFollower` orbit"* is **fixed-wing only** — `AirFollower.OrbitCenter` is written by `FixedWingModel` alone; a helicopter runs `RotorcraftModel`. ⭐ The intent survives on `AirAttackNodes.SearchCircle` (*the ONE search circle*, used by three drone behaviours) ⇒ still no new orbit code. 📄 [DECISIONS_Drone §8](DECISIONS_Drone.md) |
| ⏭ **next** | build `WatchOrbitBehavior` + params against §23.3, rails red-proved under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`, then the `ir-helicopters` scenario on `living-town` |
| ⚠ **inventory caveat** | grep + call-site reads only — the graph held a stale project and its query timed out; re-indexing. **Coverage is not graph-confirmed** |

## 2b. Row 2 — CE-13318 the air ambulance *(PART BUILT)*
| | |
|---|---|
| ✅ **the flying half, proved** | `ir-air-ambulance` **6/6**, red-proved (take the boarding order away ⇒ it never leaves the site). Out, lands AT the HLS, holds until the party is aboard, home, down on the ROOF |
| ⭐ **no new flying code** | the run is a ROUTE with a Pickup and an Unload hold; `AirHolds.ShouldRelease` is wired into every `FollowRoute` (`CgfNodes.cs:511`), so the release is the engine's own |
| ⭐ **`StretcherToVehicle`** | a new small library behaviour sequencing THREE existing nodes; 5 rails, resolver red-proved |
| ⛔ **blocked, filed** | the stretcher load: a carry behaviour ORDERED FROM A TRIGGER never picks the man up (the proven `CarryCasualty` fails the same way) — `CE-15035`, [NOTE to behaviors](NOTE_Drone_To_Behaviors_Trigger_Ordered_Carry.md) |

## 2c. The queue after the user's retargeting *(`2026-12-29`)*
🔒 User: *"there were several tutorial handoff given to drone who never did them can you retarget those to tutorial lane?"* ⇒ **batch 3, M3 and Queue B are WITHDRAWN** to the tutorial lane. ⭐ Drone's batches 1 and 2 and T55 were already walked, so what is LEFT is:
| next | |
|---|---|
| ⭐ **[the flight reds](HANDOFF_Coordinator_To_Drone_Smoke_Flight_Reds.md)** — D-1 GCAS, D-2 the take-off heading | ⏳ started: two hypotheses measured, **one refuted** — the simulated recovery DOES carry the real attitude (`FixedWingModel.BodyOf:393` passes `f.Transform.Rotation`), so "the prediction forgets it is inverted" is WRONG. ⚠ Next, needing the machine: run `ac-gcas-inverted` and watch whether the straight-recovery prediction legitimately clears the floor (if it does, the row's expectation is what is wrong, not GCAS) |
| ⭐ [acro → drone hatch release](HANDOFF_Acro_To_Drone_Hatch_Release.md) | not started |

### D-1 GCAS — SOLVED, one edit PENDING a run *(drone, `2026-12-29`, `d1cb5c9ec1`)*
⭐⭐ **The code is right; `ac-gcas-inverted`'s premise is wrong.** 📐 Measured through the predictor itself (rail `CE15036_AnInvertedDive_CostsAboutElevenHundredMetresToRecover`):
inverted, 60° nose-down at 400 m/s, the straight recovery bottoms out **~1085 m below where it began** ⇒ from the scenario's **3 000 m it clears the 150 m floor by 1 860 m**,
so GCAS must NOT fire and the Viper survives on the pilot's own pull. Only below **~1 235 m** does the recovery fail to clear.
⛔ **A hypothesis that measured FALSE** (do not re-derive): the prediction does not "forget it is inverted" — `FixedWingModel.BodyOf:393` passes the real
`f.Transform.Rotation` and `Steer3D.Step` models the roll-then-pull.

| ⏭ **THE PENDING EDIT** — exactly this, when the machine is free | |
|---|---|
| ① | `scenarios/demos/air/ac-gcas-inverted/scenario.json`: the Viper's `SimTransform.Position[2]` **`3094.9` → `1094.9`** (AGL 3 000 → 1 000, where the recovery bottoms out below the ground ⇒ GCAS must take the stick), and the header's *What* says why the height IS the test |
| ② | re-run `scripts/scenario-regression.sh ac-gcas-inverted` and **RE-CAPTURE its golden** (`"golden": {"every": 5}` — the height change invalidates it) |
| ⚠ | it was NOT committed on purpose: an unverified scenario with a stale golden would red the canary for every other lane. The rail above already carries the measurement, so nothing is lost |

## 3. Merges
⭐ All eight lanes merged. The behaviors/backend hold was a design conflict (two lanes adding different sections) — kept BOTH; ⚠ drone's own first resolution appended them at the file's end, making a duplicate `§20.1` and putting `§21.1` after `§21.3`: **fixed** (now 20.1 · 20.2 · 21.1 · 21.2 · 21.3).

<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — terrain → coordinator: CE-13432 S2 done; CE-13457 is not the IncidentBook (`2027-01-01` ~19:00)

## CE-13457 — `ir-bomb-macros` "four calls reach the HQ": caused by tutorial's `f68e067d4f` (CE-13436 wip)

| run | result |
|---|---|
| base `6d4c621157` (no S1) | ✅ 6 / 6 (calls at 45.7 s) |
| S1 alone `e4972f39ca` | ✅ 6 / 6 |
| coordinator `046768cd2b` (**no S1**) | ❌ 5 / 6 |
| terrain HEAD with HQ type reverted 8862 → 305 (CE-13449 ruled out) | ❌ 5 / 6 |
| `git bisect --first-parent` 6d4c621157..046768cd2b | first bad: `24b45c1f52` Merge origin/tutorial |
| `git bisect` ba73b4e376..81c3973e27 (tutorial side) | **first bad: `f68e067d4f` "CE-13436 (wip): a vehicle blown up by its own charge is gone, with everyone in it"** (`Charges.cs`: `RemoveVehicle` the pass after the burst); its parent `9702953491` passes |

**What the run shows** (scenario log): both macros' `Emergency call` triggers arm at 0.2 / 0.35 s and **never leave Armed** (at base they go `Armed → Waiting` at 20.8 s and 30.7 s); the `Fuse` trigger still fires and is Achieved at 20.4 s. The calls are never raised, so nothing reaches the HQ — upstream of the IncidentBook.
**Lean (not measured):** the car bomb's `@BombCar` is removed one pass after its burst; something the triggers evaluate (the `OnEntity` / `RaiseRequest "at": "@BombCar"` refs) fails once it is gone, and the bomber's trigger stops with it — possibly one swallowed exception stopping the whole trigger pass (the log shows none). Who owns it: **tutorial, CE-13436** (found-it rule: someone is on it ⇒ evidence here, not fixed by terrain). CE-13457 handed back OPEN with this measurement.

## CE-13432 S2 — done (`a0c96dd8ac`, pushed); CE-13451 done with it; CE-13452 done (`59ae065f08`)

- A call joins its OWN incident (`IncidentPictureOps.SlotFor`: nearest open slot within merge distance whose kind is compatible, else a free slot); each incident keeps its units (`IncidentPicture.Units`, 32 — 8 was too few in `lc-showcase-square`); a unit held by another open incident is not picked; majors' requests first; one small incident gets ONE police car (CE-13451).
- Gates: Fdp.Toolkits `IncidentPicture` 9 / 0 · SimHost (EmbarkNodes | SupportCommand | Incident | EmergencyRun | SquadManeuver) **726 / 0 after merging coordinator** · `CordonCloses` 6 / 0 · Editor `ScenarioChecks|Capabilit` 194 / 0 · rails under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` green · new scenario `ir-two-incidents` 13 / 13 · `ir-traffic-accident`, `s6-dog-attack`, `lc-showcase-patrol-notices` pass. Each new rail red-proved by a compiling mutation (list in the design §21.5a "As built S2").
- **Reds seen, older than S2** (red at `59ae065f08` = merge without S2 too), not terrain's rows:
  - `s6-street-fight` — "REALISM: a fist fight half kills nobody" (t 97 s).
  - `lc-showcase-square` — "no service vehicle is held up … (CE-13434)" (t 291 s) · "no two service vehicles run into each other" (t 120 s) · "no beacon or siren goes on and off" (t 67 s). `who-has.sh` finds no row for the last three phrases.
- **Known S2 limits** (S3 or a later row): a specific call after a plain Police / Casevac call about the same scene opens a second incident · the HQ's picture holds 4 pending requests and drops the oldest (D-6 "never dropped" not yet true with several incidents) · in `ir-two-incidents` the ambulance stops behind the police car at an inserted crash (also with that crash alone).

## Next (terrain)
S3 — closing an incident (Working → Closing → Closed, stand-holders home, slot reused after 60 s) + drone's T119 case; then the goldens re-captured once.

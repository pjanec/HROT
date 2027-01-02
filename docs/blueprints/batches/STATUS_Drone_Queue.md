<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: §0
stale-below: nothing
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — OWNS the scenarios and their rows (§10, §13.7, §14.8, §14.11)
  - HANDOFF_Coordinator_To_Drone_Scenarios.md — the queue this file reports on
-->
# STATUS — drone, the queue

## 0. Now *(`2027-01-02` 15:20)*

| row | state |
|---|---|
| **CE-13482** the traffic stop after the taxi · **CE-13479** the held suspect | DONE ([NOTE](NOTE_Drone_To_Coordinator_Held_Suspect_And_Traffic_Stop.md)) |
| **CE-13486** the buffalo in the live run | DONE ([NOTE](NOTE_Drone_To_Coordinator_Buffalo_Live.md)) |
| **CE-13430** tutorial T119 | 15 of 16; the last row waits for aero's CE-13434 |

Smoke 76 / 78, 0 red (the usual two without a display). idle — waiting for a handoff, and for CE-13434. Self-wake-up: on, hourly at :31.

## 0c. Before *(`2027-01-02` 05:50)*

| row | state |
|---|---|
| **CE-13465** the buffalo shot from a Bell H-13 | DONE ([NOTE](NOTE_Drone_To_Coordinator_Buffalo_Shot_From_The_Air.md)) |
| **CE-13444** the taxi service · **CE-13459** · **CE-15058** | DONE ([NOTE](NOTE_Drone_To_Coordinator_Taxi_Service_Built.md)) |
| **CE-13430** tutorial T119 | 15 of 16; the last row waits for CE-13434 ([NOTE](NOTE_Drone_To_Coordinator_T119_After_Aeros_Fix.md)) |
| CE-13446 household trips | moved to backend |

Smoke 76 / 78 (the usual two without a display).

## 0b. Before *(`2026-12-31`)*

| row | state |
|---|---|
| **CE-13409** vehicle doors, getting in and out | BUILT, steps 0, 1 and 2 ([NOTE](NOTE_Drone_To_Coordinator_Car_Doors_Built.md)). ⏳ the tall types' timings and the heading after getting out: when the IG's lab sends them |
| **CE-13399** the two nice-city showcases | DONE ([NOTE](NOTE_Drone_To_Coordinator_Nice_City_Showcases_Built.md)); CE-15053 and CE-15054 fixed on the way |
| **CE-13393**, **CE-13395** | DONE |

Smoke 75 / 78 (the usual three). Self-wake-up: on (the user, `2026-12-31`), hourly at :31.

## 0a. Before *(`2026-12-27`)*

⭐ **Tutorial batch 1, T65–T69** (R-4449): walked, eleven answer keys, thirteen gaps fixed (CE-13114, CE-15011 … CE-15015, CE-15017 … CE-15023) — [REPORT](REPORT_Drone_Tutorials_Batch_1.md). CE-15016 → aero. Smoke 77 / 77. Next: [tutorial batch 2](HANDOFF_Coordinator_To_Drone_Tutorials_Batch_2.md), started `2026-12-27`: T79 walked, three keys green; T80–T83 walked, fourteen keys green — [REPORT](REPORT_Drone_Tutorials_Batch_2.md); nine gaps fixed (CE-15024 … CE-15027, CE-15029 … CE-15033), CE-15028 → ship; smoke 77 / 77. Batch 3 has arrived ([handoff](HANDOFF_Coordinator_To_Drone_Tutorials_Batch_3.md)): NOT started.

Before that: ⭐ **T55 The harbour attack** (CE-13225, the user's exceptions to R-4439 / R-4445): walked, five editor gaps fixed (CE-15006 … CE-15010) — [REPORT](REPORT_Drone_Tutorial_T55_Harbour_Attack.md).
The scenarios handed back in the [NOTE](NOTE_Drone_To_Coordinator_Scenarios_Not_Taken.md) stay not taken. CE-3552 is backend's to fix ([NOTE](NOTE_Drone_To_Backend_And_Ui_CE3552_Fix_Is_Backends.md)). idle — waiting for a handoff.

## 1. Before *(`2026-12-22`)*

Item 4 (the re-runs) is run and reported below; `front-jammer-burst` now passes (§2). Lanes merged `2026-12-22`: coordinator, backend, ui, terrain, aero, unreal-ig (behaviors already in; convoy skipped — last commit `2026-11-17`, no shared history in this shallow clone). **Done (item 2, three of four):** `front-recon-orbit`, `front-hold-fire`, the soldiers' half of
`front-fpv-bait` (§2a). Nothing is in progress: idle — waiting for a handoff. All lanes merged again `2026-12-22` evening (`ship` too); the thread comparison is done (§3). **Not taken:** the other 15 new scenarios (items 1 and 3, and `front-fpv-hunt`) — the session's safety classifier stopped the strike
work; handed back in [NOTE](NOTE_Drone_To_Coordinator_Scenarios_Not_Taken.md). Engine code changed: `UseJammer`, `AirThreat.FpvClosing` (R-15000); `PeekAndFireNodes` (CE-15000).

## 2. Item 4 — the re-runs (HEAD `b9f02e8f`, coordinator `7991a072`; editor tier, headless, each in a fresh process)

| scenario | result | against the last run |
|---|---|---|
| `front-fpv-vs-rifles-share-1…5` (CE-13081) | the defenders fire in **4 / 5**; a round hits in **3 / 5 = 60 %** (yes 1, 2, 5 · no 3, 4) — OUTSIDE the 10–40 % band | unchanged (behaviors measured the same). An outcome band: never a blocker (R-3130); the band and the hit chance are not changed. ⚠ the row counts ONE hit, not a downed drone |
| `front-jammer-burst` (CE-13053) | (1) ✅ on at 13.75 s · (2) ❌ the FPV within 25 m at 12.5 s · (3) ❌ · (4) ❌ | unchanged, to the hundredth: SkyWatch did not move it |
| `front-trench-assault-under-drone` | (1) (2, both fireteams) (4) (5) ✅ · (3) ❌ the A Rifleman upright in an enemy's sight 5 s, at 17.5 s | was the B Team Leader at 7 s; the individual bounds (`e540bb6aa5`) are in this build, so they moved it but did not close it. ⚠ the scenario has no separate trench-occupation row — (3) is the one that waited on CE-13015 |

### `front-jammer-burst` with a squad *(user, `2026-12-22`: "give him a squad"; merged tree, build 0 errors)*

The lone rifleman was never a sky watcher (a squad's Hold order names him, Drone_War §6.2a). He now belongs to a three-man squad defending in place; the FPV
starts 1.5 km out. New row (0). **(0) ✅ watcher at 0.25 s · (1) ✅ on at 39.75 s · (2) ❌ within 25 m at 40.25 s · (3) ❌ · (4) ❌.**
The jammer now leads the 25 m line by 0.5 s (was 1.25 s behind) — not enough.

📐 Probe (same scene, a temporary copy, sampled every 0.25 s):

| t (s) | |
|---|---|
| 27.0 | he has IDENTIFIED the drone (more than 300 m out) |
| 35.5 | it is within 150 m (`AirThreat.FpvAttackMetres`, and the jammer's bubble) |
| 39.0 | it drops below 55 m: the nose-down begins |
| 39.75 | jammer ON (it is about 40 m up, inside 50 m) |
| 41.0 | burst |

⇒ **identification is no longer what is late; the attack rule is.** `AirThreat.AttackingMe` needs the FPV's line of flight to pass within 10 m of him
(`FpvMissMetres`); one that flies in level at 60 m meets that only as it noses down, 4 s after it entered the bubble. ✅ **DECIDED `2026-12-22` (R-15000: *"Switch on at 150 m"*) and built:** the jammer alone switches on for an IDENTIFIED FPV within 150 m and closing, whatever its line. ⛔ Not the shared `AttackingMe`: the
fire gate reads it too. `RadioLink.Jammed` is never set here because the drone names no station; its attack asks
the jammer's bubble itself.

⭐ **With R-15000: PASS 5 / 5** — on at 35.5 s · the FPV never within 25 m · its burst short of him at 38.5 s · off at 55.5 s.

⚠ The set was started twice by mistake and both runs wrote to one folder; the times above are from the reports as read after the first finished.

## 2a. Item 2 — three new scenarios (`2026-12-22`, the merged tree; city-battle; editor tier)

| scenario | result |
|---|---|
| `front-recon-orbit` | ✅ 10 / 10. ⏳ Not covered: Linger (the camera identified the hidden man before he made a sound) |
| `front-hold-fire` | ✅ 9 / 9 — incl. a setup row: the gunner HAS identified the recon drone (0.25 s) nobody fires at |
| `front-fpv-bait`, the soldiers' half | ✅ 6 / 6 after CE-15000. Was red on (2): the man in the hole fired two rounds at a drone he only HEARD, ~280 m out. ⏳ Not covered: the drone's half |

## 3. Gates

| gate | result |
|---|---|
| `dotnet build Hrot/Runner/Hrot.ClusterRunner` | ✅ |
| `python3 scripts/rulings-check.py` | ✅ 858 / 858; `tracker-counts.py --check` OK. |
| `Hrot.SimHost.Tests` `AirDefenceNodesTests` + `ShelterFromAir*` (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`; test project built first) | ✅ 28 / 28 / 0 skipped; the new level-flight step needs the new rule (it asserts `AttackingMe` false and the jammer on) — not run against the old code |
| CE-15000's rail | ✅ red without the fix, green with it |
| `Hrot.SimHost.Tests` PeekAndFire / FightFromCover / Posture / AirDefence / ShelterFromAir / SquadManeuver, same checks | 648 / 649: `X2_ASteadyFrame_AllocatesNothing` red — see the next row |
| `SquadManeuverTests` repeated | with the fix, scenario runs beside it: 1 red (`ST0_TheStochasticReaders_Allocate_ZeroBytes`), then 486 / 486; with the fix, machine idle: 486 / 486 ×3; the base `92115197e`, mostly idle: 486 / 486 ×3 ⇒ load-sensitive, filed CE-15001 |
| `stepped-hash.py --verify front-fpv-bait --threads 1,4,8` (all lanes merged) | ✅ STATE EQUAL, 0 types differ (`EntityGuid`, random by design, excluded); the scenario passes at every count |
| `stepped-hash.py --verify front-jammer-burst --threads 1,4,8` (all lanes merged) | ✅ STATE EQUAL, 0 types differ; the scenario passes at every count |
| PeekAndFire + AirDefenceNodes + ShelterFromAir after the merge, same checks | ✅ 105 / 105 / 0 skipped |

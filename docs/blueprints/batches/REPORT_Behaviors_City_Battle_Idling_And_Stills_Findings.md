<!--STATUS
state: LIVE
updated: 2026-12-11
current-answer: all
related-designs:
  - ../../designs/group-maneuvers/DESIGN_City_Battle_Showcase.md — §12a, the findings (rounds 1–3)
  - ../../designs/group-maneuvers/DESIGN_Defend_And_Attack_Position.md — D-2e as built (CE-2523, CE-2527)
  - ../../designs/air-attack/DESIGN_Air_Operations.md — B13 (CE-4867), G1 (CE-2530)
  - ../../designs/air-attack/DESIGN_Air_Combat.md — R-10028 (CE-3563)
  - ../../designs/group-maneuvers/DESIGN_Assault_Under_Fire.md — A-10b (CE-4869)
-->
# REPORT behaviors → coordinator: the city battle's idling + the stills findings

Answers [HANDOFF_Coordinator_To_Behaviors_City_Battle_Idling_And_Stills_Findings.md](HANDOFF_Coordinator_To_Behaviors_City_Battle_Idling_And_Stills_Findings.md).
Branch `behaviors`, `80fe664155` → `17078a20ae` (this session's part; rounds 1–2 of the city battle are in the commits before it).

## Items

| item | outcome | commit |
|---|---|---|
| CE-4866 city battle idling | §12a rounds 1–3. Round 3: **41 dead by 120 s** (was 0 in 600 s) — the FPVs dive now | `b9f85f6384`, `9e2db0b1a1` |
| ↳ CE-2526 (new) | a full sensor contact list never freed a slot — a drone that flew over a crowd was blind to every later target | `b9f85f6384` |
| ↳ CE-2524 | ⚠ still PART BUILT: a lull from 120 s to the 300 s assault; the battle-length dynamism rows stay CE-7017 / CE-7033 | — |
| CE-4868 pc-defend-house | ANSWERED: Red fires 57–72 rounds a run on `behaviors` (the still's 2 was a live run without the checks' steps); a row guards it | `549484bbef` |
| ↳ CE-2527 (new) | an unreachable move was re-sent every tick (the solver's unreachable answer carried no tile sequence) — ⚠ **cross-lane edit in backend's `PathfindingSolverSystem.cs`**, [NOTE](NOTE_Behaviors_To_Backend_Unreachable_Answer_Tile_Sequence.md) | `1def50ad44` |
| ↳ CE-2528 (new, OPEN, lean) | a defender under fire flips his posture every 0.25–1 s and his aim restarts — lean: read "threat hidden" over the peek cycle | — |
| CE-4867 Apache rockets long | FIXED: a point is led by the carrier's velocity | `6c4aef16a0` |
| CE-4869 Stinger gunner rifles a jet | FIXED (the drone rule counted a spent launcher; `EngageAircraft` never re-asked) | `17078a20ae` |
| ↳ CE-2530 (new) | an AA crew ended while still remembering the helicopter, and a re-sighting never woke it — exposed when CE-4869 changed `ua-air-defence`'s run | `17078a20ae` |
| ↳ CE-2529 (new, OPEN) | a Stinger launch is logged with the gunner's rifle numbers and costs him a rifle round | — |
| ↳ CE-2531 (new, OPEN) | `ac-attack-evades` red at base `80fe664155` | — |
| CE-4876 uf-alone-under-fire | ANSWERED: passes on `behaviors` (he rises at 20 s) — a run difference; golden re-captured for RT-3 | `568b81c2fc` |
| CE-3563 dogfight survivor climbs | FIXED: the hold after a kill is a level orbit; an altitude `never` row | `72688401cf` |
| CE-4870, CE-4871, CE-4872, CE-2341 | ⏳ not reached this session | — |
| ui NOTE CE-6514 (console records on the split) | ⏳ queued | — |

## Gates (rule 8)

| gate | `--no-build` | result |
|---|---|---|
| `Fdp.Toolkits.Tests` Perception + TerrainEqs | after a build of the test project | 309/309; parallel (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) Perception 240/240 |
| `Fdp.Toolkits.Tests` Navigation | yes | 493/493 |
| `Fdp.Toolkits.Tests` Motion | yes | 118/118; FixedWing parallel 18/18 |
| `Hrot.SimHost.Tests` TacticsTrees | yes | 98/98 plain and parallel |
| `Hrot.SimHost.Tests` AirAttack / DroneOperator / AirCombat | yes | 52/52; AirAttack parallel 45/45 |
| `Hrot.SimHost.Tests` AirDefence / ShelterFromAir / SquadShelter / CE2436 | yes | 46/46; parallel 26/26 |
| every new rail red-proved | — | CE2526, CE3563, CE2527 ×2, CE4867, CE4869, CE2530: mutant ⇒ red, restored (touched) ⇒ green |
| `scripts/scenario-regression.sh` | `NO_BUILD=1` | city-battle 6/6 (round 2); pc-defend-house, ua-air-attack, ac-sam-dodge, uf-alone-under-fire, ac-dogfight-2v2, ua-air-defence, ua-drone-shelter, ua-shootdown-eject pass; ac-sam-dodge-route (CE-8342) and ac-attack-evades (CE-2531) red at base too |
| baseline proof | worktree at `80fe664155` | ac-attack-evades red there; ua-air-defence green there (⇒ CE-2530) |
| targeted set (perception, squads, air: 93 scenarios) | `NO_BUILD=1`, `JOBS=2` | see the section below |
| `tracker-counts.py --check` | — | OK |

Ids allocated (behaviors block): **CE-2526 … CE-2531**.

## The targeted regression

📐 First half (47 of 93: `ac-*`, `bc-*`, `df-*`, `ia-*`, `of-*`, `pc-*` …) on HEAD: 31 pass, 16 red. **14 of the reds re-run on the
baseline worktree (`80fe664155`): 12 red there too (pre-existing)**: df-lone-soldier-reflex, ia-area-clear, ia-area-defend, ia-house-hunt,
of-platoon-flank-contact, of-squad-bounds-to-contact, of-squad-meets-fire-team, of-squad-outmatched, pc-ambush-bypass, pc-corridor-fight,
pc-urban-ambush, bc-house-defended (+ ac-attack-evades CE-2531, ac-sam-dodge-route CE-8342). bc-room-clear passed at base once — its known
1-in-4 (CE-2341). ⭐ **ac-dogfight-1v1 was MINE**: HEAD 0/3, base 2/2; A/B: eviction off ⇒ still red, CE-3563's orbit off ⇒ pass — the
orbit also caught the soft edge's mid-fight return. Fixed (the orbit only with no bandit): 1v1 and 2v2 pass.

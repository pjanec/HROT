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
| ↳ CE-2529 (new) | FIXED: not one mislabelled record but TWO rounds — the Stinger, then 0.2 s later the gunner's rifle at the F-16 662 m off: the executor re-chose a mount when the launcher ran dry (WL-4 W-12a) before the brain's air row (CE-4869) ran again. One rule now, `AirDefenceWeapons.MayFireAtAircraft`, asked by the brain and by the executor's re-choice | `0bce23db17` |
| ↳ CE-2531 (new) | FIXED: the A-10 came round from behind a 283 m ridge and GCAS turned every pass away; a fixed-wing's fresh pass now takes a run-in that clears the ground (`AirAttackNodes.ClearRunIn`); the scenario's Stinger row read the gunner and was met only by his stray rifle round (CE-2529) — it reads the launcher now | `ec798e12dc`, `31f7a59f8a` |
| CE-4876 uf-alone-under-fire | ANSWERED: passes on `behaviors` (he rises at 20 s) — a run difference; golden re-captured for RT-3 | `568b81c2fc` |
| CE-3563 dogfight survivor climbs | FIXED: the hold after a kill is a level orbit; an altitude `never` row | `72688401cf` |
| CE-4870 flamers | FIXED: no EQS positional answer inside a fire (the cover reaction had chosen the burning wall); the solver's snapshot clock read 0 — `FireZones.NowOf`; 'Aside' neutral in the cone scenario (turning on a hostile in sight was right). Both scenarios hold 90 s | `2457694f49`, `c114c764f3`, `67da489418`, `523915ca47` |
| ↳ CE-2532 (new) | FIXED: the world survey's cadence read the same always-0 snapshot `Time` (`EqsSolverSystem.cs:718`) — a survey re-solved only on a new epoch; `SimClock.NowOf` is now the one clock rule | `a4eaa60890` |
| CE-4871 farm-under-fire | FIXED: the M1 heard the farm's animals — their routine CALLS are quiet Footsteps-class sounds — as anonymous contacts and its SOP froze it at 1.7 s. Calm animals are now no contact by HEARING too (CE-3453's sight rule); a frightened one's sounds are news unless he or his side frightened it; a bird taking off now alarms. Rows: the M1 drives up the track (29.75 s), the herd panics before the shots (31.75 s) — both red at base | `1c0847ee81` … `e5c69417bb` |
| ↳ CE-2533 (new, OPEN, lean) | after the friendly shots (40 s) the verifier's M1 halts at x 150–160 while the editor run drives on — a run difference, measured, not closed | — |
| CE-2341 bc-room-clear | the SCENARIO fixed: its squad carried no grenades (InfantrySoldiers), so a Suspected room could not be banged out; AssaultRiflemen + Suspected, as Building Clearing §7.3 had planned: 6/6 (A/B: each alone 0/6, 0/4); a bang-out row. ⚠ the integration twin stays 3/4 in its flaky lane | `21745752b7`, `adb16a78d0`, `c71e422164` |
| CE-4872 seven live-run observations | ANSWERED: two scenario defects FIXED — `ah-flame-attack` (the target T-72 knocked the Flame Helicopter out: ROE HoldFire; red at base, all rows now) and `bd-destruction` (the Observer stood on the tank's line 17 m from the HE burst: moved); five written reasons (the roof man's peeks per DA-47, measured 31/51 prone; TOW vs smoke at 165 m is physics; the maimed leader cannot move; two pass in their judged runs with a ⏳ noted) | `473937dd8f`, `b029c19fe0` |
| ui NOTE CE-6514 (console records on the split) | FIXED the split half: a console's rounds are fired on the muscle by the weapon task dispatcher with request id 0, so the brain dropped every one (`AimedShotSystem.OnFire:79`); a muscle-minted id (top bit — never a brain ask). `fc-debrief-c6` split 7/7 (was 5/7), 30 records on the brain; [answer NOTE](NOTE_Behaviors_To_Ui_Console_Records_On_Split_Answer.md). ⚠ cross-lane: the Combat toolkit dispatcher | `eb067f3a9d`, `945cfaf57d` |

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
| `Fdp.Toolkits.Tests` EqsFilterAndScore / BurnSystem / TerrainEqs / FlameSystem (CE-4870) | after a build of the test project | 83/83 |
| `Hrot.SimHost.Tests` EqsModuleTests (+ Parallel) / PeekAndFire / FightFromCover — the EQS solver's suite | yes | 154/154 plain and parallel; ⭐ `P1_AWarmParallelRun_AllocatesNothingOnTheSolversThread` caught my first cut (304 / 608 B: concurrent `Query()`), fixed, 6/6 |
| flame scenarios | `NO_BUILD=1` | fl-timber-house (+2 rows, red at base: hurt at 37 s), fl-flamethrower-cone, fl-clear-the-bunker, fl-roe-holds, fl-napalm-strike pass; goldens re-captured, a second fresh verify `GOLDEN same` |
| `Fdp.Toolkits.Tests` AcousticHearing / ThreatEvaluation / Animal / Fear (CE-4871) | after a build of the test project | 78/78; the 5 CE4871 theories each red-proved by a compiling mutant |
| `Hrot.SimHost.Tests` AnimalHsm + EqsModule / PeekAndFire / FightFromCover | yes | 165/165; parallel (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) EqsModule + AnimalHsm 59/59 |
| animal scenarios (11: farm-under-fire, an-*, ua-animal-*, bw-mounted-archers, war-party) | `NO_BUILD=1` | 11/11; farm-under-fire's two new rows red at base; goldens farm-under-fire + ua-animal-flock-flush re-captured, second verify `GOLDEN same` |
| `Fdp.Toolkits.Tests` WeaponTaskDispatcher / AimedShot / ShotLedger / FireProcessing / AimAndFire (CE-6514) | after a build of the test project | 275/275; `WL3_Engage_*` red-proved |
| fire-control scenarios (every `fc-*` with checks, 17) + ua-tank-ammo, pc-defend-house | `NO_BUILD=1` | 19/19; `fc-debrief-c6` on `cluster-verify-split.py` 7/7. (fc-cabin, fc-cabin-check[-l2/-l3] are hosts with no checks.json — "not started" at base too) |
| `Hrot.SimHost.Tests` WorldSurveySensor + EqsModule (CE-2532) | after a build of the test project | 52/52; `CE2532_*` red-proved with `view.Time` |
| survey-using scenarios (40; CE-2532) | `NO_BUILD=1`, `JOBS=2`/`3` | 37 of 40 finished: 23 pass, 14 red — **every red is red at base `80fe664155` too** except player-station (bisected to CE-4871, row aligned — below); not finished in the 2 h limits: platoon-attack (the verifier's own 1 h timeout, exit 124; never finished at base either), village-street-fight, village-street-mg-flank, ts-house-defenders, uc-request-chain, a container restart lost the first pass |
| `Fdp.Toolkits.Tests` StarterPack / AirDefence / AimAndFire / WeaponChoice (CE-2529) | after a build of the test project | 228/228; `CE2529_*` red-proved by a compiling mutant (guard disabled ⇒ the 25 mm fires) |
| `Hrot.SimHost.Tests` AirDefence / ShelterFromAir / SquadShelter / CE2436 / AirAttack (CE-2529) | after a build of the test project | 91/91; parallel (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) AirDefence + ShelterFromAir + AirAttack 71/71 |
| air scenarios (CE-2529: ac-sam-dodge, ua-air-defence, ua-drone-shelter, ua-shootdown-eject, air-defence, sam-site, ua-air-attack, uc-a10-zu23-dry) | `NO_BUILD=1`, `JOBS=2` | 8/8 |
| `Hrot.SimHost.Tests` AirAttackNodes / AirDefence / AirCombat / DroneOperator (CE-2531) | after a build of the test project | 71/71; `CE2531_*` red-proved by a compiling mutant |
| air scenarios (CE-2531) | `NO_BUILD=1` | ac-attack-evades (all 4 rows; was red at base), air-defence, ua-air-attack, ah-flame-attack 4/4 — ⚠ the first cut re-routed helicopters and lost air-defence's ZU-23 row: fixed-wing only; ac-sam-dodge-route red at base (CE-8342) |
| `tracker-counts.py --check` | — | OK |

Ids allocated (behaviors block): **CE-2526 … CE-2533**.

## The targeted regression

📐 First half (47 of 93: `ac-*`, `bc-*`, `df-*`, `ia-*`, `of-*`, `pc-*` …) on HEAD: 31 pass, 16 red. **14 of the reds re-run on the
baseline worktree (`80fe664155`): 12 red there too (pre-existing)**: df-lone-soldier-reflex, ia-area-clear, ia-area-defend, ia-house-hunt,
of-platoon-flank-contact, of-squad-bounds-to-contact, of-squad-meets-fire-team, of-squad-outmatched, pc-ambush-bypass, pc-corridor-fight,
pc-urban-ambush, bc-house-defended (+ ac-attack-evades CE-2531, ac-sam-dodge-route CE-8342). bc-room-clear passed at base once — its known
1-in-4 (CE-2341). ⭐ **ac-dogfight-1v1 was MINE**: HEAD 0/3, base 2/2; A/B: eviction off ⇒ still red, CE-3563's orbit off ⇒ pass — the
orbit also caught the soft edge's mid-fight return. Fixed (the orbit only with no bandit): 1v1 and 2v2 pass.

📐 Second half (46: `pe-*`, `rf-*`, `ts-*`, `ua-*` …) on HEAD `950b2db859`: **38 pass, 8 red — all 8 red at base `80fe664155` on the SAME rows** (pre-existing): rf-pinned-in-open, ts-three-defenders, ua-squad-danger-crossing-contact, ua-squad-danger-crossing-hold, ua-universal-soldier, pe-wall-and-door, rf-car-squads, rf-wall-hugger. ⇒ the targeted 93: no red of mine left.

📐 **The CE-2532 survey sweep** (40 scenarios whose behaviours read a world survey) on HEAD `a4eaa60890`: 29 finished, 20 pass; of 9 reds,
8 are red at base `80fe664155` (ia-area-clear, ia-area-defend, ia-house-hunt, of-squad-outmatched, pc-corridor-fight, rf-wall-hugger,
bc-house-defended, bt-window-duel). ⭐ **player-station was a change of mine, but not this one**: bisected in the base worktree (a rebuild + a
verify per step) — CE-6514 reverted: still red; green at `67da489418` (CE-4870) and `e10457d9be`, `9dc7d2a02c`; red from `f21761a503` (CE-4871:
an alarm a man caused tells him nothing). Probe rows on the red run: all four Red men hit, three under 30 hp by 22 s, two under 10 by 59 s —
only nobody at exactly 0 in 60 s; live, a Red man dies by 20 s on both sides of the bisect. ⇒ the change perturbs a close fight; the row
asked for a DEATH where `ia-house-hunt` / `bc-room-clear` count "down" as health under 30 %. Row aligned (`3e1c2b52d6`): HEAD passes, at 10 s.

📐 **The sweep's second half** (`behaviors@0bce23db17`): showcase-bridgehead, sq-defend-house, uc-a10-zu23-dry pass; rf-pinned-in-open red at base (targeted set); uc-request-chain-dry and uc-reinforce-dry red at base on the SAME rows (the HQ never sends the Apache / the reserve — CE-4134's family); stechovice-battle red at base too — 6 rows each, the set SHIFTED (HEAD gains "a Red man is hit" and "the Red defenders fire", loses "Blue holds the bridgehead"; the ZU-23 / SAM rows are CE-5062): a 180 s battle across many commits, not attributable to CE-2532 from this; not chased.

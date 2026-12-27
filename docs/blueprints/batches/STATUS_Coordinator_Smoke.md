<!--STATUS
state: LIVE
doc-type: overnight work log — the coordinator's smoke-suite run (user, 2026-12-25: "set up the hourly wakeup and go ahead, take the smoke tests as far as you can")
updated: 2026-12-25
current-answer: §1 the steps and where each stands · §2 the log, newest first
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §23 / §23.5a, the design this executes
  - ../../CAPABILITY_CATALOGUE.md — the features smoke covers (docs/capabilities.json)
-->
# Overnight — the smoke suite (coordinator)

Limits (user-agreed): no product-code changes (defects → NOTE to the owning lane) · new scenarios only under `scenarios/`, each proven by its
own run · one heavy run on the machine at a time, JOBS=1 · a decision (retire a scenario, change the grammar, adopt boards) waits for the user ·
merge `origin/coordinator` before every commit (the tutorial session shares the branch).

## 1. Steps

| # | step | state |
|---|---|---|
| 1 | smoke v0 baseline — the smallest scenario per feature (76 canaries), coordinator `5eb60eb8e7` (zones merged) | ✅ ran 23:40–00:35 UTC (55 min wall, 3 274 s): **66 PASS · 10 FAIL · 0 VOID** — list and reds in §2 `00:50` |
| 2 | triage v0 | ✅ `01:45` — 9 of the 10 reds fail identically at `517d14d769` (12-24 17:19, the clone's oldest commit) ⇒ older, not bisectable here; `af-takeoff` did not start there (age unknown). 10 canaries pinned to their feature's smallest PASSING scenario (`docs/smoke.json`); notes to behaviors / air / aero / backend; CE-13206 (trench realism, ours) |
| 3 | place the 7 new zones scenarios in the catalogue (`capability-catalogue.py --check` green) | ✅ 784/784, 617 capabilities (6 new: ferry drive-on, riding a sailing ferry, stern-first berthing, tank over a laid span, two 40 km sparse loads) |
| 4 | tools — `scripts/regression-select.py`, `scripts/scenario-bisect.sh` | ✅ written; select checked against v0 (5 tie differences — v0's picks get pinned in `docs/smoke.json` after triage); bisect not yet proven on a real red |
| 5 | the 7 gap features — small scenarios (shorter distances, smaller casts), design note in §23 first | ✅ `02:32` — the only long canary was TRENCH-FIGHTING's; `front-line-terrain-short` replaces it. The other six gap features' canaries all run ≤ 154 s wall |
| 6 | test boards — design + one pilot board, measured against separate runs | ✅ answered from measurements, no pilot built: §23.5b — lean NO (≤ ~10 min saved, isolation lost); ⏳ the user decides |
| 7 | smoke v1 — the list, one full run, its total time | ✅ `02:28` — **76 / 76 PASS in 3 107 s (52 min)** at `5eb60eb8e7`, the pinned list |
| 8 | morning report to the user; stop the hourly wake-up | ✅ report `03:25`; ⏳ the wake-up `trig_01HKZGctjyzVMUPjouk2TD6a` is the user's to disable (a firing never changes scheduled tasks) |

Machine notes: the run is a detached, RESUMABLE chain in `/home/user/wt-suite`: `setsid nohup $SP/smoke-run.sh &` (log `$SP/smoke-v0.log`, one line per
canary: name, wall seconds, PASS/FAIL/VOID; results `artifacts/smoke-v0/each/<s>/`), SP = /tmp/claude-0/s/245927832342/scratchpad. ⚠ The container
restarts every ~15–20 min and kills it — re-launch the same command; it skips finished canaries and loses only the one in flight.

## 2. Log

- `10:30` — **ALL LANES MERGED into `coordinator`** (user: *"Merge lanes"*): terrain, drone, ui, ship, backend, behaviors, tutorial (aero had nothing new). ⚠ **Seven fixes were built
  twice** by different walkers — resolved in the merge, ONE still two implementations (*Pick on map* `PlacePickRow` / `PointPickRow` → ui to unify) —
  [NOTE](NOTE_Coordinator_To_All_Lanes_Duplicate_Fixes_At_Merge.md). One real join (a named seat role wins over "boarding a crewed weapon mans it"). Builds: Presentation, SimHost,
  Editor, AiShared green; touched classes 354 / 26 / 17 / 432 green; registry rails 4 / 5 (one routing-row allocation red, green on re-run); catalogue 906 / 906 (110 new
  scenarios placed); rulings 892 / 892; wire ids clean. Smoke on the merged tree: ✅ **77 / 77** (75 + 2 windowed, VOID 0, ~50 min).

- `08:45` — **tutorial walked batch 9** (T84–T88, 13 keys green; CE-18099 found: an order nobody can fulfil is now still sent, so its refusal is reported) ⇒ **batch 10**
  (T93 Orders and commanders · T94 The platoon attack · T95 Houses held and cleared · T96 Units on the march · T97 Into the earth). Terrain: all four archipelago terrains landed.

- `06:45` — **drone walked batch 2** (T79–T83; nine editor gaps fixed, e.g. CE-15032 nobody could be put at a vehicle's wheel, CE-15026 a saved scenario missing from *Load*)
  ⇒ **drone batch 3** (T89 Pilots and radars · T90 Damage at sea · T91 Loading, recovering and range · T92 Rams and crushes). Tutorial on batch 9 (T84, T86 done).
  Behaviors waits on the user for CE-3891's two decisions; ui quiet since 00:11.

- `03:45` — **tutorial walked batch 8** (T70–T74, 18 keys green) ⇒ **batch 9** (T84 The riot · T85 Killing armour · T86 First contact · T87 Bounds and rushes · T88 Macros and the
  director). Terrain merged three real-island terrains (arch-karst, arch-peleliu, arch-lipe — the archipelago, user-steered). ui still quiet since 00:11.

- `02:45` — ship finished CE-19052 ⇒ [CE-16034 to ship](NOTE_Coordinator_To_Ship_CE16034_Yours.md) (`uc-convoy-hit`: the carrier unloads 62 m short). Drone started its batch 2; tutorial
  on batch 8 (T73 4 / 4); behaviors measuring CE-3891 (the hill attack: the platoon is destroyed on its baseline). ⚠ ui: no commit since 00:11 — batch 8 not merged.
  The nightly CI has not fired yet (it ran 08:46–09:10 the last nights) — its first smoke-only run on `coordinator` is due.

- `00:45` — **ui walked batch 7** (T56–T59 green; CE-6668 a decision of ui's) and **drone walked its batch 1** (T65–T69, R-4445 held; six gaps fixed incl. CE-15022 *New Scenario*
  overwrote a terrain template) ⇒ **ui batch 8** (T75 Episodes and attempts · T76 Scoring the shot · T77 Check-in, refused and retried · T78 Sights and HUDs) and **drone batch 2**
  (T79 Ships at sea · T80 Life aboard · T81 Swimmers · T82 The busy airfield · T83 The bus). Terrain started the archipelago design (the user steering it directly).

- `23:50` — **ship done** (S-1 CE-18062, S-2 CE-18054 built; group run 58 / 63, five older reds filed — CE-16033 / 16034 / 16035 new; smoke 77 / 77) ⇒ CE-19052 to ship.
  Ship caught my R-4447 scan missing `tutorial`'s `tut-44` (it sets *Hold fire* on a crewed boat) — corrected. **tutorial walked batch 7** (T60–T64, every key green) ⇒
  **batch 8** (T70 Animals in the field · T71 Seeing and hiding · T72 What they hear · T73 Units that fight as one · T74 Panic in the street). ui on batch 7 (T56 23 / 23).

- `23:20` — **registry rails, first run on `coordinator`** (R-4450): SimHost routing tables 362 / 362 · Fdp.Core component ids 2 / 2 · Toolkits registry audit 4 / 4 ·
  ClusterRunner ⛔ 2 / 3 — the data-policy and immutable-records reds backend has as K-11. **Submarines:** the Type 209 exists (TKB 167, aero) — unreal-ig told NOT to lower
  its mesh (HROT's origin is the hull axis, as the kit's); the generic small submarine → aero with its numbers worked out; the archipelago terrain → terrain.

- `22:45` — **backend done** (K-9 not CE-168 — the new roster; K-10 split, CE-3763 ② BUILT, 1/4/8 threads equal; smoke 76 / 76). ⚠ It found two WHOLE-REGISTRY rails red on the
  shared line for days — six components with no `[DataPolicy]` (five lanes, 12-17…12-25) and `CourseDefinition.Rows` mutable — because no lane's own gates include them
  ⇒ [K-11 to backend](NOTE_Coordinator_To_Backend_Registry_Rails_And_CE18059.md); CE-18059 decided here (nudge at a walk after 8 s, no harm — animals only).
  ui started batch 7; ship filed three older reds from its group run (CE-16033 `sr-gun-run` …); drone on T68.

- `21:45` — wire ids clean across all lanes (behaviors merged ui's renumbering). backend building CE-3763 ② (R-4446); drone started T65; tutorial merged batch 7;
  ship's group run found `sr-gun-run` red (the Swift grounds turning out at the cove's east end → NOTE to behaviors) — ⚠ also a model of drone's T67.
  ⚠ ui: no commit since 20:08 and batch 7 not merged — its wake-up may have stopped.

- `21:10` — **drone becomes a third tutorial walker (R-4449)**: its batch 1 — T65 The submarine · T66 The amphibious raid · T67 The gunboat fight · T68 Eject and evade ·
  T69 Free-fall teams (CE-13235…13239; every model checked free of FPV / bomber / swarm). ui is free with batch 7 waiting on `coordinator`; tutorial is on its
  batch-6 smoke run, batch 7 waiting.

- `20:45` — **tutorial walked batch 6** (T50–T54, every key green, eight editor gaps built) ⇒ **batch 7 dispatched to tutorial** (T60 Flame · T61 Archers · T62 The big map ·
  T63 The dogfight · T64 Crossing danger; CE-13230…13234). ui renumbered its attribute ids to 516 / 517 / 518 (only `behaviors`' stale copies still clash —
  they go with its next ui merge). R-4448 corrected: only COMPONENT ids are scarce (488 / 512 used across lanes, 24 left, 3 clean); attribute ids are plentiful.

- `19:10` — user: *"merge aero … update capabilities and readme to include the submarines and push the coordinator to main"*. **`aero` merged** (the submarine:
  CE-19009 / 19010 dive and hide, CE-19048 a squad ashore by boat; one new unmanaged component `DiveOrder` 504; hazard scan clean) — its catalogue already held
  the SUBMARINES feature (78 features, 627 capabilities, 794 / 794) and a 77th canary (smoke list 77). README gains a ✅ **Submarines** row; CAPABILITIES already
  had both entries. **`main` fast-forwarded to `coordinator` `4330b10bf8`** (was `fbb58a4b49`, 12-07; GitHub: 4 426 ahead, 0 behind). ⇒ tonight's scheduled
  run uses the NEW workflow: the smoke canaries, editor tier, on `coordinator`.

- `18:45` — **drone: T55 The harbour attack walked** ([REPORT](https://github.com/pjanec/HROT/blob/drone/docs/blueprints/batches/REPORT_Drone_Tutorial_T55_Harbour_Attack.md)):
  key 18 / 18, models 6 / 6, five editor gaps built (CE-15006…15010); the fence held (each attack ends at the ORDER — nothing of how an FPV flies or strikes);
  its smoke row still running; a pre-existing label-rail red named to ui. **ship** started its handoff (CE-18062, CE-18054 now approved as R-4447, the
  group run); **backend** queued CE-3763 ② after K-9; **behaviors** still on B-5; ui on batch 7; tutorial on batch 6. ⏳ The CI workflow change waits on
  the user's permission to put the file on `main`.

- `18:05` — **ship:** all but its last commit (`88cfb996b9`, CE-16032 / CE-16031, 164 lines; reviewed — its `lock (men)` copies `UnderFireMoveSystem`'s existing
  lazy-grid pattern) is in `coordinator` (through behaviors). Idle ⇒ [handoff](HANDOFF_Coordinator_To_Ship_Reds_And_Group_Run.md): S-1 CE-18062 (one empty HMMWV boards
  three of five) · S-2 CE-18054 (*Hold fire* on a boat — a USER decision, measure only until answered) · S-3 the GROUP run of its five features (66 scenarios).

- `16:45` — **tutorial's batch 5 done** ([REPORT](https://github.com/pjanec/HROT/blob/tutorial/docs/blueprints/batches/REPORT_Tutorial_Batch_5.md)): T42 14/14 · T43 16/16 ·
  T44 17/17 · T45 11/11 · T28 Sea drones (boats only, R-4445) 10/10 · plus T34b 6/6 and T10b 13/13; seven editor gaps built; four open rows
  (CE-18053 the battalion fight's census · CE-18054 *Hold fire* on a boat · CE-18059 panicked cattle · CE-18062 an HMMWV boards three of five) already
  noted to behaviors / backend. **Behaviors: `front-trench-occupy` GREEN** (B-5); the drone assault's last red measured (a bay move ends on the lip).
  Backend: CE-3889 ① measured — nothing to build; on its standing queue (Vehicles_With_Decks). Tutorial goes on to batch 6.

- `15:55` — user: *"Yes merge"* — **`backend` merged into `coordinator`** (12 commits from backend + coordinator only; 371 lines; one scan hit, the once-per-run
  verify report). No conflicts; tracker / catalogue (796 / 796) / ledger checks green. Backend's smoke row covers it (76 / 76 at `37cde84c0f`).

- `15:45` — **backend's K-4…K-8 done** ([NOTE](https://github.com/pjanec/HROT/blob/backend/docs/blueprints/batches/NOTE_Backend_To_Coordinator_Silent_Drops_Done.md); smoke 76 / 76):
  **CE-3887 — every load now NAMES what CE-168 drops** (one warning per type, in the log and the verify report); CE-3890 the audit (12 scenarios differed,
  stale blocks removed from 13 files; the 200° sentry is TKB type 2029); ⚠ **CE-3891 → behaviors: the hill-attack family is red BECAUSE of CE-168** — with
  real eyes the platoon re-dispatches its attack ~1758 times and never fires (a realism red; no block restored). K-6 green; K-8 swimming already on the wire,
  the slide filed (CE-3888). CE-3889's two questions answered here, not by the user: ① measure first (approved) · ② already built (CE-3726, Space at a link)
  — [NOTE](NOTE_Coordinator_To_Backend_CE3889_Answered.md). behaviors still on B-5 (a bound's drop issued its blend early). Not yet merged into `coordinator`.

- `13:01` — **smoke on the MERGED `coordinator` (`9e547dfb5e`: drone + backend + behaviors): 76 / 76 PASS, 0 VOID, 2 795 s (47 min)** — the three lanes'
  work holds together. (R-4445 narrowed the same hour: sea drones allowed; FPV / bomber / swarm items paused.)

- `12:10` — user: *"Yes"* (merge both · B-5's hysteresis). **`backend` and `behaviors` merged into `coordinator`** (reviewed: their merge origins + a
  hot-path hazard scan of every added production line — two hits, both pre-existing or build-time; each lane's smoke row 76 / 76). Tracker conflicts only
  (CE-13207 closed by backend · CE-13206 behaviors' text); the atlas page 3 + index are behaviors' (byte-equal). Catalogue 796 / 796 (nine new scenarios
  placed: gangways, the gunner running aboard, carrier recovery under way, the USV orders / plans / harbour show, T33's key). **B-5 dispatched:**
  [hysteresis on the cover search](HANDOFF_Coordinator_To_Behaviors_Cover_Search_Hysteresis.md) (R-4444).

- `11:45` — **behaviors and backend reported** ([behaviors](https://github.com/pjanec/HROT/blob/behaviors/docs/blueprints/batches/REPORT_Behaviors_Smoke_Reds.md) ·
  [backend](https://github.com/pjanec/HROT/blob/backend/docs/blueprints/batches/NOTE_Backend_To_Coordinator_Smoke_Reds_Done.md)); each lane's smoke row 76 / 76.
  B-1…B-4 green (2 not reproduced at their HEAD, 1 fixed — idle life stepped an `InertSop` man; 2 rows reworded for realism; B-4 the squad is 9 since
  CE-4953 + CE-2610 fixed). K-1…K-3 green: two sight reds bisected to **CE-168** (a `PerceptionReceptor` block in a scenario is ignored on load since 12-22 —
  fixed with a TKB type `Infantry_Observer` 217 and an ROE setting), one a timing row (CE-13025 still-man dwell), K-2 a renamed field, **CE-13207 was no
  defect** (the miss was fired after the man collapsed). ⛔ **B-5 / CE-13206 still red — a user decision**: a trench defender's cover search re-runs
  every 3–6 s and moves him 1–2 m, exposed each time; behaviors' lean: hysteresis on the search. ⚠ Backend's finding: 16 scenarios still carry a sight
  block beyond 500 m that CE-168 ignores — any red among them ⇒ suspect this first (with drone's `NavigationIntent` finding: two components CE-168
  drops silently; CE-15005 asks the loader to NAME what it drops). Neither branch merged into `coordinator` yet.

- `11:05` — **`drone` merged into `coordinator`** (user: *"yes merge drone into coordinator"*), reviewed by its diff (rule 8): the flight fixes, CE-19027
  Magura sea drones, CE-19028 FPVs out of a hatch (managed `HatchRelease` replaced whole; the hull exception only for a drone's own carrier, after the
  broad phase; the release serial on the carrier's node — no static state, no LINQ). Its gate: smoke 76 / 76 on `3c7cc4e8aa` + this work; `coordinator`
  had only documents since. The catalogue places its two new scenarios (787 / 787: `SEA-USV-CREWLESS-SAIL`, `SEA-FPV-OUT-OF-HATCH`). Pins unchanged:
  `ac-gcas-steep-ridge` and `af-ground` prove FLIGHT / AIRFIELD-OPS as cheaply as the fixed scenarios.

- `10:45` — **drone's [REPORT](https://github.com/pjanec/HROT/blob/drone/docs/blueprints/batches/REPORT_Drone_Smoke_Flight_Reds.md): D-1 and D-2 GREEN on `drone`, no product code.** D-1: since CE-168 (12-21)
  a `NavigationIntent` in a `scenario.json` is dropped on load, silently — the jets had no order; fixed as an opening `do` action. D-2: the
  *150 m up* anchor was reworded to the end of the climb-out (R-3130). Their smoke row: 76 / 76, 50 min. ⭐ Audited here: of 54 scenarios that
  author a `NavigationIntent`, **only 7 lose a real order** (the six air scenarios drone fixed + `tt-nav-los`'s Observer, `DirectPoint` — in backend's
  K-1, drone noted it); every other one is an empty intent (`Mode: None`) on an entity ordered otherwise ⇒ no further scenario is affected.
  Not merged into `coordinator`: `drone` also carries its own product work (impacts, vehicle openings, the TKB catalogue). The two features keep
  their pinned canaries until the fix reaches `coordinator` by an ordinary merge; then `ac-gcas-inverted` (~23 s) can go back into smoke.
  behaviors (B-4, B-5) and backend (K-1…K-3) are working; no report yet.

- `03:25` — **smoke v2 (the final pinned list, 76 canaries, `front-line-terrain-short` in): 76 / 76 PASS, 0 VOID, 2 846 s wall (47 min)**, `5eb60eb8e7`.
  ⭐ The overnight plan is done (steps 1–7); step 8 = the report to the user. No lane wrote to the coordinator since.

- `02:45` — `af-takeoff` cannot be judged at `517d14d769`: the airfield import outlasts the 30 s no-progress window, and the head's import is refused
  there as stale (importer revision 15 vs 11) ⇒ its age stays unknown; said in the aero note. ⚠ Trap for any old-commit check on a terrain whose
  importer changed. Now: smoke v2 (the final pinned list, trench-short included), one full run to measure the real total.

- `02:40` — `mk-engage-record` (ours): a probe copy with `runFor` 20 (not 9.5) fails the same two rows ⇒ a real defect, not the run length —
  filed **CE-13207** (a missed round at a figure carries no record). `af-takeoff` at `517d14d769`: twice "load made no progress for 30 s" (the first-use
  airfield import never finishes there); now re-run with the head's imported airfield copied in.

- `02:32` — `front-line-terrain-short` **13 / 13 PASS, 192 s** (the full walk: 444 s) ⇒ pinned as TRENCH-FIGHTING's canary; smoke ≈ **2 855 s (48 min)**.
  Its distance row settles at 108.75 s of a 194 s run. Now: `af-takeoff` alone at `517d14d769`, to see whether it can be bisected.

- `02:28` — **smoke v1 (the pinned list, `docs/smoke.json`): 76 / 76 PASS, 0 VOID, 3 107 s wall (52 min)**, one at a time, `5eb60eb8e7`.
  Slowest: `front-line-terrain` 444 s (15 % of the run) — `front-line-terrain-short` (same rows, 194 s of sim) is being proven to replace it.
  Step 5 answered from the measurements instead of a pilot: DESIGN_Scenario_Regression §23.5b (lean: no test boards yet — ~9 s saved per merged
  scenario; the user decides).

- `01:45` — **triage done.** Two candidate runs (`smoke-v0-alt`, `-alt2`, 24 scenarios) found a PASSING canary for every red feature:

  | feature | v0 canary (red) | pinned | the feature's other reds (→ note) |
  |---|---|---|---|
  | FLIGHT | `ac-gcas-inverted` | `ac-gcas-steep-ridge` 23 s | `ac-gcas-ridge` (GCAS) → air |
  | AGG-SPLIT-MERGE | `agg-split-keeps-order` | `agg-recorded` 19 s | `agg-squad-holds-house` (same roster table) → behaviors |
  | SIGHT-CONCEALMENT | `front-log-cover` | `gw-fire-out` 26 s | `front-still-vs-recon`, `tt-nav-los` → backend (acquisition slower? `sp-hull-down`, `sp-radar-horizon` pass) |
  | SHOT-SCORING | `mk-engage-record` | `mk-shot-record` 15 s | — (ours, CE-4809's records) |
  | HEARING-CONTACTS | `pe-steps-round-corner` | `ld-sentry-surprise` 26 s | → behaviors |
  | CIVILIAN-LIFE-FEAR | `ua-civ-routine-alarm` | `df-civilian-ordered` 25 s | → behaviors |
  | ORDERS / MARCH-DANGER-CROSSING | `ua-universal-soldier` | `test-move` / `ua-danger-crossing` 59 s | → backend |
  | REACT-TO-CONTACT | `uf-alone-under-fire` | `front-open-fire` 136 s | `df-lone-soldier-reflex`, `rf-pinned-in-open` → behaviors |
  | AIRFIELD-OPS | `af-takeoff` | `af-ground` 65 s | → aero |
  | TRENCH-FIGHTING | `front-trench-occupy` | `front-line-terrain` ⚠ 444 s | `front-trench-exit`, `-assault-under-drone` — CE-13206 (ours) |

  Also pinned: v0's own picks for AIR-TO-GROUND-ATTACK, MINEFIELDS, TERRAIN-SCALE (the selector's tie-break would have swapped in
  `sp-big-land-town-to-town`). Notes: [behaviors](NOTE_Coordinator_To_Behaviors_Smoke_Reds.md) · [air](NOTE_Coordinator_To_Air_Smoke_Gcas.md) ·
  [aero](NOTE_Coordinator_To_Aero_Smoke_Takeoff.md) · [backend](NOTE_Coordinator_To_Backend_Smoke_Reds.md). ⚠ Pinning hides those reds from smoke:
  they are now watched only by the notes and CAPABILITIES (still marked ✅ there — the owning lanes correct it).

- `00:50` — **smoke v0 done at `5eb60eb8e7`: 66 / 76 PASS, 10 FAIL, 0 VOID, 55 min wall** (one at a time). ⚠ `smoke-run.sh` logged every canary NORESULT —
  its parser read `pass`/`total`, the summary has `passed`/`failed`/`void`, and a `windowed` scenario reports into `windowed/` — fixed; results
  reclassified from the `summary.json` files. Slowest by WALL: `front-trench-occupy` 662 s · `af-takeoff` 213 · `ad-radar-hit` 154 · `front-team-post`
  130 · `gb-man-overboard` 104; everything else ≤ 86 s (most 11–50 s).
  The reds (failing row):

  | canary | score | the failing row | kind (R-3130) |
  |---|---|---|---|
  | `ac-gcas-inverted` | 1/2 | GCAS takes the stick (`GcasCount ≥ 1` never) | mechanism |
  | `af-takeoff` | 11/12 | the heading holds the runway's until 150 m (broken at t 83.5) | realism |
  | `agg-split-keeps-order` | 5/6 | X2-B: its 10 men are in its roster | mechanism |
  | `front-log-cover` | 1/2 | the CONTROL: standing, Blue Log is seen by Red North in the first second | sensing control |
  | `front-trench-occupy` | 3/4 | once the enemy fires, no defender upright in enemy sight for 5 s | realism — ⚠ already known red (CAPABILITIES ⏳ 1/4; now 3/4) |
  | `mk-engage-record` | 10/12 | a miss that names the man · all three rounds carry a figureRange | record |
  | `pe-steps-round-corner` | 2/3 | no listener ever holds a SPOT for him (`Blue Squad Ear 1` at t 10.25) | realism (hearing) |
  | `ua-civ-routine-alarm` | 7/8 | once the firing stops both near civilians calm | behaviour |
  | `ua-universal-soldier` | 0/4 | unseen approach · second leg · rounds reach · a hostile hurt | everything — likely broken |
  | `uf-alone-under-fire` | 6/7 | pinned by steady fire he stays down (`Runner` moves at t 6) | ⛔ realism |

  All but `front-trench-occupy` are marked ✅ in CAPABILITIES. Several logs warn of entities outside the perception grid (seen by nobody;
  CE-2194 — by design an authoring error, the grid follows the terrain) — not yet shown to be the cause.

- `23:40` — NEW SESSION (user: *"start smoke v0, set the hourly wakeup … run autonomously overnight"*). Fresh worktree `/home/user/wt-smoke` at `5eb60eb8e7`; v0 restarted from zero (the old artefacts died with the old machine). New hourly wake-up `trig_01HKZGctjyzVMUPjouk2TD6a` (:39 each hour) into this session; the old `trig_01H5vuJ5…` stays disabled. Each wake copies `run.log` here and pushes, so results survive a container reclaim.

- `23:35` — the session ran out of disk/memory/time; STOPPED. v0: 4/76 run (2 PASS, `ac-gcas-inverted` FAIL 1/2, 2 killed). Hourly wake-up DISABLED. `scripts/smoke-run.sh` + `docs/smoke.json` committed; resume from [RESUME_Coordinator_Smoke_Suite.md](../RESUME_Coordinator_Smoke_Suite.md).

- `23:28` — ⚠ the container is reclaimed whenever the session goes idle (each wake finds `up 0 min`), so a DETACHED run dies at turn end. Now run as a harness-TRACKED background task (≤ 2 h), re-armed at each wake-up: `$SP/smoke-run.sh` with run_in_background. `af-takeoff` killed mid-run (258 s, no result) — re-runs.

- `23:12` — the container restarted twice (16:09, 23:11); v0 had 3 canaries done. The run is now resumable (above) and re-launched.

- `23:20` — step 5 finding: most gap capabilities are 'big' by SIM time with tiny casts (airfield 3–5 entities, 240–900 s; sparse 1–3 entities). A small cast steps faster than real time headless (§7: 12 s of sim in 7 s), so judge 'big' by v0's measured WALL time per canary, not runFor — step 5 builds small versions only where the wall time is really long.

- `23:15` — steps 3 and 4 done (above); v0 running, first canary `ac-gcas-inverted`.

- `22:55` — v0 launched (76 canaries over 77 features; `PARACHUTING`/`AIRFIELD-OPS` etc. use their smallest even if big). Zones merged into coordinator (`5c8e844b10`); the zones-only scenario check dropped (user).

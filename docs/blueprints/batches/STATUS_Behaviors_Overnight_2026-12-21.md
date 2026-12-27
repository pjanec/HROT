<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: the queue table; the blockers and decisions below it
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §13 drones indoors (CE-13078…13081), §4–§7 the drone behaviours
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — the trench (CE-13015 row 3)
-->
# STATUS — behaviors, overnight `2026-12-21`

🔒 User, `2026-12-21`: *"merge lanes. enable usual hourly wake up for checking the notes and handoffs from other lanes. work autonomously
overnight, go over these items one by one, do not stop, if you get stuck or need decision, record it and go to another item. other lanes might
provide their own fixes and features which unlocks what you need."*

## The queue

| # | item | state |
|---|---|---|
| 1 | CE-13078 — a drone clears a house (`RoomOrder` flyer + `DroneClearBuilding`) | ✅ built — rails 600/600 (squad, drone, air attack; parallel checks), survey 57/57; mutants red |
| 2 | CE-13079 — `ClearBuildingPlay` sends its drone first | ✅ built (same gates) |
| 3 | CE-13080 — the indoor drone scenarios | ⚠ strike ✅ · drone-first ✅ · look: all rows but (4) (backend: flying DOWN a stair lands the drone — NOTE) · radio ✅ |
| 4 | CE-13015 row 3 — B Team Leader upright crossing the open ground (front-trench-occupy) | 🔎 measured (below); fix after the drone items |
| 5 | CE-13034 — what an FPV picks first | ✅ built — `DroneTargets.IsDroneCell` ×3 (post / jammer), rail `CE13034_*` |
| 6 | CE-13032 — the FPV hunt | ✅ built — `DroneFpvHunt` (Transit · Search · Pursue/Dive via the ONE attack · Loiter · Bait), rails `CE13032_*` ×3 |
| 7 | CE-13030 — SkyWatch | ⏸ decision (below) |
| 8 | CE-13031 — the recon drone extended | ✅ built — `DroneRecon` Follow · Linger · Evade (known jammer) · ReturnHome at 20 %; rails `CE13031_*` ×4 |
| 9 | CE-13033 — the bomber raid | ✅ built — `DroneBomberRaid` (still targets, drops until the rack is empty, home to re-arm), rail `CE13033_*` |
| 10 | CE-13081 — the FPV-vs-rifles calibration | ⚠ built; band measured **0 of 5** (outside 10–40 %) — decision below |
| 11 | CE-2597 rest — the Orbit Truck survives the UH-60's door guns | ✅ measured: the door guns HIT it (8000 → 6560 by 120 s); its authored 8000 health (10× a pickup) is why it lives — row reworded to the realism (R-3130) |
| 12 | CE-13085 — the drone strike play (DW-20…22) — added: CE-13089 needs it | ✅ built (+ CE-13084's pure plan; the dive's aim part waits for backend's CE-13082 part 2) |
| 13 | CE-13086 — the control model's reads (DW-23, DW-25) | ✅ built (recognition not — no decoys exist) |
| 14 | CE-13089 — `SwarmDefendArea` + the launcher's Defend (backend's NOTE, launch platforms built) | ✅ built (`DroneLaunchSwarm` by name; the `Defend` routing — decision below) |

## Blockers and decisions for the user

### ⏸ CE-13030 (SkyWatch) — what makes a sky-watcher see a drone sooner?

§6.2 says *"his sensor faces up; he raises the AirThreat sense for his group before anyone else hears it"*. The reporting half exists: any member's
`AirThreat` edge is already re-published on his commander (`SquadSensing.AirThreat`). ⛔ What does NOT exist is anything that makes a WATCHER perceive
a drone sooner. Vision has no pitch or facing to point up. The one per-observer seam is the acquisition delay (`Acquisition.ObserverFactor`, applied
in `SensorMemoryStage.Observe`).

| | lean |
|---|---|
| ① the sensor effect | ⭐ a new unmanaged `AirWatch` mark the man's brain writes on HIMSELF; `SensorMemoryStage` multiplies the acquisition dwell of an AIRCRAFT contact by 0.25 for a marked observer. ⚠ A perception (toolkit) change, cross-lane, and a new recorded component |
| ② who watches | ⭐ the squad play names one man per fireteam (its `TeamLeader`'s wingman), rotated every 10 min; a man in a hole: one watches, the other rests |
| ③ what he does | ⭐ a sub-slot (like `SkyWatch` over `CombatPosture`): stays in his post, scans (the gesture), keeps the mark on; the AirThreat edge does the reporting |

⛔ Not built: ① is a perception-model choice with a recorded component, and the answer is what makes the behaviour mean anything. Without ① SkyWatch
is cosmetic. Reply "approved" (or change ①) and it is built next.

### ⏸ CE-13089 — how should a plain `Defend` order reach a drone LAUNCHER?

The order's name rule (`<Class><Order>`) would need a `LandPlatformDefend` (the truck) and an `AirPlatformDefend` (the helicopter), which offers Defend
to EVERY vehicle and aircraft in the menu; every one without a drone stock would then refuse it at run time.

| option | lean |
|---|---|
| ⭐ keep `DroneLaunchSwarm` assigned by name (a scenario, a mission task) and route `Defend` through a `ResolutionRoutingTable` ROW for the launcher types' own class (a new class for "a type carrying `DroneStockDto`") | ⭐ only launchers get Defend; no menu noise |
| `LandPlatformDefend` / `AirPlatformDefend` on every vehicle | ⛔ menu noise, a refusal for every vehicle without a stock |

### ⏸ CE-13081 — the FPV-vs-rifles band is 0 %, not 10–40 %: which input moves it?

📐 `python3 scripts/outcome-band.py "the defenders down the FPV" 0.10 0.40 front-fpv-vs-rifles-share-1,…,-5` (behaviors `16cde5b0e2`). Four Blue
riflemen in the open; one FPV dives from 460 m on one of them, from 5 bearings. **In 0 of 5 runs did any rifleman even FIRE at it** (the
`fire at the FPV` row is red in all five). ⛔ Per the handoff, no dodge was added.

| the input | why it decides | lean |
|---|---|---|
| ⭐ R-4420's reach for a small arm against a drone: **20 m** | the FPV dives at ~30 m/s, so it is inside 20 m for ~0.7 s, less than a man's reaction (the acquisition delay plus the aim). ⛔ assumed, not probed | ⭐ widen a rifle's reach against a drone ATTACKING him to ~50 m (its last ~1.7 s) — the research's ~25 % small-arms success (L74) needs some chance. ⚠ R-4420 is your ruling (*"almost impossible to hit at larger distances"*) |
| the dive's 0.4 s + 0.7 s | they set when the line is fixed, not when it is in reach | keep |
| `AirFactor` (the hit chance on a small flyer) | moot until anyone fires | keep |

Reply with the reach (or "keep 0 %") and it is re-run; the scenarios and the script are committed either way.

### ⏸ CE-13053 — should a soldier switch his jammer on for a drone he only HEARS diving close?

📐 `front-jammer-burst` (batch 2): he switched on at 13.75 s — the FPV had been within 25 m since 12.5 s and struck him. A fast FPV is HEARD long
before it is identified; the approved rule (TF-6) switches on only for an IDENTIFIED attacking drone (`AirThreat.AttackingMe`), so it fires in
the dive's last second and the jammer never saves him.

| option | what it changes | lean |
|---|---|---|
| **A** — also ON for a heard (unknown) air contact within ~150 m that is closing | the jammer becomes a real counter to an FPV; the price is more jamming time (a recon drone heard nearby also costs emission seconds and may draw a fix) | ⭐ **lean A** — the research's "you hear it before you see it"; the burst rule (off 20 s after) keeps the cost small |
| B — keep TF-6; make identification faster | that is CE-13030 (SkyWatch's acquisition factor, above) | only if A is rejected |
| C — keep both as they are | the jammer works only against slow / hovering drones (a bomber) | — |

Reply A / B / C. Built and committed either way: the rule as designed (TF-6) + the burst fix (switching on counts as an air contact, so the drone
leaving his memory does not end the burst at 1.25 s).

### ⏸ CE-13015 row (3) — should a man crossing the open under fire move in BOUNDS (up ≤ 4 s, down, up again)?

📐 Probe (03:40, HEAD `d52276a0af`): the B Rifleman lies prone in the open until 10 s, is then given a bay 30 m away, and walks there crouched at
~3 m/s for 10 s straight in the enemy's sight (the climb in at 20 s takes 1 s — not the exposure). The under-fire reflex (`UnderFireMoveSystem`,
AQ96 / R-2061 / CE-2538) makes a threatened move a crouched RUSH and drops him only REACTIVELY — on a fresh near miss or hit. With no round close,
he stays up the whole way. Row (3) ("no defender upright in an enemy's sight for 5 s") is red for exactly this; so is `-assault-under-drone` (B TL, 7 s).

| option | what it changes | lean |
|---|---|---|
| **A** — **proactive bounds**: a threatened move in the open, in an enemy's sight, goes down after ≤ 4 s up (seeded 3–5 s), stays down 2–3 s, rises and rushes on — until he reaches cover or his destination | every threatened move in every scenario (a new phase beside the reactive drop; "I'm up, he sees me, I'm down" — the doctrine CE-2494 already cites). ⚠ slower arrivals ⇒ outcome / timing rows may move (R-3130: they never block) | ⭐ **lean A** — the realism row asks for it, and it is standard fire-and-movement |
| B — crawl the last stretch when he is in an enemy's sight | very slow (a crawl ~0.5 m/s: 60 s for 30 m) | — |
| C — keep as is; reword row (3) for moving men | ⛔ an upright man walking 10 s in the enemy's sight is unrealistic | — |

⚠ Large blast radius (every threatened move) ⇒ not built without your nod. Reply A / B / C.

### 🔎 `front-trench-occupy` — measured `2026-12-21` 22:50 (probe, behaviors HEAD `16cde5b0e2`)

Rows (1)/(1b) were already red on `2026-12-20`; row (3) is now broken by `A Grenadier` at 7.75 s (was `B Team Leader`).

| t | what Squad 1 does |
|---|---|
| 0–8 s | fired on 15–25 m SOUTH of its trench (y 75–90 vs the bays at y ~100–108), on the open ground (z 2); seven of nine go prone; ⚠ **both Grenadiers stay CROUCHED in the open for the whole minute** (row 3) |
| 15 s | the Leader is in a bay (z 0.5); ⚠ **A Team Leader has NO behaviour from here on** (`BehaviorStartRecord` gone) |
| 30–60 s | only 3 men in bays (Leader, A Automatic Rifleman, B Team Leader); the other 6 lie or crouch where they were fired on |

📐 **Second probe (23:15) — each man's order:** only FOUR men are given a bay (objectives at z 0.5: Leader, A Team Leader, A Automatic Rifleman,
B Team Leader); the other five get a `Here` post on the open ground where they stand (z 2). The trench is ~72 m with a bay every 2.5 m (both banks),
so ~12+ bays lie inside the 30 m radius ⇒ ⚠ the fighting-position ask (`FindFightingPosition`, `MayClimb` already on) returns too few, or the plan
keeps too few — not yet measured which. The A Team Leader LOSES his behaviour at ~12 s, 15 m short of his bay, and lies there. Both Grenadiers request
CROUCHED at their open posts all the time (the riflemen beside them go prone) — the cause is not yet found (no launcher stance rule turned up).

⇒ DA-108 ("fired on inside the defended area ⇒ take your posts where you stand") posts six men in the OPEN 20 m from the trench. A real squad
under fire that near would crawl or rush into it. The two Grenadiers' constant crouch, and the Team Leader with no task, are separate defects.
⏭ Next step: read why only 3 posts are bays, then why a Grenadier never drops. CE-13015 is still open.

📐 **Third probe (23:22, with `HROT_TRACE_BEHAVIOR_NETIDS=*`) and the two fixes it led to:**

| finding | cause | done |
|---|---|---|
| only 4 bay posts | `DefencePlan.Step` asks `FindFightingPosition` from the FIRST man; `CoverPointsGenerator` centres on the asker ⇒ a circle round a man 20 m short of the trench | ✅ fixed (`2026-12-21`): radius widened by his distance, bays kept only inside the defended area — now **5** bay posts; the other 4 men still got no post (a `Hold` "here") ⇒ 📐 the cause: an answer holds 16 points nearest the ASKER and a bay comes back once per lip ⇒ ~8 bays within ~20 m of him ⇒ ✅ fixed: the men left without a bay ask again from where they stand (≤ 3 rounds; rail `CE13015_MenLeftWithoutABay_AskAgain_FromWhereTheyStand`) |
| both Grenadiers crouched for a minute | they reached their "hold here" spot BEFORE the first round; the under-fire drop acts on a MOVING man only, and the arrived `AdvanceAndAttack` (Stay) never asked a stance (`StanceIntent` version 1 = the spawn crouch) | ✅ fixed: an arrived, staying, non-hunting man applies the Hold's rule (`MustGoDown` ⇒ prone; R-2148 ④). Rail `CE13015_AManArrivedWhereHeStays_ThreatenedInTheOpen_LiesDown` |
| the A Team Leader "loses his behaviour" at 11.5 s | the trace shows a plain `clear` at frame 692 — the brain tick clears a DEAD man's task the same way; ⚠ his `Health` was not read — most likely he was shot, which is not a defect | ✅ **not a defect** — probe 23:55: his `Health` is 0 from 11.53 s (`StateSince` = the clear's time): he was shot dead, and the brain tick ends a dead man's task. ⚠ Side observation: both Grenadiers carry `Health` 100/100 where every other man of the squad has 25 — the Grenadier's type body differs; not chased (no row yet) |

## Scenario batch 1 — `2026-12-21` 23:14 → `2026-12-22` (built from the bay-radius fix, BEFORE the Grenadier fix and the bay rounds)

| scenario | verdict |
|---|---|
| ua-air-attack (the reworded Orbit Truck row, CE-2597) · ua-drone-shelter · front-team-post · front-fibre-vs-jammer · front-radio-vs-jammer · front-seen-then-struck · front-drone-house-strike · front-house-drone-first · front-foxhole-vs-fpv | ✅ pass |
| pc-defend-house · sq-defend-house · ts-three-defenders (the house defences after the bay-search change) | ✅ pass |
| front-trench-occupy | ❌ (1) / (1b) / (3) — (3) the A Grenadier: fixed after this build (`80c71e4bcd`); (1) / (1b) the bay rounds `985fc4c069` — ⏭ batch 2 |
| front-trench-assault-under-drone | ❌ (3) the A Grenadier — ⏭ batch 2 |

## Scenario batch 2 — `2026-12-22` 00:16 (HEAD `b8228baf03`: the Grenadier fix + the bay rounds + UseJammer)

| row | result | next |
|---|---|---|
| trench (3) "no defender upright in sight 5 s" | ⚠ no longer the Grenadiers ✅ — now the **Automatic Riflemen** (B AR at 12 s in `front-trench-occupy`, A AR at 8 s in `-assault-under-drone`): crouched at his arrived hold spot, prone only by ~30 s (probe 00:45) | ⏭ measure what sets his stance — the fire step's "stance that reaches" (an AR firing) is the suspect, not the arrived-hold rule (MustGoDown) |
| trench (1) / (1b) "≥ 6 men in bays" | ❌ unchanged: still 4 men sent to bays (Leader, A TL, A AR, B TL); the other 5 hold "here" 25–30 m south (y 72–80), inside the order's area (620, 100) r 30 — so the extra hole-ask rounds (`985fc4c069`) did not add bays in the live run though the rail passes | 📐 measured (temporary log, 01:20): round 0 answered 16 bays, round 1 (from the A Rifleman) a FRESH answer — the search was never the cap. ✅ The cap was the PICKER: bays were spread as open cover posts (8 m / 5 m). Fixed — bays keep the 2.5 m post spacing (`DA-107 ③`). ⏭ batch 3 |

**Batch 2, the rest:** ✅ front-radio-vs-jammer (after the backend merge) · sq-defend-house · tut-2-squad-house.
❌ front-jammer-burst (2)/(3) — switched on at 13.75 s, the FPV within 25 m since 12.5 s (⏸ decision above); (4) passed only because the burst
ended at 1.25 s — fixed (`switching on counts as an air contact`).
❌ ts-house-defenders (1)/(2) — the SAME rows red on `2026-12-20` (pre-existing). ❌ ia-area-defend (1) "Blue East" — red on `2026-12-20` too; ⚠ NEW:
(1) "Blue South is not within 30 m before the guard fires" (32 s). ⛔ ~~likely tonight's arrived-hold rule~~ — 📐 probe 03:55: the guard STANDS (never prone), upstairs (z 3), stuck 2.3 m from his post with a move that never completes (`PathToPoint InProgress` 10–33 s), weapon AtEase with Blue South 32 m off. None of tonight's changes reach that path (they act on bays, arrived men, the jammer). It passed on `2026-12-20` ⇒ a change since then, likely via a lane merge. ⏭ bisect `2026-12-20`…HEAD on `ia-area-defend` (one run ~4 min per step). Candidates (≈40 commits since 12-20 15:00 touch behaviour / navigation / motion): our `a653453892` (CE-2596 + CE-168 — body capabilities always the type's; the guard is TKB 2002) is the first to try; then backend's navigation commits (`9462857fb2` the V-trench climb ends 1.4 m beyond the lip · `2921f74cf3` / `aefcd83ee6` paths into water · `116379f501` rotorcraft moves).

## Scenario batch 3 — `2026-12-22` 01:25 (HEAD: the bay spacing fix + the jammer burst floor; BEFORE the 01:40 lane merge)

| scenario | verdict |
|---|---|
| front-drone-house-look | ✅ **now passes** — backend's CE-3778 / CE-3779 (stair descent, landing) |
| pc-defend-house · sq-defend-house · ts-three-defenders | ✅ still pass |
| front-trench-occupy (1) / (1b) | ⚠ **6 men in bays on the boards — at 113 s**, outside the row's 60 s (was: never). 📐 probe at the merged HEAD (02:20): 7 men IN the trench by 40 s, but 2 of them 0.9–1.2 m from their bay — the posture arrives within 1 m, a bay counts its occupant within 0.8 m. ✅ fixed: a move into a bay arrives within 0.5 m. Still: the A team first lies prone in the open on "hold here" spots and two of them are given bays later (they cross the open crouched — the row (3) exposure) |
| trench (3) "no defender upright in sight 5 s" | ❌ a different man each run: B Team Leader 7 s (assault), B Rifleman 15 s (occupy) — men MOVING to the trench under fire, not holding. ⏭ the under-fire move (crouched gait in the enemy's sight) |
| front-jammer-burst (2) / (3) / (4) | ❌ (2)/(3) the identification-timing decision above; (4) now red because the FPV KILLED him — a dead man's jammer stays on (the rule skips him). Follows from (2) |
| ia-area-defend | ❌ as batch 2 (East pre-existing; South the prone-guard timing — ⏭ look) |

## Scenario batch 4 — `2026-12-22` 02:25 (HEAD: + the 0.5 m arrival into a bay)

`front-trench-occupy`: (1)/(1b) still 6 men only at 113 s; (3) the B Rifleman at 15 s. ⇒ the 0.5 m arrival did NOT move it — the men beside
their bays (0.9–1.2 m off, `nav None`) are not stopping early: they cannot get nearer. ⛔ SUPERSEDED by the probe below — ~~suspect the navmesh at a bay~~ (the board floor's edge, the
bay point on the boards vs the walkable polygon) — backend's area (`FightingPositions` / the V's boards, CE-13039 / VT-9). Not chased further tonight:
⚠ R-3130 — "≥ 6 men in their fighting positions within 60 s" partly measures the occupancy MODEL (7 men are IN the trench by 40 s). Lean: hand the
"bay point unreachable within 0.8 m" measurement to backend once confirmed; keep the arrival fix (harmless, matches the occupant radius).

📐 **Probe 02:50 (arrival 0.5 confirmed on every man):** the Leader 0.9 m from his bay has NO move (`nav None`) — the posture counts him ON his post
within min(1.5 m, the post radius 4 m) (`OffPost`, CE-2588). ✅ Fixed: a bay's post radius is 0.6 m (inside the 0.8 m occupant radius). ⏭ batch 5.

## Scenario batch 5 — `2026-12-22` 03:10 (HEAD `d52276a0af`; re-run after a container restart and a full disk — 3 GB of old `.staging` copies freed)

| scenario | verdict |
|---|---|
| **front-trench-occupy (1) / (1b)** | ✅ **PASS** — ≥ 6 men hold their bays on the boards within 60 s (was: never, then 113 s) |
| front-trench-occupy (3) · front-trench-assault-under-drone (3) | ❌ the B Rifleman at 15 s / the B Team Leader at 7 s — men MOVING to their bay across the open under fire, crouched in the enemy's sight > 5 s. ⏭ the under-fire move (rush or crawl the last stretch), the remaining trench-row-3 item |
| sq-defend-house · pc-defend-house | ✅ pass |

## D-16 built `2026-12-22` (the user's six decisions)

| item | result |
|---|---|
| CE-13081 (R-4427, 50 m) | built `8122386b06`. 📐 band re-run: the riflemen fire in 4 / 5 variants (was 0 / 5); "a round HITS the FPV" in **3 / 5 = 60 %** — above the 10–40 % band. ⚠ the row counts ONE hit, not a downed drone; ⏸ the hit chance (`AirFactor`) is a calibration the user owns — not changed |
| CE-13089 | built `8122386b06` (launcher classes + routing rows; `DroneLaunchSwarm` takes the neutral `DefendOrder`) |
| CE-13015 row (3) | the individual's bound built `e540bb6aa5`. ✅ `front-trench-occupy` **passes every row incl. (3)** (batch 6, 10:00) |
| CE-13053 | B — no change (relies on CE-13030) |
| CE-5068 | already done by coordinator (`4b8b8cca44`, `edc7301aac`) |
| CE-13030 SkyWatch | ✅ built: ① `a21f47c4cf` (AirWatch mark), ②③ `966ef127b2` (rota + posture node), leader fix `2cc6d50664` (a teamless leader watched for good). Rails red-proved; 616/616 suites with the parallel checks. Scenario `front-sky-watch` written, ⏭ run after batch 6 |
| found | CE-2598 — R-8300's rail red since 12-16 (CompanyDefend refuses CE-4984's MaxRange) |

## Scenario batch 6 — `2026-12-22` 09:34 (HEAD after `e540bb6aa5`: the individual bounds)

| scenario | result |
|---|---|
| `front-trench-occupy` | ✅ **all rows pass** — row (3), the B Team Leader upright in the open, is fixed by the bounds |
| the other nine (trench assault under drone, uf / rf / of / bt / pc / village / sq / pc-defend) | ⏳ running (~15 min each) |

## Lane merges

| when (UTC) | merged | notes to behaviors |
|---|---|---|
| 21:05 | backend `b12d706ff6`, coordinator, unreal-ig | indoor flight built (CE-13076), the radio on the muscle (CE-13077), the grazing round (CE-3744) |
| 22:30 | backend `8f43d649be` → CE-3770, CE-13090 | the RadioLinkSystem tick mode (the same fix as ours, taken theirs); launch platforms built — CE-13089's Defend moved to behaviors |
| 10:40 | backend, ui, unreal-ig → `a21b4a7352` | nothing addressed to behaviors (terrain bridges, boat/bus kits, player climb reach); tracker CE-13072 conflict: kept the row with the real sha |
| 11:40 | coordinator (ship to shore approved, R-4428), backend, ui, unreal-ig → `85de353834` | ⭐ NEW for behaviors: CE-13113 (the four §10.6 landing scenarios, FIRST) → CE-13109 (one carrier stock) → CE-13110 (squads stowed aboard) → CE-13111 (ShipToShore + BoatWave) → CE-13112 (AmphibiousAssault); CE-13115 (a squad under fire put out of a boat afloat — live bug). Queued after CE-13017 |
| 12:40 | coordinator (small-boat raids R-4428/R-4429), backend, ui, unreal-ig → `af70542f4b` | ⭐ NEW: [HANDOFF Small_Boat_Raids](HANDOFF_Coordinator_To_Behaviors_Small_Boat_Raids.md) — items 1–4 now (scenarios CE-13125+13113, CE-13115, CE-13109, CE-13110); 5–11 wait on terrain / backend |
| 13:40 | coordinator (airfields R-4430/R-4431), backend, ui, unreal-ig → `844c9cf5e5` | ⭐ NEW: [HANDOFF Airfields](HANDOFF_Coordinator_To_Behaviors_Airfields.md) — items 1–2 now (scenarios CE-13139, the runway claim CE-13140); 3–5 wait on terrain's EQS seam |

## `2026-12-22` afternoon — CE-13017, CE-13115

| item | state |
|---|---|
| CE-13017 (trench: crouch, leave together) | crouch half: `front-trench-move` 5/5 (the bounds). Leave half: 📐 measured the squad never got IN — the defend march's lead, sent to a point ON the trench floor, failed unreachable and never walked; hand-overs ratcheted the squad 100 m south. Built `1e46de7651` (a march lead stuck inside its area has arrived) + `dc08466f0e` (an ordered move with no way there climbs an earthwork edge once, at once — VT-4). Rails red-proved; 627/627. `front-trench-exit` re-run ⏳ |
| `front-trench-exit` setup | Squad 2 holds fire (`ca52d061fd`) — since CE-13008 it opened fire and the exit became a firefight |
| CE-2599 (filed) | a squad under unseen fire 20 m short of its trench moves AWAY from it — realism defect, not root-caused |
| CE-13115 | ✅ `25824986a2` — a boat afloat is not on the ground; a squad under fire stays aboard |
| CE-13017 (cont.) | `front-trench-exit` after the climb: 📐 in and out, but man by man via the trench's ends (row 4 red, row 3 at 147 s). Built `129c5ba584`: a squad's order (AdvanceTo) to a man in a fighting position climbs from the first try. Re-run ⏳ |
| CE-13109 | ✅ `c1da87161b` — `DroneStock` 8 slots (appended; B6 extend, never rename); wire + translators; 55/55 |
| found, for backend | ⚠ `Hrot.Network.NED.Tests.TheEntityKeyedSetIsExactlyTheProtocolsEntityKeyedRows` red: `EntityAboard` (backend's dtAboard 275) is missing from NED_DDS_Protocol's rows — pre-existing, not behaviors' |
| CE-13017 (end of the afternoon) | `129c5ba584` in; `front-trench-exit` still (2) only — 📐 the men on the trench floor never get a planned route (re-issued every ~2 s, RouteHandle 0, climb mask or not). Recorded on the CE-13017 row; ⏭ next session item |
| 14:40 | coordinator, backend, ui → `419fe1f6ee` | terrain/backend: boat navigation (CE-13126…13130) + beaching (CE-13107) BUILT — raid items 5–11 still wait on backend's RHIB (CE-13118), small ship (CE-13116), creation with men aboard (CE-13108). CE-13017's floor-route stall: no re-issue in the bound reflex; ⏭ suspect the navigation ending an unplanned route as blocked every ~2 s (backend's solver) |
| CE-13110 | 📐 designed (Water & Boats §10.10, UML): one `IsStowed`, three readers; ⏸ build waits on backend's CE-13108 |
| CE-13140 | ✅ the rule `ee8b38c51c` — `CoverClaim` runway fields + `RunwayClaims` (older holds, same tick ⇒ landing, lower index; active end = holder's); ⏭ the writer with CE-13141, which waits on terrain's runway EQS (CE-13134…13137) · ⭐ **CE-13141 take-off half `2b35bb5e7b`** (`AirfieldUseSystem`: runway from HomeRunway / EQS, end = holder's or into the wind, TakeOff claim, `RunwayEnd` + `ReleaseHold`); S7 af-two-planes ✅, S10 af-shot-down ✅, S6 af-sortie lift-off + bomb ✅ (touchdown / parked wait on aero's CE-13142); the landing half in work |

### ⏸ What waits on other lanes now
| item | waits on |
|---|---|
| raid items 1, 5–11 (scenarios, ShipToShore, AmphibiousAssault, gunboat…) | backend CE-13118 (RHIB), CE-13116 (small ship), CE-13108 (a boat created with its men) |
| CE-13110 build | backend CE-13108 |
| airfields CE-13139 scenarios, CE-13141…13143 | terrain CE-13131…13137 (the runway feature, its EQS, the procedures) |
| CE-13017 rows (1)/(3)/(4) | 📐 the men on the trench floor never get a planned route (re-issued ~2 s, RouteHandle 0) — ⏭ trace in the navigation solver (backend's) |
| 15:40 | coordinator, backend, ui, unreal-ig → `85f4adf01e` | ⭐ [NOTE backend → behaviors](NOTE_Backend_To_Behaviors_Boats_With_Men.md): RHIB TKB 131, small ship TKB 132, and CE-13108 a boat created WITH its squad (`CarriedLoad`) — unblocks CE-13110's build and the raid scenarios. CE-13110 dispatched to a worker (marker + replication + the three readers, per §10.10); ⏭ then the scenario cues CE-13113 needs (`count`, `exists`, on land) and the raid / landing scenarios |
| CE-13110 | ✅ marker + readers BUILT (`087bdaef56`, worker; reviewed): component 97, `dtStowedAboard` 278, `IsStowed` + strength Green / no out-of-the-fight / position on the ship; 8 mutants red. ⏭ removal-on-request replication with CE-13111 |
| CgfLogicPackTests | fixed `9467588e27` — CE-13053's UseJammerSystem had left the pinned counts behind (mine) |
| CE-13113 | the `exists` + `land` cues (`d441226308`); `sr-ship-raid-quiet` written (`6a0a0626b7`) — red for the right reason. ⏭ the other raid / landing scenarios |
| 16:40 | coordinator, backend, ui, unreal-ig → `bcfe9364ce` | ⭐ [NOTE aero → behaviors](NOTE_Aero_To_Behaviors_Ui_Unreal_Runways_Built.md): the runway half BUILT (CE-13131…13138; `FindRunways` / `FindParkingSpots`, `RunwayEnd` + `ReleaseHold` on the order, phase `AwaitingClearance`; interface Airfields §16, the brain's table §16d) — unblocks CE-13139 (scenarios S6–S10) and CE-13141…13143. ⚠ a brain sharing a runway must ALWAYS name `RunwayEnd`. `coast/preview.jpg` was deleted by a scenario run — restored, not committed |
| 17:40 | coordinator, backend, ui, unreal-ig → `f3ae2db3fb` | [STEER](STEER_Coordinator_To_Behaviors_Airfields_Items_Moved.md): airfield items 4–5 (CE-13142 going home, CE-13143 the HQ) moved to aero — ✅ neither was started here, nothing to reconcile. Behaviors keeps CE-13139 (scenarios), CE-13140 (claim — rule built), CE-13141 (`HomeRunway` built `bc08cf891c`; the rest next) |
| ids | ⚠ component id 97 was used twice after the aero merge (aero's RunwayLog, ours StowedAboard) — ours came later and moved to **102** (`b96767c9f1`) |
| `airfield` terrain | ⚠ in a fresh container its first load IMPORTS the terrain (> 30 s) and the regression runner's 30 s load watchdog kills it, leaving `assets/terrain/airfield.import-*` (~230 MB each) — import it once in a plain editor first; the af-* runs then load |
| S8 | 🔒 user `2026-12-22`: *"aero writing S8"* — `af-hq-sortie` is aero's (it judges their CE-13143); behaviors writes S6 / S7 / S9 / S10 |

## `2026-12-27` night — two decisions waiting for the user

| # | item | decision | lean |
|---|---|---|---|
| 1 | CE-13206 `front-trench-exit` (rows 3 + 4) | the squad leaving a trench on `Order.Move`: the defence re-posts every man for ~18 s after the order, then the march forms a wedge on BOTH sides of the trench | ⭐ the defence stops re-posting once a Move takes over; the march's first leg gathers the men on the EXIT side (it changes `SquadDefendBehavior` + `SquadMarchBehavior`, every squad leaving a position) |
| 2 | CE-2611 `sr-gun-run` (R1 + R2) | the gunboat's turn-out at the cove's closed east end — no deep water answers seaward of it | ⭐ ① a button-hook back along the run's own sailed water (② end the pass short of the spit is the alternative); a turn-out keeps ≥ 20 m of room |

| 3 | CE-3891 the hill attack's wave churn | waves split by `Entity.Index % 2`, all four tanks odd ⇒ every other wave empty, re-sent each tick | ⭐ split by the rank among the LIVE tanks; no live tank left ⇒ the attack ends (not a spin) |
| 4 | CE-3891 the hill attack's baseline | 📐 an M1 SEES the platoon on its baseline from 0.75 s (the old 100 m authored eyes hid it) and kills it there before any run | ⭐ move the scenario's baseline into defilade behind the hill — a hull-down attack starts from a hidden line |

⭐ Next while they wait: CE-3891 (backend's note — the hill-attack platoon re-dispatches its attack 1758 times and never fires).

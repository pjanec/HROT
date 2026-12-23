<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the rules, then the queue
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — the overnight rules (self-wake-up, decisions)
  - HANDOFF_Coordinator_To_Ship_Bug_Sweep.md — the OTHER half of the sweep (the claim rule keeps you apart)
-->
# HANDOFF coordinator → drone — the old-bug sweep: 46 long-open behaviour and scenario reds

**Dispatched at `6c4cbb7ec9` + the commit that adds this file** (coordinator). An OVERNIGHT batch under [PROTOCOL_Autonomous_Lanes](PROTOCOL_Autonomous_Lanes.md)
(the hourly self-wake-up after a rate-limit stop, R-4291). Scope frozen at that sha; later documents are FYI (R-106: stop an item, never the batch).

🔒 User, `2026-12-22`: *"if there are old long time unfixed bugs and scenario reds lets distribute them to both lanes for an overnight run - but make sure
the lanes check that the bug is still valid as many things has changed. the lanes also should merge other lanes as they go to avoid collisions and double
work"*.

## The rules — every row

| # | rule |
|---|---|
| ① | ⭐⭐ **MERGE FIRST, EVERY ITEM**: before you start each row, `git fetch origin` and merge `coordinator`, `behaviors`, `backend`, `ui`, `terrain`, `aero`, `unreal-ig` and the OTHER bug lane (`ship` ⇄ `drone`) — then `dotnet restore` the test projects you will run (the third stale-binary trap, CLAUDE.md) |
| ② | ⭐⭐ **CLAIM BEFORE WORK**: mark the tracker row `🔨 IN WORK by <your lane> <date>` and PUSH that one-line change before you touch code; a row already marked by another lane is theirs — skip it. Never start a row another lane claimed after your last merge |
| ③ | ⭐⭐⭐ **IS IT STILL VALID?** — the rows are old (Aug–Dec) and much has changed. First re-run the row's own rail or scenario (T-1: the feature's own suite) on the merged tree. ✅ it passes ⇒ **CLOSE it** with the evidence (the command, the result, the sha; the commit that fixed it if you can name it) — no code. ⚠ it fails differently ⇒ re-describe the row as it is NOW. ❌ same failure ⇒ root-cause it |
| ④ | **fix what is yours to fix**: a defect in the code the row names, cross-lane edits allowed and SAID in the commit; a fix that needs a design decision or the user ⇒ write it up as a `DECISIONS_<lane>.md` entry (PROTOCOL §3) and move on |
| ⑤ | ⛔ **not yours, skip and say so**: a row another lane is working on now (behaviors: the trench work CE-13017 / CE-2599 and the trench-occupy bisect; aero: airfields, canopies, heavy drop; terrain: lifts / CE-3610; unsafe: the drone strikes and swarms) |
| ⑥ | **realism vs outcome** (R-3130): a realism row red is a defect; an outcome / timing row red after a realistic behaviour change ⇒ reword it to the realism it stood for, never bend the behaviour; a flake ⇒ prove it (red in the suite, green alone, at a base before you) and mark it `FlakyFact` with its row open |
| ⑦ | **proof**: a fix is proven by the row's rail or scenario going green, red-proved where cheap (proof proportionate to risk); the slow E2E suite is T3 — background, never a blocker |

**Report**: keep a `STATUS_<Lane>_Bug_Sweep.md` live (one line per row: still valid? · closed (evidence) · fixed (sha) · re-described · blocked (why)), the gate
contract (CLAUDE.md rule 8) for code you change, and the ids you allocated.

## The queue — oldest first *(each row's full text is in the tracker; ⚠ the line here is a pointer, not the row)*

| # | row | since | what (abridged) |
|---|---|---|---|
| 1 | **CE-2564** | 2026-12-14 | 🐞 FIXED 2026-12-14 (behaviors, cross-lane in Fdp.Toolkits Combat — BallisticsSystem, said) — A ROUND STOPPED BY THE WALL A MAN IS BEHIND NEAR-MISSED HIM (R-2169). 🔒 User: |
| 2 | **CE-2565** | 2026-12-14 | 🐞 FIXED 2026-12-14 (behaviors) — DEFENDERS INSIDE A HOUSE LAY DOWN AND GOT UP AGAIN AT THE WINDOWS (R-2169). 🔒 User: "There is no good reason for lying inside a room if t |
| 3 | **CE-2566** | 2026-12-14 | 🐞 FIXED 2026-12-14 (behaviors, cross-lane in Fdp.Toolkits Combat — HitModel, FireProcessingSystem, said; brought forward before the wide gate, user: "Shouldn't we first t |
| 4 | **CE-2567** | 2026-12-14 | 🐞 FIXED 2026-12-14 (behaviors; found gating CE-2564 on pc-defend-house) — A DEFENDING PLATOON FELL BACK WITH ITS RESERVE FRESH (R-2170). 📐 With CE-2564 in, pc-defend-hous |
| 5 | **CE-4630** | 2026-11-18 | 🐞 ⚠ NOT REPRODUCED 2026-11-18 (terrain, bug queue): in --mode all (bt-doors, with CE-5018 fixed) a possessed rifleman (TKB 2002, walk gait) walked through BOTH a possesse |
| 6 | **CE-4665** | 2026-11-19 | 🐞 ⏸ STILL NOT REPRODUCED 2026-11-19 (backend) — one Debug editor per sequence, /scenario/load/live ×4, infantry that moved > 2 m in 30 s of sim: pc-corridor-fight 9 · 10  |
| 7 | **CE-2160** | 2026-10-13 | 🔴 OPEN 2026-10-13 (behaviors, found running R-e — PRE-EXISTING) — A SCENARIO THAT AUTHORS AN ENTITY Roe CRASHES THE WHOLE CLUSTER NATIVELY WITHIN A SECOND OF THE LOAD. 📐  |
| 8 | **CE-2341** | 2026-10-21 | 📋 OPEN 2026-10-21 (behaviors) — bc-room-clear LOSES ALL FOUR ENTRY MEN IN ABOUT 1 RUN OF 4, SO ③ "both insurgents down" FAILS. 📐 The twin on the final build: 3 of 4 runs  |
| 9 | **CE-3477** | 2026-11-19 | 📋 OPEN 2026-11-19 (backend, found) — bc-room-clear FAILS "both insurgents are down" (the stack and the first round pass: Rifleman 1 at the north door 2.25 s, a round fire |
| 10 | **CE-2260** | 2026-10-21 | 🟡 BUILT, LIVE BLOCKED ON BACKEND 2026-10-21 (behaviors; [Building Clearing §7.3 / §7.3a](../designs/group-maneuvers/DESIGN_Building_Clearing.md)) — BC-4, THE GRENADE BEFO |
| 11 | **CE-2360** | 2026-10-23 | 🔨 I-1…I-3 BUILT 2026-10-23, I-4 OPEN (behaviors; [AQ102](Architect_Question_102_Responsive_Fighting_Reflexes.md) I, §8) — GRENADE DANGER: THROW BACK › RUN › DROP FLAT; AT |
| 12 | **CE-2436** | 2026-11-15 | 📋 OPEN 2026-11-15 (behaviors, found by the cc-battalion live check) — THE BASE VARIANT'S ASSAULT IS WORN DOWN ON THE APPROACH: Blue never takes Objective 1 in most runs,  |
| 13 | **CE-2451** | 2026-11-18 | 📋 OPEN 2026-11-18 (behaviors, found by the wide scenario set after the street-fight rows) — SEVEN SCENARIOS RED BEFORE THE STREET-FIGHT WORK: archer-ambush ("at least two |
| 14 | **CE-2464** | 2026-11-21 | 📋 OPEN 2026-11-21 (behaviors, found by CE-2462's regression) — THREE SCENARIOS RED BEFORE CE-2460…CE-2462: ua-squad-danger-crossing-hold ("the Leader stays on the near si |
| 15 | **CE-2497** | 2026-11-22 | 📋 OPEN 2026-11-23 (behaviors) — uf-corner-fight L3 RED, AND IT PREDATES THE OPEN-FIELD WORK. 📐 L3 (Blue, ambushed, gets out of Red's sight within 30 s) fails at 112.25 s  |
| 16 | **CE-3449** | 2026-11-19 | 🟡 2026-11-19 (backend): three that PASS re-captured and then REPEAT (golden same) — bt-grenade-posture, bt-mortar-roof, df-civilian-ordered; bc-house-clear passes but doe |
| 17 | **CE-3478** | 2026-11-19 | 📋 OPEN 2026-11-19 (backend, found) — bt-doors FAILS "the Visitor never walks through the locked front doorway" (broken at 89.5 s) — a man walks through a LOCKED door (the |
| 18 | **CE-3479** | 2026-11-19 | 📋 OPEN 2026-11-19 (backend, found) — bt-window-duel FAILS "the Street Rifleman bounds to Van 2's cover" (both riflemen fire). 📐 Red at 6cd785d1f AND in a clean worktree a |
| 19 | **CE-5036** | 2026-11-18 | 📐 OPEN 2026-11-18 (terrain, found while gating CE-5033; for the doors' owner) — bt-doors' row "the Visitor never walks through the locked front doorway" is RED (broken at |
| 20 | **CE-3514** | 2026-11-30 | 📋 OPEN 2026-12-02 (backend; found gating CE-4799) — dv-rifle-window (the WINDOWED rifle twin) fails intermittently AT BASE: measured 4 of 6 at 0b4b01dd1 (B-2, before B-3) |
| 21 | **CE-3552** | 2026-12-05 | 🐞 OPEN 2026-12-05 (backend; found re-running the tr-episode- set after CE-6512) — tr-episode-death-continue IS RED AT BASE f2c18948e (a clean worktree of HEAD before CE-6 |
| 22 | **CE-3554** | 2026-12-05 | 🐞 OPEN 2026-12-05 (backend; found building CE-6016) — bulldozer-armour'S RIFLE ROW IS RED AT BASE 0593ab374: the squad hits the rifle dozer (20 rounds) (shot cue, by Rifl |
| 23 | **CE-3555** | 2026-12-05 | 🐞 OPEN 2026-12-05 (backend; split from CE-3548) — THREE EDITOR SCENARIOS RED SINCE BEFORE 94f2edfe2 (17 Nov): ia-area-defend (the guard never fires at Blue East; Blue Eas |
| 24 | **CE-3559** | 2026-12-05 | 🐞 OPEN 2026-12-05 (backend → behaviors; found building G-4b, CE-4810 part b) — PARALLEL-SAFETY DEFECT IN BEHAVIORS CODE: A CIVILIAN'S Demeanour IS ADDED INSIDE THE FRAME  |
| 25 | **CE-8340** | 2026-12-05 | 🐞 OPEN 2026-12-05 (behaviors; found gating CE-3559) — TEN CIVILIAN DEMOS FAIL UNDER HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1, identically at the base 6bbe |
| 26 | **CE-8332** | 2026-12-05 | 🐞 OPEN 2026-12-05 (behaviors; found by V-3's fc-console-exposure-record on the split) — ON A SPLIT CLUSTER THE CONSOLE OPTIC SEES THROUGH BODIES: one exposure window wher |
| 27 | **CE-8334** | 2026-12-05 | 🐞 OPEN 2026-12-05 (behaviors; found gating CE-8333) — AimAndFireExecutorTests.CE2166_ThroughTheDispatcher_A10SecondCooldown_FiresEvery10Seconds THROWS UNDER HROT_PARALLEL |
| 28 | **CE-8338** | 2026-12-05 | 🐞 OPEN 2026-12-05 (behaviors, found by fc-debrief-c6; ⭐ ui's — the station session) — AN EPISODE'S DEBRIEF HAS NO CONTROLLER. An on-site trainee's course attempt is kept  |
| 29 | **CE-8342** | 2026-12-06 | 🐞 OPEN 2026-12-06 (behaviors; found by CE-4619's gate) — ac-sam-dodge-route FAILS AT BASE: "the route resumes: it reaches its last waypoint" — red at 1737e1bb99 (clean wo |
| 30 | **CE-2533** | 2026-12-11 | 🐞 OPEN 2026-12-11 (behaviors; found by CE-4871, not fixed) — farm-under-fire: AFTER the friendly Rifleman's shots (40 s) the M1 halts in VehicleFightFromCover near x 150– |
| 31 | **CE-2543** | 2026-12-12 | 📋 OPEN 2026-12-12 (behaviors; the final run after CE-2540's posture hold) — ts-house-defenders row (2) "the Waverer gives up" fails; passes with CombatPosture.HoldSeconds |
| 32 | **CE-2546** | 2026-12-13 | 🐞 OPEN 2026-12-13 (behaviors; found re-running ui's note on CE-6514) — fc-debrief-c6 ON THE SPLIT: SOME RUNS FIRE NO ROUND AT ALL. python3 scripts/cluster-verify-split.py |
| 33 | **CE-2547** | 2026-12-13 | 🐞 OPEN 2026-12-13 (behaviors; measured by ui, [NOTE_Ui_To_Behaviors_Truck_Row_Lead_And_Lay_Lag](batches/NOTE_Ui_To_Behaviors_Truck_Row_Lead_And_Lay_Lag.md)) — ON THE SPLI |
| 34 | **CE-2553** | 2026-12-14 | 🐞 OPEN 2026-12-14 (behaviors; with CE-2552) — village-street-fight: REALISM Blue Squad 1 never stands wholly in the open longer than a rush (3 s) after 90 s red at 191.75 |
| 35 | **CE-2558** | 2026-12-14 | 🐞 OPEN 2026-12-14 (behaviors; found by the CE-2553 trace) — a walker gets CE-2552's path step every tick for 2–3 s at one spot and makes no way. 📐 village-street-fight re |
| 36 | **CE-2560** | 2026-12-14 | 🐞 OPEN 2026-12-14 (behaviors; found gating CE-2555) — pc-defend-house: a Blue round hits a Blue man (41.8 s). The house fix changes the course of the fight; in that cours |
| 37 | **CE-2561** | 2026-12-14 | 🐞 OPEN 2026-12-14 (behaviors; found gating CE-2559) — the rail PersonHandsTests.CE3248_AThrow_MakesNoShotReport_AndHeatsNoBarrel_ARifleShotDoes is red at base 5d4b0ecf75  |
| 38 | **CE-2563** | 2026-12-14 | 🐞 OPEN 2026-12-14 (behaviors; found fielding CE-2562) — an AI MACHINE GUNNER (a man whose mount 0 is a MachineGun) never fires. 📐 pc-defend-house with its four MachineGun |
| 39 | **CE-13105** | 2026-11-26 | 🐞 OPEN 2026-12-20 (→ backend — CE-4693's owner; coordinator) — bl-river-crossing IS RED 3 / 8 (was 6 / 6 at CE-4693's close, 2026-11-26), and it PREDATES today's merges.  |
| 40 | **CE-9023** | ? | convoy → behaviors 📐 — uc-urban-battle's "and the convoy moves on" row was a FALSE GREEN: the IED-immobilised APC kept "running" FollowRoute for good, which satisfied the |
| 41 | **CE-4666** | 2026-11-18 | 🐞 OPEN 2026-11-18 (coordinator; user observation + another lane's live read of pc-defend-house on real-1 at coordinator@2e274c5fd, ~8 min in, /entities/{id} + /brain; 🔒 u |
| 42 | **CE-4668** | 2026-11-18 | 🐞 OPEN 2026-11-18 (coordinator; user observation + another lane's live read of pc-defend-house on real-1 at coordinator@2e274c5fd, ~8 min in, /entities/{id} + /brain; 🔒 u |
| 43 | **CE-4669** | 2026-11-18 | 🐞 OPEN 2026-11-18 (coordinator; user observation + another lane's live read of pc-defend-house on real-1 at coordinator@2e274c5fd, ~8 min in, /entities/{id} + /brain; 🔒 u |
| 44 | **CE-4854** | 2026-12-08 | 📋 OPEN 2026-12-08 (coordinator → behaviors; found by unreal-ig, [NOTE](batches/NOTE_UnrealIg_To_Hrot_Perception_Verdicts_On_Stechovice.md)) — ON ŠTĚCHOVICE, AN EAR BELIEV |
| 45 | **CE-11057** | 2026-11-25 | 📐 OPEN 2026-11-25 (ui → backend; found by unreal-ig's live runs, reproduced by ui) — SCENARIOS THAT PASS THEIR REGRESSION BUT NOT REAL-TIME PLAY: the napalm bomb misses l |
| 46 | **CE-1133** | 2026-11-18 | 🐞 ⚠ 2026-11-18 (ui bug queue): the RTS right-click was BROKEN outright at the coordinator merge — a second order (Convoy) on the ground-click gesture took every click (fi |

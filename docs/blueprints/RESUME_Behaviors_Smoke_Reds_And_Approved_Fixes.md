<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §00 (the trench assault, `2026-12-30`), then §0 (the live queue, `2026-12-27` evening) — §1 is the morning's four, now done or re-planned in §0
stale-below: none
related-designs:
  - batches/HANDOFF_Coordinator_To_Behaviors_Smoke_Reds.md — the batch this continues (B-1 … B-5)
  - batches/HANDOFF_Coordinator_To_Behaviors_Cover_Search_Hysteresis.md — B-5's approved lean (R-4444) and its gates
  - batches/REPORT_Behaviors_Smoke_Reds.md — the hand-back report (B-1 … B-4 green, the B-5 evening rows, smoke 77/77)
  - batches/STATUS_Behaviors_Overnight_2026-12-21.md — the overnight log (the four decisions, `2026-12-27`)
  - ../DESIGN_Peek_And_Fire.md — B6: the keep-cover rule as built (CE-13206)
  - ../designs/group-maneuvers/DESIGN_Squad_Tactics.md — §7.5.3 casualty care's posted coverer; the bound table (early drop)
  - ../DESIGN_Scenario_Regression.md — the `exposed` cue's `upright` (a man in a fighting position)
-->
# RESUME — behaviors lane: the smoke reds and the four approved fixes (`2026-12-27`)

## §00 — THE TRENCH ASSAULT (`2026-12-30`, handoff [Trench Assault](batches/HANDOFF_Coordinator_To_Behaviors_Trench_Assault.md), scope frozen at `bbf9d12167`)

| | state |
|---|---|
| backend CE-13042 (grenade check counts the earth) · CE-13043 (trench corners as EQS) | ✅ both DONE on backend; merged into behaviors `2026-12-30` |
| stage A — the way in (`b0a340e25`) | ✅ built: `TrenchClearBehavior.cs`, `TrenchClearManeuver` (kind 22), run by `InfantrySquadAttack` after the assault. Design [Trench Fighting §4a](../designs/modern-front/DESIGN_Trench_Fighting.md) |
| stage B — corner by corner (`0f85b6603`) | ✅ built on `TrenchAhead`. §4b. ⛔ not built: junction drill, SkyWatch in the file, the hold facing back |
| rails | `SquadManeuverTests.CE13049_*` (3), red-proved; squad + intent suites 569/569 under the parallel checks |
| ⏳ next | `front-trench-assault` 4/4 (run 1 was stage A only); then the new `front-trench-clear` scenario (a zig-zag trench, defenders round corners); `--smoke` once; the tracker rows CE-13049/CE-13018 |
| 📐 `front-trench-assault` measured `2026-12-30` (live, debug API, sampled every 30 s) | ONE squad assaulting an equal DUG-IN squad over 230 m of open ground: 4 attackers down by ~113 s about 180–200 m out, the rest break contact northward, the one man who reached the trench killed there; 5 dead + the Leader wounded by 425 s. ⇒ rows (2)–(4) are OUTCOME rows (R-3130) and the outcome is realistic. ⏳ **USER DECISION:** reword them, or give the scenario what a real assault has (smoke, a support element, a closer start). Lean: keep it as the outcome scenario and reword (3) to "the attack carries on to the trench or breaks contact under losses" |
| `front-trench-clear` (the drill's proof) | the defence already worn to 3 (Leader, an AR, a rifleman); the file 40 m off the west end |
| ⭐ coordinator STEER [Trench Realism Rows](batches/STEER_Coordinator_To_Behaviors_Trench_Realism_Rows.md) (`2026-12-30`) | row 1 (hold at each corner until its burst) ✅ rows in `front-trench-clear` (`d023053c5`) · row 3 (no friend in a burst's radius) ✅ the grammar's `blast … victims` cue (`0efdf038b`, railed, red-proved) + the row in both scenarios · ⏳ row 2 (an entered man stays inside) needs a per-man "since he entered" cue + an "on top of the trench" test that holds on uneven ground · ⏳ row 4 `front-trench-junction` + the junction drill |
| ✅ CE-13358 the trench sixth sense (`2b7c54daa`) does NOT touch buildings | 📐 `bd-sixth-sense-clear` + `bd-sixth-sense-clear-known` on the tree BEFORE it (`f92406244`, a clean worktree) fail exactly as after it — the same rows, the same times (53.45 s / 30.5 s / 28.8 s): the defender's realism row passes; the OUTCOME "the attacker is down" is red, older than this change (R-3130: noted, not chased) |
| ⚠ noted, not ours | `ScenarioChecksTests.CE2618_*` red on `osm-two-insets-drive` (a timed `do` order; scenario from `42d85e7cf`, CE-5517, 12-28) — predates our change |
| ✅ for behaviors, resolved | backend's NOTE: smoke canary `ua-rpg-window` red — the RPG man never fires a second rocket (not backend's; not bisected) — already reworded in our tree, `945ea9ac4` (the IFV's aimed return fire hits him first), PASS 5/5 |

## §0 — THE LIVE QUEUE (`2026-12-27` evening; the hourly self-wake-up reads THIS first)

⭐⭐⭐ **`2026-12-29` 18:40 — FIRST: THE WHOLE HILL ATTACK** ([HANDOFF](batches/HANDOFF_Coordinator_To_Behaviors_Hill_Attack_Whole.md), R-4457 / R-4458; started `23983f3bc9`) — before S3 row 5. ✅ built + pushed (`9d58d8df79`, `7002620346`; worker `7c3455f253` `f1bfe5df82` `09cd1a305a`): CE-13342 the ridge, CE-13337 peek / turret-down → hull-down (the muscle holds a round the crest masks), CE-13338 lanes, CE-13339 bump smoke, CE-13340 compartments, CE-13341 ballistics — hill-attack §0.6. ✅ **CE-2635** (`30a79bce3f`): the lay starts at turret down, the round 3.5 s after first sight — **`ua-hill-attack` PASSES**. ✅ ④ `va-tank-kill-kinds` PASS, `tut-85c` PASS (golden differs — a warning: the T-72 dies at 5.25 s), hit-location §9c folded. ✅ ② preview.jpg · ✅ ③ `stechovice/hill-attack` PASS (the group green) · ✅ ⑤ stepped hash `ua-hill-attack`: 1,1 STATE EQUAL, 1/4/8 STATE EQUAL · ⏳ **next:** ⑤ stepped hash 1/4/8 on `ua-hill-attack` · ⑥ `--smoke` once, background · then S3 (row 4 leftovers, row 5 CE-13316). Side: tutorial's NOTE (rioters never act — bisected to CE-13312's `protest, riot` in the blast→Drop list, `CivilianBehavior.cs:321`) — being measured against CE-2634.

⭐⭐⭐ **`2026-12-29` 11:10 — THE LANE BUILDS LIVING CITY S3** ([HANDOFF](batches/HANDOFF_Coordinator_To_Behaviors_Living_City_S3.md), R-4456). ⇒ the hourly self-wake-up works from **[STATUS_Behaviors_Living_City_S3](batches/STATUS_Behaviors_Living_City_S3.md)** first; everything below is parked.

⭐⭐⭐ **`2026-12-28` night — THE LANE BUILDS LIVING CITY S1** (user: *"take the living city handoff. work autonomously overnight"*). ⇒ the hourly self-wake-up works from **[STATUS_Behaviors_Living_City_S1](batches/STATUS_Behaviors_Living_City_S1.md)** first; the table below is parked until that queue is done. ⭐ **`2026-12-29` 02:50 — that queue is DONE** (rows 3, 6, 12 ✅; CE-13292 `lc-garage-drive` 5/5). Hand-back SMOKE ✅ 78/78 at `b33aa86f81`. ⇒ the table below RESUMES (Living City S2 is not dispatched to behaviors yet). ⭐ **`2026-12-29` 03:40 — idle — waiting for a handoff:** row 6 (CE-2613) closed not-reproduced; left are row 4 (CE-2611, stopped with a lean — the user's call) and 2e (outcome reds, never blocking, R-3130).

🔒 User, `2026-12-27` evening: *"fix (A). enable hourly wakeup"*. The old wake-up `trig_015daaem4DjxRfaxPRdophn4` was gone (deleted in the app); a new one was created for this session.

| # | row | state / next step |
|---|---|---|
| ✅ **1** | **CE-13206 (A)** — DONE `2026-12-28` (`front-trench-exit` (4) passes; (3) still red) · the trench exit — a man in his bay with a CLIMB waypoint 0.63–0.78 m ahead never begins the climb (`CarKinematicsSystem.TryBeginClimb`: `LinkTraversals.StartReachM` = 0.6 m, and the walker never covers the last 0.1–0.2 m) | 🔒 APPROVED fix: a climb mark just ahead on his path, at his level, within ~1 m, while he makes no progress ⇒ the climb begins from where he stands. Rail red-proved; `front-trench-exit` (baseline today 2 / 4), `-occupy` 4 / 4, `-assault-under-drone`, `lt-trench-climb-out` / `front-trench-move` must not regress. Cross-lane file (FDP toolkit): say so in the commit |
| ✅ **2** | **CE-13206 (B)** paths that WALK up the trench wall (no climb link) | DONE: `NOTE_Behaviors_To_Backend_Trench_Wall_Walk_Paths.md` — a NOTE to backend (navigation / terrain): the probe lines are in the tracker row |
| ✅ **2a′** (CE-2617) | ✅ DONE `2026-12-28`: the `uf-car-shootout` P1 reds were false (the verifier's command-entity eye, fixed `b736e82c0a`); `of-platoon-flank-contact` L1 was a squad left idle in contact between its platoon's orders — the squad SOP now holds (`SquadHold` when idle) under a platoon too; the scenario PASSES in full | ✅ |
| ✅ **2a** (CE-2614) | ⛔ **REALISM, T94** — MEASURED: the clearing stack's exposure ask says hidden while a Red man truly sees them ⇒ no bound. ✅ **APPROVED by the user `2026-12-28` and BUILT** (R-2179: fired on within 5 s, out of cover ⇒ seen; `village-street-mg-flank` PASSES in full; gates A/B: trench ×2 unchanged; `rf-pinned-in-open` same red both ways; `uf-car-shootout` P1 ×2 + `of-platoon-flank-contact` L1 NEW — not the rule (it never applied there), an exposure-ask gap ⇒ CE-2617) — recent fire on him counts as seen — `village-street-mg-flank`: *Blue Squad 1 never wholly in the open > 3 s after 60 s* broken at 189.25 s by Rifleman 3 (assault → ClearBuilding hand-off?) — [NOTE](batches/NOTE_Tutorial_To_Behaviors_T94_Two_Reds.md) (+ `of-platoon-flank-contact` L2: 11.6 s to return fire — judge as realism) | ⏳ NEXT (strict, R-3130) |
| ✅ **2b** | DONE `2026-12-28` (`Execute` reads `FormationFollower` InSlot) · CE-13277 `InFormationTag` read, never written — `JoinFormationExecutor` can never succeed ([NOTE](batches/NOTE_Coordinator_To_Behaviors_InFormationTag_Never_Written.md)) | confirm with a scenario; write the tag at the slot or drop the wait |
| ✅ **2c** (CE-2615) | ⭐ DESIGNED; ✅ `FindHoseStand` BUILT (§6.4); ✅ `Extinguish` BUILT (§6.5, `ff-one-fireman` 4/4, `6d38d9f909`); ✅ `Firefight` BUILT (§6.6, on the engine — deviates from F-3; `ff-crew-puts-out-house` 6/6); ✅ the CALLOUT BUILT (§6.7, `ff-callout` 7/7) — ✅ CE-2615 DONE (F-5 sighting left open) · ⚠ CE-2616 (two catalogue rails red, pre-existing) filed · **HANDOFF aero → behaviors: the firefighting crew and the callout** (user: *"house burns, firetruck comes, firefighters jump out and start spraying"*) — [HANDOFF](batches/HANDOFF_Aero_To_Behaviors_Firefighting_Callout_And_Crew.md) | a feature: design first (what exists is listed there), then build + scenarios |
| ✅ **2d** | DONE `2026-12-28`: decided A; `RoeOf.IsOwnLiftableHold` shared, backend builds its half ([reply](batches/NOTE_Behaviors_To_Backend_Split_Hold_Fire_Decided.md)) · backend's split Hold-fire decision ([NOTE](batches/NOTE_Backend_To_Behaviors_Split_Hold_Fire.md)) | ⭐ take their lean A (one predicate shared with `LiftOwnHold`) |
| ✅ **2f** (CE-2618) | DONE `2026-12-28`: demo stories out of checks.json `do` orders into Trigger entities — 116 scenarios converted + the catalogue rail (opt-out `$doOrdersAreOperatorInputs`); all verified: 105 PASS, 11 reds older than the conversion (A/B on the pre-conversion files) | ⏳ left to their owners: `sr-gun-run` (behaviors — R1 aground, R2 still in the cove) · `zz-ladder-*` / `ar-speedboat-chase` (aero) · `sp-big-land-town-to-town` (the jeep's move fails at 2.25 s) · `audio-footsteps` (windowed only) |
| **2e** | outcome reds, never blocking (R-3130): T104 `mf-no-way-round` · T105 `ua-tank-ammo` + one · T95 `bd-sixth-sense-clear`, `rf-wall-hugger` · ui's `ia-area-defend` 30 m rows · `wreck-blocks-street` charge never bursts · ui's `ts-aggression` (the Bold man never advances — CE-2544's car) | look for a realism defect behind each; reword or fix |
| ✅ **3** | CE-13206 — two men in ONE bay (entities 29 / 21 at 0.1 m) | ⚪ NOT REPRODUCED `2026-12-28` at `4d813e5085`: a live `front-trench-exit` probe sampled all 11 men every ~5 s for 200 s (38 samples) — no two men ever within 0.6 m (a held 0.1 m pair would show). Likely gone with the bay hand-out fix `d93b24116` and the exit changes since; not bisected |
| **4** | **CE-2611** the gunboat aground at the cove's mouth | ⛔ `2026-12-28` the approved TURN-WATER lean built + measured — STOPPED (R-106), reverted: turn water answers and gives 2 clean passes (to 155 s), then the square turn-out off A heads into shallows ~30 m south (aground 265 s; a 3 m/s turn-out: same, 270 s). ⏳ lean in the tracker row: turn inside the end's clear circle (turn-out 10 m, an 8-direction clear test) or ask the turn-out point from the EQS |
| ✅ **5** | `ua-hill-attack` — **CE-2619** | ✅ DONE `2026-12-29`: PASSES 4/4 — the chain was smoke banks thrown at a hidden target · a hide on a friend's spot · CE-2620 (the lost threshold in sim seconds) · a gun refusing OutOfArc on the climb read as done (now it creeps on 3 m). ⏳ left: Tank 1 at health 0 at 52 s in one A/B run (never re-seen) |
| ⚪ **6** | CE-2613 the 0.1 s CoverSearch re-issue churn | ⚪ NOT REPRODUCED `2026-12-29` at `b33aa86f81` (probe: 18 issues in 200 s, each a new answer; the move-failed branch never taken) — closed |

Closed today: CE-3891 (① built; ② withdrawn — the two Berlin tests RETIRED), CE-18071, CE-18059 (behaviors half), CE-2612. ⛔ CE-2611's button-hook (3 forms) and CE-13206's HoldTheArrived exemption were tried and NOT committed — the tracker rows carry the measurements.

🔒 **User, `2026-12-27`, verbatim:** *"Pause hourly wakeup. Approved all 4. Write resumption doc for another session"*
⇒ the hourly self-wake-up (`trig_015daaem4DjxRfaxPRdophn4`, "behaviors self-wake-up") is **DISABLED, not deleted** — ⛔ never delete it; re-enable only
when the user asks. ⭐ The four decisions below are **APPROVED** — build them, one at a time, each to its own scenarios.

Branch `behaviors`, head at writing `3b6e50221` (+ this doc). Read `RULINGS.md` first (RULE ZERO), then this.

## §1 — Build next, in this order (all four approved by the user `2026-12-27`)

| # | item | the approved fix | where | DONE WHEN |
|---|---|---|---|---|
| **1** | **CE-3891 ① the hill attack's empty waves** ([tracker](Blueprint_Issues_Tracker.md)) | split the waves by the **rank among the LIVE tanks** (a stable order by entity index), not `Entity.Index % 2`; **no live tank left ⇒ the attack ends** (Failure), never a spin | `HillAttackCommanderNodes.Action_DispatchWaveWithTargets` (the parity line `(sub.Index % 2) != s.CurrentWave`), `Condition_IsWaveCompleted` (an empty wave answers Success at once) | a rail: four tanks all of one index parity ⇒ two waves of two; the dispatch log no longer shows `attackers=0` churn |
| **2** | **CE-3891 ② the hill attack's baseline** | move `scenarios/tests/hill-attack-close`'s **baseline into defilade** behind the hill from the M1 (a hull-down attack starts from a hidden line) | the scenario (+ `tests/hill-attack`, `showcases/stechovice/hill-attack` — check theirs the same way) | the probe below says NOT seen on the baseline; `hill-attack-close` 3/3 (the tanks fire at an M1; an M1 destroyed; back near the baseline) |
| **3** | **CE-2611 the gunboat's turn at a closed cove end** | ① a **button-hook back along the run's own sailed water** (the alternative ② "end the pass short of the spit" was NOT chosen); a turn-out keeps ≥ `TurnOutMetres` (20 m) of room | `BoatSupportByFireBehavior.LegTarget` / `Leg` (CE-13123) | `sr-gun-run` 5/5 — R1 (never aground) and R2 (never still 20 s) strict |
| **4** | **CE-13206 the trench exit** | when `Order.Move` replaces `Order.Defend`, the defence **stops re-posting** at once; the march's **first leg gathers the men on the EXIT side** (not a wedge round a lead still in the trench) | `SquadDefendBehavior` (the re-post on each re-issue) · `SquadMarchBehavior` (the wedge slots) — ⚠ every squad leaving a position | `front-trench-exit` 4/4; `front-trench-occupy` 4/4 and `front-trench-assault-under-drone` 6/6 stay green |

⭐ After all four: `scripts/scenario-regression.sh --smoke` once (gate row 9), then fold each into its design and the report.

## §2 — The state at writing

| | |
|---|---|
| ✅ `front-trench-occupy` 4/4 · `front-trench-assault-under-drone` 6/6 | fixes of `2026-12-26`: `bf834961e` / `fe843f952` / `cc2ad4b55` the keep-cover rule (`PeekAndFireNodes.KeepsHisCover`, never off his post) · `d93b24116` the bay hand-out posts the ninth man (bays closer than the 2.5 m post spacing filled the 16-post list; a dry end round stopped before the other end) · `0d935ec15` the `exposed` cue's `upright` passes over a man in a fighting position (user: *"firing over the trench lip counts as a firing position"*) · `da1565a3b` a bound's drop issued its 0.3 s blend early · `6e6d6a787` casualty care leaves a POSTED coverer on his post (Stay, not stop-and-suppress) |
| ⛔ `front-trench-exit` 2/4 | row 4 red since the dispatch; row 3 (6 out within 45 s) was **marginal** at the morning hand-back `06936541c` (6 out at 134.5 s of 135 — measured in a worktree) and now 198.5 s. 📐 cause (live probe): the Defend → Move hand-over re-posts every man every ~3 s for ~18 s (90.6 → 106.5 s), the march starts at 108.9 s, and its wedge slots lie on BOTH sides of the trench (B Grenadier → (620, 97), B Rifleman → (596, 98)) — §1 item 4 |
| ⛔ `sr-gun-run` 3/5 | CE-2611 — the square turn-out off the east end is the spit's shallow edge (aground 226.75 s). ⛔ **Tried and reverted (never committed):** the turn-out picked from the pass ask's on-water answers made it WORSE (aground 122 s): the west-end answer was 10 m off the end (the short turn onto the beach), and NO answer lies seaward of the east end ⇒ §1 item 3 |
| ⛔ `tests/hill-attack-close` 1/3 | CE-3891 — 1758 dispatches, 1755 with `attackers=0` (tanks are entities 1, 13, 19 + 1: all odd); 📐 an M1 SEES all four on their baseline from **0.75 s** (the `exposed` cue) and fires from ~13 s; every tank is destroyed ON the baseline (x < 540 at 8 / 14 / 20 / 40 s) — the old 100 m authored eyes (CE-168 now ignores them) hid it ⇒ §1 items 1 + 2 |
| ✅ smoke | **77 / 77** (75 + 2 windowed), 0 VOID, ~63 min, `2026-12-26` 20:42–21:45 — after every B-5 fix |
| lanes | coordinator, unreal-ig, terrain, aero merged hourly to `3b6e50221`. ⛔ **backend and ui NOT merged since `793db402a`**: they conflict in `Hrot/Engine/Hrot.Presentation/Forms/HrotForms.cs` / `DeviceForm.cs`, `CgfNodes.cs` (FollowRoute's `Classes` — keep the union: `Infantry, SecurityForce, LandPlatform, SurfacePlatform, SubsurfacePlatform`), `PLAN_Tutorials.md` and the tracker. The form code is the ui / backend lanes' — merge the mechanical hunks, ask about any real one |
| notes sent | [backend + coordinator: attribute id 505](batches/NOTE_Behaviors_To_Backend_Coordinator_AttributeId_505_Collision.md) — RESOLVED (renumbered 516–518); ⛔ backend's own red left: `TheFourRoutingTablesAgreeTests` ×3, `Cargo.DeRigSeconds` (514) missing from the test's list · [backend: type 217 photo](batches/NOTE_Behaviors_To_Backend_Observer_217_No_Photo.md) — done by backend |
| ids | tracker next free in the behaviors block: **CE-2612** (CE-2611 = the gunboat). Rulings next free: **R-2179** |

## §3 — How each item was measured (reuse, do not re-derive)

| probe | how |
|---|---|
| a man's state in the SCORED run (the live editor run differs) | a probe copy `scenarios/<dir>/zz-probe-*` with temporary `checks.json` rows — `{"on":"field","who":"<name>","path":"FightingPositionOccupant.Depth" / "SimTransform.Position.1" / "Health.Current" / "LocomotionChannel.Status","op":…,"value":…,"after":t,"before":t+0.5}`, or `{"on":"exposed","who":…,"by":…,"before":10}` for "is he seen" — run `dotnet Hrot/Runner/Hrot.ClusterRunner/bin/Debug/net8.0/Hrot.ClusterRunner.dll --mode editor --headless --verify <dir>/zz-probe-x --verify-out <scratch>`; ⛔ delete the copy after |
| who issues a move | a temporary `System.Console.WriteLine("ZZDBG …")` in `LocomotionMoveTo.Issue` (its `source`) and `MoveToExecutor` (start / Arrived) — the verify log carries it (grep the `--verify-out` log, not only stdout); ⛔ revert before any commit |
| a man's journal live | `HROT_DEBUG_API_PORT=8131 … --mode editor --headless --no-wait`, `POST /scenario/load/edit`, wait for the NAMED entity in `/entities` (not `phase: Loaded`), `POST /preview/enter`, `/sim/play`, `/entities/{id}/journal` — ⚠ network ids change after a merge: look the id up by name every run |
| a regression vs a marginal row | the same scenario in a `git worktree` at the older commit (restore + build the runner there) — 📌 that is how row 3 of the trench exit was shown marginal, not regressed |

## §4 — Traps met this session (each cost a run)

| ⛔ | |
|---|---|
| a red-proof that PASSES with the mutant | the rail did not exercise the rule — 📌 three times today: authored params at 0 (`MinRelocateMetres` defaults only inside the node), the position memory zeroed on the first Choose tick, `CommandOrders.Assign` records nothing while the commander has no run (`run == 0`) |
| a rail that does not compile ⇒ the "N passed" line is the OLD binary | read the build output first (📌 `BehaviorNames.Hold` does not exist — a hold is a CombatPosture) |
| a fix that moves the red to another man | each trench red today was a different man and a different cause — probe the NEW breaker before assuming the old cause |
| "keep both" tracker merges double the rows both sides edited | `tracker-counts.py --check`, then keep the done (`[x]`) row, else the longer |
| `scripts/scenario-regression.sh` with `sed '2,$p'` of a probe script | drops the `P=` line ⇒ the probe writes to `/` — keep the variables in the script you run |

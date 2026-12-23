<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the table
-->
# STATUS behaviors — evening 2026-12-22

| item | state |
|---|---|
| CE-13141 the plane's airfield use | ✅ take-off half `2b35bb5e7b`, landing half `38ff475a54` (design §14b, 5 rails red-proved); S7 ✅ S10 ✅, S6 / S9 wait on aero's going home; [note to aero](NOTE_Behaviors_To_Aero_CE13141_Built.md). ⏳ the spot claim waits on aero's CE-13142 |
| CE-13017 trench exit | the blocked-no-progress give-up `2a5e38fdf6` (the climb-on-blocked variant dropped: it sent a man out under fire). front-trench-exit unchanged (1)(3)(4) |
| front-trench-occupy (3) | ⭐ ROOT CAUSE FOUND: bisect ⇒ `33cf9d1ce5` (this lane's CE-13017 merge); A/B ×4 ⇒ NOT the blocked give-up, NOT AdvanceTo MayClimb, NOT NearEnough — **it is `dc08466f0e`, the climb on an unreachable move, for ANY man** (with it off: every row passes). Narrowed to a man IN a fighting position (the climb-out it was for); rails 608/608.  · 📐 re-runs with the narrowing (`f971e13ba7`): ✅ **front-trench-occupy PASSES every row** · ✅ front-trench-move 5/5 · front-trench-exit: ✅ (4) leaves together NOW PASSES, (2) ✅, ❌ (1) 6 in positions by 80 s, ❌ (3) 6 out within 45 s |
| lift ride review (terrain) | answered `ed63ccec4b` |
| canopy handoff | CE-13157 queued; ⛔ CE-13158 brain half WITHDRAWN → CE-13163 ([STEER](STEER_Coordinator_To_Aero_Behaviors_CE13158_Absorbed.md)) — nothing of it was started here |
| heavy drop handoff (CE-13163 squad half, CE-13164, CE-13165) | queued after the running work; depends on aero (C-130, cargo rig, release) and aero's scenario `ab-c130-heavy-drop-raid` |
| CE-13111 / CE-13112 the raid boat wave | ✅ first slice BUILT (`c8aec79b70` + the beach exit). ⭐ **`sr-ship-raid-quiet` PASSES every row**: F1 2 RHIBs at 0.25 s · F2 both beached at 63 s · F3 all 18 men on dry ground at 96 s · R1 nobody swims · F4. The first run had F3 red: the men stood in the shallows — fixed by R-4's beach exit (the squads sent 40 m inland). ⏳ the other raid scenarios (items 7–11), the landing table, the launch rate |
| 21:40 wake-up | merged coordinator, backend, ui, unreal-ig, aero → `4e7acacf8b`, no conflicts. ⭐ aero CLOSED CE-13142 (going home) ⇒ S6 af-sortie / S9 af-divert to re-run after the bisect frees the build; backend: the Paratrooper is ram-air (CE-12043) — steering the ram-air jumpers is behaviors' next (Airborne §10, CE-13157 path) |
| CE-13157 CanopyTeamFlight | ✅ BUILT `1eb9e1d369` (the stick play in route mode; rail red-proved). ab-haho-team / ab-halo-team runs next |
| CE-13164 / CE-13165 heavy drop, the ground plan | ✅ BUILT `0441d8f11c` (Airborne §11.14): `AirborneJump`; a squad play on a platoon HQ PASSED DOWN to its squads (the one relay, `RelayPlay`); AssembleAfterDrop `vehicles` + the de-rig wait; SquadEmbark `vehicles` by fire team, a driver and a gunner each; PlatoonConvoy rides a squad's second vehicle; the scenario drives a route entity (cross-lane, aero's scenario). Rails `CE13164_*`/`CE13165_*` 4/4, six mutants all red; neighbours 522/522 with the parallel checks. ⏳ The scenario's air half was red at 59.5 s (the C-130 below stall, Alpha 9 lost) — aero's `91ec010705` fixes it; re-run after the merge |
| CE-13157 canopy team | ab-haho-team / ab-halo-team red: the men passed waypoint 1 only. ⭐ aero found and fixed the cause (`SquadRide` held the team flight back the whole flight; rail `CE13157_ATeamFlight_GivenWithItsScenario_IsNotHeldBackByTheRide`) — merged `5ac71b43a6`, re-run |
| R8300 red (this lane's) | `CompanyDefend` refused the neutral Defend's `MaxRange` since CE-2585 `d6edd7d65c` — accepted now (unused at the company echelon, like Left / Right) |
| CE-13157 S4 re-run | ✅ every feature row of ab-haho-team passes after aero's SquadRide fix; ⏳ only the 15 m spacing rows — the per-man route offset asked of aero ([note](NOTE_Behaviors_To_Aero_Canopy_Stack_Offset.md)) |
| heavy drop, live | `19f31dd113`: the probe found the `vehicles` GUIDs unresolved (a `[JsonIgnore]` hid them from the load's reference walk) — fixed + rail; F4 reworded (the Landed phase lasts 2 s). Re-run in flight |
| ⭐ heavy drop DONE | `ab-c130-heavy-drop-raid` PASSES every row (1057 s run): F4 194 s · F5 266 / 301 s · F6 301 s · F7 424 / 426 s · F8 427 s · F9 549 s. CE-13164 / CE-13165 closed |
| ⭐ CE-13157 DONE | ab-haho-team PASS (497 s) · ab-halo-team PASS (274 s) · ua-airborne-drop PASS — on the merged tree |
| CE-13120 / CE-13121 the gunboat | ✅ built `628c1f7a79` (SupportAsset.Gunboat, BoatSupportByFire, FindGunboatStation + OnWaterTest); rail red-proved; `sr-call-for-fire` written, to run |
| ⭐ CE-13120 / CE-13121 DONE | `sr-call-for-fire` PASSES every row: mortar 5.6 s → the HQ sends the Swift 11.75 s → its guns fire AT the mortar 12.2 s, from a station on the water, never ashore, never still 90 s. Scenario faults found on the way: the mortar tubes authored at Z 0 on 24 m ground (crews never fired), the spotter with no line of sight to the squad |
| ⭐ airfields | af-sortie 5/5 · af-divert 3/3 PASS with aero's going home — CE-13139 closed |
| parallel safety | `stepped-hash.py --threads 1,4,8 --scenario sr-call-for-fire` → STATE EQUAL (⚠ without `--verify` the script runs the RELEASE runner — pass `--dll` the Debug one on a VM with no Release build) |
| CE-13122 landing fires | ✅ built `a8cfae880f` (the ship's gunboat covers a settled wave, shifts at 200 m by its own sector; a crewman takes his vehicle's sector); `sr-raid-opposed` running |

| ⭐ CE-13122 DONE | `sr-raid-opposed` PASS 11/11 (`85bb90e36b`): the wave's group needed `InertSop` (it pulled the RHIBs back under fire); F6 reworded — the shift (24 s) comes before the Swift's first round (24.15 s, a depth gunner). `sr-ship-raid-quiet` PASS. Merged backend + aero |
| CE-13124 SR-12 holding | the empty boats HOLD 400 m off the beach (`ShipToShore.HoldingPoint`), not back aboard; quiet raid row F5; `sr-river-ambush` (SR-11) written first |
| CE-13124 SR-11 | ✅ `sr-river-ambush` PASS 5/5 on the existing machinery (`fccf0de3d1`): return fire 1.2 s, never still in the reach, the lagoon at 79 s |
| CE-13124 SR-12 holding | the probe: both RHIBs held at (300, 317) — on ONE point ⇒ each boat its own spot 15 m apart (`HoldingSpot`); quiet raid F5 a field row (the `near` cue did not read the wildcard pair) |
| ⛔ DECISION — river column | the one lead-path follow is CarKinem's (road); boats move by `NavalMotionModel` (terrain). Lean: extend the convoy follow to naval motion, cross-lane; ⛔ not a boat breadcrumb follow. Not built — `sr-river-transit` waits |
| ⛔ DECISION — CE-13123 gun run | no `coast` spot is hidden from every station yet seen from a close pass (open beach / sheer cliff). Lean: terrain adds a cove. Deferred |
| ⭐ CE-2599 FIXED (`b6a60449ba`) | front-trench-exit's squad never reached its trench — NOT fire (0 contacts): the defend's centre point lies IN the trench, the march lead's move failed 14.2 m out (outside the 12 m near-enough) and each hand-over ratcheted the squad south; the cover ask round the first man walked it further. Near-enough = area + 6 m; the cover ask keeps only points in the area (DA-110). Row (1) PASS (6 in bays at 22 s; radius 12 → 20, the bays lie 4.5 m apart). occupy 4/4 |
| aero's note | `BoatSupportByFire` declared class "Surface" (the label) — now `SurfacePlatform` (`88dfa66ae6`); the offered-behaviours golden regenerated, purely additive |
| backend's note | `sr-call-for-fire` red at `e2adba90ce` in a clean worktree — ⏳ to re-run on the merged tree |
| CE-13017 leave together | `a952fb030e`: a march from a trench sends its men out over the lip facing the objective first (through `OrderFor`), the rest hold; row (3) 192 s → 144 s. Probe: 4 of 9 climbs blocked by mates and held (CE-2537) ⇒ the out orders are re-sent every 3 s, the wait 18 s — running |
| merges | coordinator, ui, backend, aero (tracker conflict: both sides appended) — no project changes |
| CE-13017 climb-out | `f64ce02703`: each man his own spot on the lip, the climb re-sent every 3 s. exit (1)(2) PASS, (3) 142 s, (4) red — four men's climbs fail with no step taken from their bays ⇒ ⏭ the climb links (VT-4) reach every bay? (nav, with backend). move 5/5 · occupy 4/4 |
| backend's red | `sr-call-for-fire` PASS 10/10 and `sr-raid-opposed` PASS 11/11 on the merged tree — backend measured `e2adba90ce`, which lacks the scenario fix `acce08c11f` ([note](NOTE_Behaviors_To_Backend_Call_For_Fire_Green.md)) |
| ⭐ CE-13123 test ground | user: "maybe you can do it yourself" — a COVE on `coast` (`da02d2adfa`, cross-lane CoastSynth): the cove's gunner is seen from no water ≥ 300 m — BoatSupportByFire fails at once there. [note to terrain](NOTE_Behaviors_To_Terrain_Coast_Cove.md). `sr-gun-run` written first, red until the pass |
| ⭐ CE-13124 river column | user approved: the road convoy's follow serves boats (`NavalMotionModel.Column`; `ConvoyFollowSystem` takes boat followers; a boat lead capped). Rail red-proved, 47 boat/convoy rails; `sr-river-transit` PASS 6/6; `cv-blocked-road` PASS 10/10. Found: an operator order's `@key` link is never resolved — CE-2600 filed with a lean |

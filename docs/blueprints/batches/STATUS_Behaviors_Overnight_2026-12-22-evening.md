<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the table
-->
# STATUS behaviors — evening 2026-12-22

| item | state |
|---|---|
| CE-13141 the plane's airfield use | ✅ take-off half `2b35bb5e7b`, landing half `38ff475a54` (design §14b, 5 rails red-proved); S7 ✅ S10 ✅, S6 / S9 wait on aero's going home; [note to aero](NOTE_Behaviors_To_Aero_CE13141_Built.md). ⏳ the spot claim waits on aero's CE-13142 |
| CE-13017 trench exit | the blocked-no-progress give-up `2a5e38fdf6` (the climb-on-blocked variant dropped: it sent a man out under fire). front-trench-exit unchanged (1)(3)(4) |
| ⚠ front-trench-occupy (3) | RED at 81.5 s. 📐 A/B: red without the blocked change AND without the AdvanceTo climb (`129c5ba584`) ⇒ neither. 📐 probe: the A Rifleman starts 24 m south of the trench (616, 76) and NEVER reaches it — his decision flips option 3 ↔ 6 (CombatPosture ↔ CoverSearch) about every 5 s, each flip a few metres to a cover point on the open ground (627, 77); at 83 s he starts across and is crouched in sight > 5 s. Passed at 10:40 (`61d67656c1`) ⇒ bisect over the 67 first-parent commits running (scratch worktree) · 📐 BISECT (first-parent, 61d67656c1..25df00ca13): first bad = `33cf9d1ce5` (behaviors merged into coordinator) — its behaviour code is this lane's CE-13017 work: `1e46de7651` (the march lead NearEnough), `dc08466f0e` (climb on unreachable), `129c5ba584` (AdvanceTo MayClimb — A/B'd: not it). A/B of NearEnough next |
| lift ride review (terrain) | answered `ed63ccec4b` |
| canopy handoff | CE-13157 queued; ⛔ CE-13158 brain half WITHDRAWN → CE-13163 ([STEER](STEER_Coordinator_To_Aero_Behaviors_CE13158_Absorbed.md)) — nothing of it was started here |
| heavy drop handoff (CE-13163 squad half, CE-13164, CE-13165) | queued after the running work; depends on aero (C-130, cargo rig, release) and aero's scenario `ab-c130-heavy-drop-raid` |
| CE-13111 / CE-13112 the raid boat wave | ✅ first slice BUILT (`c8aec79b70` + the beach exit). ⭐ **`sr-ship-raid-quiet` PASSES every row**: F1 2 RHIBs at 0.25 s · F2 both beached at 63 s · F3 all 18 men on dry ground at 96 s · R1 nobody swims · F4. The first run had F3 red: the men stood in the shallows — fixed by R-4's beach exit (the squads sent 40 m inland). ⏳ the other raid scenarios (items 7–11), the landing table, the launch rate |
| 21:40 wake-up | merged coordinator, backend, ui, unreal-ig, aero → `4e7acacf8b`, no conflicts. ⭐ aero CLOSED CE-13142 (going home) ⇒ S6 af-sortie / S9 af-divert to re-run after the bisect frees the build; backend: the Paratrooper is ram-air (CE-12043) — steering the ram-air jumpers is behaviors' next (Airborne §10, CE-13157 path) |

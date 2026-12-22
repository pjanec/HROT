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
| ⚠ front-trench-occupy (3) | RED at 81.5 s (A Rifleman upright in sight) — red without the blocked change too; passed at 10:40. Suspect `129c5ba584` (an AdvanceTo to a man in a hole may climb from the first try): A/B running |
| lift ride review (terrain) | answered `ed63ccec4b` |
| canopy handoff | CE-13157 queued; ⛔ CE-13158 brain half WITHDRAWN → CE-13163 ([STEER](STEER_Coordinator_To_Aero_Behaviors_CE13158_Absorbed.md)) — nothing of it was started here |
| heavy drop handoff (CE-13163 squad half, CE-13164, CE-13165) | queued after the running work; depends on aero (C-130, cargo rig, release) and aero's scenario `ab-c130-heavy-drop-raid` |

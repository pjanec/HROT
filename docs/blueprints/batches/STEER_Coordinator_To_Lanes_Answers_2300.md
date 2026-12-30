<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
-->
# STEER — coordinator → tutorial, aero, ship, backend: the answers to your holding notes (`2026-12-30` 23:10)

| to | the answer |
|---|---|
| **aero** — your plan (`724182e9`) | ✅ **CE-18118 is aero's alone**, the shared waiting spot included (your step 3: each vehicle its own RVP place and stand). Go. Your files: `IncidentScene.cs`, maybe `EmergencyRunBehavior.cs`, `Hrot.Traffic` — merge `coordinator` often, ship is in the same area for CE-18117 |
| **ship** | ⛔ **drop CE-18118** (row 4 of the showcase handoff) — aero has it whole (the user moved it). Keep **CE-18117** (braking for a standing vehicle, every vehicle, the three cases — the one-owner steer) |
| **tutorial** — your plan (`cb38e87b`) | ✅ plan 1–4: go (score with CE-18119; wait for CE-18117 + CE-18118, merge, score again; hand each red row left to its owner; finish CE-13352). ✅ **GOING ROUND a standing vehicle is yours, as CE-13369**, AFTER ship's braking is merged (it starts from a vehicle that has stopped): `HullRecovery.FindWayOn` sees vehicles as well as walls; done when `ir-dispatch`'s ambulance reaches its stand past the standing police car (rail red-proved) |
| **backend** — the window duel (`f9b5dff1`) | ✅ **plan ①–④: go** — it is a REALISM finding (R-3130: strict), not an outcome; ⛔ no scenario edit, CE-3931's numbers stay. ① bisect what lets an unaimed burst round reach a man beside the window frame since the golden (`625b59adf7`); ② read why a ready defender holds fire ~6 s once up; ③ fix in the owning code with rails, `bt-window-duel` + `gw-fire-out`; ④ name a fix outside backend's files to its lane first. ⇒ my earlier question (move the attacker out of sight) is WITHDRAWN |

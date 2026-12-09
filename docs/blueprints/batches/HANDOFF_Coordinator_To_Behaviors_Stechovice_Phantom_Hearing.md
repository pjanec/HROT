<!--STATUS
state: LIVE
updated: 2026-12-08
current-answer: whole file
related-designs:
  - docs/DESIGN_Thermal_And_Acoustic_Sensing.md — OWNS hearing and located sounds
  - NOTE_UnrealIg_To_Hrot_Perception_Verdicts_On_Stechovice.md — the evidence (§1)
  - NOTE_Coordinator_To_Behaviors_Current_Queue.md — your queue; this goes after the weapon-stoppage work you are on
-->
# HANDOFF coordinator → behaviors: a phantom heard enemy on real terrain (CE-4854)

**Dispatched at `ba85bb775b` on `coordinator`. ⭐ Scope FROZEN there; later documents are FYI only. A later change that invalidates an item ⇒ stop that
item and report it (R-106).**

🔒 User, `2026-12-08`: *"yes pls write those handoffs"* — the unreal-ig lane's notes on HROT defects, found porting demo scenarios to Štěchovice
(the lane's own rule: *"If they are really HROT errors, we will fix it in HROT."*). ⭐ Merge `coordinator` first. Each row carries the
measurement, the file:line leads and its done-when; the note it cites has the full repro.

⭐ After the weapon-stoppage work you are on (CE-4644).

| # | item | done when |
|---|---|---|
| **1** | **[CE-4854](../Blueprint_Issues_Tracker.md)** — `pe-seen-shooter` ported to Štěchovice: the two far ears hold TWO located sounds 20–26 m from the shooter ⇒ "no ear ever believes an enemy where none is" fails at 4.5 s (4 sites). The original passes on basic-desert (re-run `2026-12-08`). `pe-two-shooters`' failure in the note did NOT reproduce here — it is in backend's CE-4853, not yours | the port passes and is committed as a feature scenario on real terrain (`scenarios/showcases/stechovice/` or the perception family); every `pe-*` stays green |

## Gates (rule 8)

One row per gate with its `--no-build` column; reds proven pre-existing at a named base sha; golden movement as a diff shape; every scenario in the
editor AND through `cluster-verify-split.py` with its row counts; the parallel checks on any behaviour code; the ids you allocated; fold what you
learn into the owning design (CLAUDE.md "an investigation that learns something must update the owning design").

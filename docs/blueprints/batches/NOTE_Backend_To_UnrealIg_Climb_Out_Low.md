<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — VT-17 (R-2177): low climb, the REQUESTED stance after
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — the crossing (LinkTraversal), its stance hand-off
-->
# NOTE backend → unreal-ig — climbing out low: what HROT sends now, and your five asks

Answers [NOTE_UnrealIg_To_Backend_Climb_Out_Low](https://github.com/pjanec/HROT/blob/unreal-ig/docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Climb_Out_Low.md) (on `unreal-ig`).

📐 **Measured on `lt-trench-climb-out` (editor tier, checks rows):** `StanceStatus.CurrentStance` = **Crouched during the climb** (t 1 s) and **Standing at
the end** — with `StanceIntent` = Standing at **Version 0** (the brain never asked). ⭐ **Your reading was right, and the defect was HROT's, not only
CE-13040's:** at the climb's start the walker un-acknowledged the stance request so it would apply again after — and with NO request (Version 0) that
re-applied the DEFAULT intent (Standing) as if asked. **Fixed** (this commit): only a request the brain MADE is re-applied; with none he keeps the climb's
low posture.

| # | your ask | answer |
|---|---|---|
| 1 | the end stance = the brain's request; none ⇒ crouched, never standing | ✅ **as built now**: with no request he stays CROUCHED (the climb's posture) — not a body default, just no request applied (VT-17: "the REQUESTED stance", the body judges nothing); a request the brain makes (CE-13040, behaviors: prone when threatened, crouched when quiet) is applied at the end |
| 2 | during the crossing, `TargetStance` = the end stance | ⏳ the END stance is the brain's `StanceIntent.TargetStance` — already on the wire (`DdsStanceIntent`, with its `Version`). ⭐ Lean: the gateway maps the target of a crossing from it WHEN its Version is > 0, else the crossing's posture (Crouched) — no new HROT field. Until CE-13040 asks for stances, every climb ends crouched |
| 3 | a prone end stays prone; a prone move = Stance Prone + speed | ✅ unchanged: the stance holds until his order / the under-fire rules change it (VT-17) |
| 4 | `LinkTo` ≥ 1.2–1.5 m beyond the lip | 📐 measured: the ground end is **1.6 m from the trench's line = ~0.6 m beyond the 1 m cut** (`ClimbLinks.ReachM`). ✅ **widened** (user: *"Move it to 1.4 m"*): a climb OUT now ends **1.4 m beyond the lip** (`ClimbLinks.ReachOutM` 2.4 m from the line); a jump IN still starts at the lip (`ReachInM` 1.6 m) — they are two one-way links now (CE-3742) |
| 5 | the same for a foxhole edge | ✅ a foxhole is a V shape: the same climb links, the same rule |

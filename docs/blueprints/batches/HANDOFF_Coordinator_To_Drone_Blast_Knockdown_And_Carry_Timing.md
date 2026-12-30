<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the rows table
related-designs:
  - docs/DESIGN_Injury_States.md — §10 OWNS the knockdown (HitShock HS-1…HS-8, EffectState.KnockedDownUntil)
  - docs/DESIGN_Entity_Interactions.md — §7.4.10 OWNS CarryCasualty (walk to him, take him, bring him, put him down; CarryLoad slows the carrier)
  - docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Blast_Knockdown.md — the IG's measured ask ①
  - docs/blueprints/batches/NOTE_UnrealIg_To_Backend_Carry_And_GetUp_Timing.md — the IG's measured ask ②
-->
# HANDOFF — coordinator → drone: unreal-ig's two notes — a blast knocks men down; the carry and the get-up take the time the animations take (`2026-12-30`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only. ⭐ After CE-13364's report and the merge NOTE.

🔒 User, `2026-12-30`: *"yes, give both notes to drone"* (both were addressed to backend, which is on CE-15042). ⭐ The notes are the spec — read them; every number there
is measured on the clips.

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13367** — a BLAST knocks down the men it does not kill | note ①: today `AreaEffectSystem` knocks down only for the non-lethal warheads; an HE survivor is hurt or untouched. ⭐ an HE burst knocks down the men it does not kill, inside a radius of the warhead, for a time longer the closer — through the existing `HitEffect.Push` → `EffectState.KnockedDownUntil` (`Effects.Apply`), assessed where the burst's damage to persons is. ⛔ no new mechanism | rails red-proved (inside the radius ⇒ down for a closer-is-longer time; beyond it ⇒ not; the dead are not knocked down); a REALISM row in an existing blast scenario (`ir-blast-civilians` or `ir-ram-then-blast`): the survivors near the blast are down for a few seconds and then up; the design (Injury States §10) updated |
| 2 | **CE-13368** — the carry and the get-up take their time | note ② A–H: **pick-up 4.4 s** standing still (roles switch at its start) · where he stops: the casualty **1.2 m ahead, 0.55 m right, across, head to the right** · **carrying ≈ 0.9 m/s** (≤ 1.2) · **put-down 6.6 s** standing still, at the same spot geometry · a SHOCK knockdown (a blast, a round's hit shock) lasts **≥ 5.0 s including the rise**, then **2.6 s** `StunnedUntil` (slow, no aimed fire) · short knockdowns (a jolt, a bite) stay short. ⛔ no new field (the IG's lean G) | rails per number (red-proved); `tests/ce15035-carry-authored` reads the new timings; the carrying scenarios still pass — `ir-fire-rescue`, `ir-incident-medics` (police first aid carry), `ir-triage-transport` — their TIMING rows reworded where the slower carry moves them (R-3130: realism, not the old ending — say each); Entity Interactions §7.4.10 + Injury States §10 updated |

⚠ Stretcher carries (two medics) are NOT these numbers — note ② is the one-man carry in the arms; leave the stretcher as built unless a clip says otherwise.
⭐ Report with the gate contract (CLAUDE.md) and the SMOKE row.

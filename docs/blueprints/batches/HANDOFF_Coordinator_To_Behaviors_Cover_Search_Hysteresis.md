<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — the defenders' fighting positions (CE-13206)
  - ../../OVERVIEW_Behaviour_Building_Blocks.md — cover search, EQS (update its box when this lands)
  - REPORT_Behaviors_Smoke_Reds.md — your B-5 measurement (on `behaviors`, `9b54285d1`)
-->
# HANDOFF coordinator → behaviors: B-5 — hysteresis on the cover search (CE-13206, R-4444)

Dispatched at `839fc93ced` (coordinator, which now holds `behaviors` and `backend`). Scope frozen at the dispatch sha.
🔒 User, `2026-12-26`, on your lean ①: *"Yes"*.

**What you measured:** a trench defender's cover search re-runs every 3–6 s and moves him 1–2 m along the trench — stood 0.6 s, a 3 m crouched move of
4 s — exposed in enemy sight each time. ⛔ Realism (R-3130): a soldier in a good position holds it.

**Build:** your lean ① — he KEEPS his current cover unless a candidate is clearly better (a margin on the score, not a tie-break) AND more than a few
metres off; ⭐ a man with NO cover yet is unchanged. ⭐ Design step 1 (yours): name the margin and the distance and where they live (a `const` with its
reason, or the SOP's parameter if it already has one), in the owning design — the proven solution for this class is *commitment / hysteresis on a
re-evaluated choice*; say why its numbers fit here.

| gate | |
|---|---|
| the three scenarios | `front-trench-occupy` · `front-trench-assault-under-drone` · `front-trench-exit` — the *no defender upright in enemy sight for 5 s* rows green (slow: one run each, background) |
| the feature's own rails | the cover-search suite, a new rail red-proved: a defender in good cover does not move for a marginally better spot |
| parallel checks | `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` + `HROT_WORLD_GUARD=1` on the new rail (the remembered cover is the man's OWN state) |
| ⭐ row 9 | `scripts/scenario-regression.sh --smoke` once before the hand-back |
| the map | `OVERVIEW_Behaviour_Building_Blocks.md`'s cover box says it holds cover now |

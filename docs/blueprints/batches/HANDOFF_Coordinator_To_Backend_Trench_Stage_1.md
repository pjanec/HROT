<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the rows table
related-designs:
  - docs/designs/modern-front/DESIGN_Trench_Fighting.md — §12 stage 1 (CE-13042, CE-13043), §3 classes, R-2 / R-3 / R-4 / R-8 of the review
  - docs/designs/modern-front/DESIGN_Earthworks_V_Trench.md — the V trench these answer about
-->
# HANDOFF — coordinator → backend: trench fighting stage 1 — the two pieces the trench assault waits for (`2026-12-29`, R-4412…R-4415)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha; documents that change after it are FYI only.

🔒 User, `2026-12-29`: *"I cannot find the trench clearing scenario. Is there any?"* → *"yes, give trench assault to behaviors"*. ⭐ The design's stage 2
(behaviors' `TrenchClear`, CE-13049) needs exactly these two first (Trench Fighting §12: *"Stage 1 is small and is the only thing behaviors waits for"*).
⭐ FIRST, before anything else on your queue — behaviors starts its parts in parallel.

| # | row | what (Trench Fighting §12) | done when |
|---|---|---|---|
| 1 | **CE-13042** — the grenade check counts the earth | `GrenadeRules.Hurts` adds the terrain shadow (R-4): the trench earth shields a man round a bend — else every corner grenade is vetoed by the friend-in-radius rule | rail: a thrower 3 m from a bend may throw round it (red-proved) |
| 2 | **CE-13043** — trench corners as EQS answers | `TrenchSections` + cover kinds TrenchCorner / TrenchJunction / TrenchEnd / BunkerDoor; EQS `TrenchAhead`, `TrenchCornersNear`, `TrenchDistance`; the leg heading in `SignatureToken`, nearest-first score (TF-1′, R-2, R-3, R-8) | rails over the V trench of `front-trench-assault` / `city-battle`; ⭐ a NOTE to behaviors the moment each lands |

⭐ CE-2630 (the blast repeatability) stays stopped on your lean until the user decides. Report with the gate contract (CLAUDE.md) and the SMOKE row.

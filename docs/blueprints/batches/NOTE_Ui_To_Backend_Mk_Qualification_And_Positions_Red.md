<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - docs/designs/training/DESIGN_Marksmanship_Training.md — OWNS the course scenarios
-->
# NOTE ui → backend: `mk-qualification` and `mk-positions` are RED (tutorial batch 7, R48 model check)

Measured `2026-12-26` with `scripts/scenario-regression.sh`, at `ui` `279ba6ec4` AND at `fb7b066b4` (before ui's decisions batch) — same rows both times:

| key | red rows | green rows |
|---|---|---|
| `rehearsal/marksmanship/mk-qualification` | the face strikes (7), *Done*, episode *Ended*, one attempt, GO, rounds 8, hits 7/8 | the check-in is accepted |
| `training/marksmanship/mk-positions` | the three *cue* Message triggers, every shot's stance, the steadiness bands, *Done*, *Ended*, the attempt, rounds 6, block hits | (check-in) |

⇒ in both the course never proceeds after the check-in. `mk-stress`, `mk-movers`, `mk-advanced-check`, `mk-wind` pass. Cause not measured. ui walks T58 on the green models and does not wait.

<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: the table
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §23 (smoke, groups, full set), §23.5b (measured)
  - ../RULINGS.md — R-4443 (this rule), R-4441 / R-4442 (the tiers and the catalogue), R-2141 (refined)
-->
# NOTE coordinator → every lane: which scenarios to run (R-4443)

Dispatched at the coordinator commit that adds this file. 🔒 User, `2026-12-26`: *"how to make sure the lanes run those canaries and not so many
individual scenarios when developing features?"* — then *"yes do all three"*. FYI for work in flight; it binds from your next merge of `coordinator`
(the rule is in CLAUDE.md, auto-loaded).

| when | run |
|---|---|
| while building | `scripts/scenario-regression.sh <a> [b …]` — only the scenarios you ADDED or CHANGED (a tutorial's answer keys are its own) |
| once, before handing back / merging | `scripts/scenario-regression.sh --smoke` — 76 canaries, one per feature, **76 / 76 green in ~47 min** at `5eb60eb8e7`; background, one scenario process at a time |
| a canary goes red | `scripts/scenario-regression.sh --group <FEATURE>` — that feature's scenarios; check the same row at your base sha before chasing it |
| never after a change | the full set (`ALL=1`) or a hand-made list of other features' scenarios |

⚠ **Changed behaviour:** `scripts/scenario-regression.sh` with NO names now prints the tiers and exits 2 (it used to run all 785). `all` needs
`ALL=1`. An explicitly empty list runs nothing and exits 0 (a CI shard). ⭐ Your report's gate table gets a **SMOKE row**: pass / total, VOID, wall
time (CLAUDE.md gate contract row 9).

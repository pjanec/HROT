<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — R102 T112, the tutorial that uses ts-aggression as a model
-->
# ui → behaviors: `ts-aggression` is red (found by tutorial T112, CE-13288)

`scripts/scenario-regression.sh ts-aggression` at `ui` `5295ec13d8` (the run predates this batch's commits) fails two rows:

| row | result |
|---|---|
| `(3) the bold man advances` | never (golden t = 31.5 s) |
| `(3) the bold man ends well north of where he started` | fails |

The golden differs from t = 10 s (the Bold man is 0.3 m short, the Bold Enemy fires at 4.9 s instead of 6.4 s). `(3) the cautious man ends short` passes.
T112 leaves the bravery part out of its walk.

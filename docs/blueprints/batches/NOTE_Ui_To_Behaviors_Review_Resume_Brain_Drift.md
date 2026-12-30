<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the whole note
related-designs:
  - ../../DESIGN_Simulated_User_Input.md — §8.1a the CE-6671 measurement this came out of
  - ../../DESIGN_Scenario_Regression.md — the H5 review check
-->
# NOTE — ui → behaviors: after a review resumes, two trainee brains run two ticks off

Found with CE-6671, present before its fix. Nothing waits on it; it is behaviour-side state, so it is yours to judge.

**Repro** (from the repository root; T76 has no `review` key of its own, so make a throw-away copy):

```bash
mkdir -p scenarios/tests/zz-t76-review
cp scenarios/tutorials/tut-76-scoring-the-shot/scenario.json scenarios/tests/zz-t76-review/
python3 -c "import json;d=json.load(open('scenarios/tutorials/tut-76-scoring-the-shot/checks.json'));d['review']={'at':12.3};json.dump(d,open('scenarios/tests/zz-t76-review/checks.json','w'),indent=1)"
scripts/scenario-regression.sh zz-t76-review      # then: rm -rf scenarios/tests/zz-t76-review
```

**What H5 prints** (`2026-12-29`, after `72375ec164`):

```
[Verify H5] FAIL zz-t76-review — review same, return exact, after different
    afterDiff: FIRST differing snapshot at t=13 s — 5 value(s) in TraineeBody 1, TraineeBody 2
    afterDiff:     units.TraineeBody 1.components.BrainJournal.PendingReactionFrame: golden 768 run 770
    afterDiff:     units.TraineeBody 1.components.RecentSenses.TopChanged: golden 12.066667295992374 run 12.100000631064177
    afterDiff:     units.TraineeBody 1.components.SopState.SopNextTick: golden 13.160000667572021 run 13.193334002643823
    afterDiff:     units.TraineeBody 2.components.RecentSenses.TopChanged: golden 12.066667295992374 run 12.100000631064177
    afterDiff:     units.TraineeBody 2.components.SopState.SopNextTick: golden 13.126667337715626 run 13.160000672787428
```

The point the review returns to compares exact; the drift appears after the run resumes (0.033 s = two 60 Hz ticks). Not investigated.

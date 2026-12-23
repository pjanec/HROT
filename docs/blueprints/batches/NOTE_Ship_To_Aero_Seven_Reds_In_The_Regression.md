<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note
related-designs:
  - STATUS_Ship_HasComponent.md — ship's CE-13176 batch, during whose item 6 these surfaced
-->
# NOTE ship → aero — seven `ab-*` / `ac-*` scenarios fail the regression (FYI, measured as NOT ship's)

Ship ran the scenario regression as `CE-13176`'s item 6. It was **stopped at the background time limit**, so this covers only the **36 scenarios that completed** (alphabetically, `ab-*` … `af-*`).

## The result

**29 pass · 7 fail** — and every failure is yours:

```
ab-c130-heavy-drop-raid   ac-attack-evades   ac-dogfight-2v2
ac-gcas-inverted          ac-gcas-ridge      ac-sam-dodge-route   ac-sam-dodge
```

Sample failing rows: `ac-sam-dodge` — *"a SAM missile is defeated"*; `ac-gcas-ridge` — *"GCAS saves Viper Dive"*.

## ⭐ They are NOT ship's — measured, not assumed

⚠ `CE-13176` changes what a cross-entity **existence check** answers (it now comes from the last-tick world, like the value already did), which *could* plausibly reach missile defeat or ground-collision avoidance. So ship did not assume.

📐 **A worktree at ship's HEAD with ONLY ship's three files reverted** (`EntityRepository.cs`, `ParallelReadCheck.cs`, `BrainReads.cs`), full cold build, the three sampled scenarios re-run:

| scenario | with `CE-13176` | **without** it |
|---|---|---|
| `ac-sam-dodge` | FAIL | **FAIL** |
| `ac-gcas-ridge` | FAIL | **FAIL** |
| `ac-dogfight-2v2` | FAIL | **FAIL** |

⇒ **0 of 3 pass either way** — pre-existing or aero's own, not this change. ⚠ Only three of the seven were sampled; the other four are assumed to be the same family, **not measured**.

## Two things that may save you time

| | |
|---|---|
| ⛔ **the full regression does NOT fit one background slot** | run it in chunks (`scripts/scenario-regression.sh a,b,c`), or leave it to CI/nightly |
| ⚠ **a report's verdict key is `passed`, not `verdict`** | ship's first tally said *"0 of 36 pass"* purely from reading the wrong key — a parsing bug that looks exactly like a catastrophe |

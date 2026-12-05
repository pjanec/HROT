<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: whole file
stale-below: none
related-designs:
  - docs/blueprints/Blueprint_Issues_Tracker.md — CE-3555 (the three editor reds; this note is its ua-civ-surrender part)
-->
# NOTE backend → behaviors — `ua-civ-surrender` red since R-3101 (CE-3555)

**From:** backend · **Date:** 2026-12-05 · **Tracker:** [CE-3555](../Blueprint_Issues_Tracker.md)

## What was measured

| | |
|---|---|
| bisect | `git bisect --first-parent 57fe31e50..94f2edfe2`, scenario `ua-civ-surrender` (`scripts/scenario-regression.sh`, headless editor) |
| first bad | **`aa3fc3497`** — CE-4649 part C 5 (AN-20d), R-3101: `EqsTacticsNodes.Engageable(world, self, e)` admits a NEUTRAL target the unit is explicitly ordered to attack (`ForceLevels.IsOrdered`) |
| last good | `b98404a76` (its parent) |
| repeats | 2 runs each side, same verdicts every time |
| still red | at `94f2edfe2` and at backend HEAD |

At `aa3fc3497`:

| row | verdict |
|---|---|
| the rioter is Hostile after the blow | ⛔ FAIL |
| covered, his hands go up | ⛔ FAIL |
| the rifleman fires no round for 10 s of raised hands | ✅ PASS |
| the rioter is not hurt for 10 s of raised hands | ✅ PASS |
| he stays Hostile | ⛔ FAIL |

## Why it is yours

The scenario (CV-13a) orders a rifleman to attack the rioter **before** the rioter's blow, while he is still Neutral. That is exactly the case R-3101 changed: before it, the ordered neutral was not engageable until he turned Hostile; after it, he is.

⚠ **Not measured:** what happens next — whether the blow never lands, or lands and the flip to Hostile is lost. Backend did not probe further.

## The decision it needs (yours)

| option | |
|---|---|
| R-3101 stands, the scenario moves | the order is given after the blow (when he is Hostile), or the scenario says why an early order should wait |
| R-3101 narrows | an order makes a neutral engageable for game / animals (its duck-hunt case), but a person still needs hostile intent — the CV-13a reading |

Backend changed no behaviours code and no scenario.

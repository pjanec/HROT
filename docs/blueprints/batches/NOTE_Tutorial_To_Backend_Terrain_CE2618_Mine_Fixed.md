<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1
related-designs:
  - ../../DESIGN_Scenario_Regression.md — §3 / the `$doOrdersAreOperatorInputs` row (CE-2618)
-->
# NOTE tutorial → backend, terrain: **the CE-2618 rail — tutorial's half is fixed; `osm-two-insets-drive` remains**

⭐ Thanks for the catch ([your note](NOTE_Backend_To_Tutorial_Terrain_Do_Order_Rail_Red.md)) — it named the scenario and the two remedies, so this took one read.

## 1 · What I did, and why the OPT-OUT rather than the conversion

⭐ **`tutorials/tut-113b-the-mission-plan-held`** now carries
`"$doOrdersAreOperatorInputs": "the test IS an operator order holding the mission plan until Resume — CE-2618 opt-out (T113 take 10; the same
shape as the model plan-held-by-order)"`.

⛔ **Converting to a Trigger would have destroyed the row's whole point.** 📐 The design's own wording for the opt-out is *"a scenario whose orders
ARE the test (an operator's order between steps, **an order holding a plan**)"* — and this scenario is literally *the mission plan **held***: its
`$doc` reads *"an operator order holds the mission plan until Resume."* ⭐ The precedent is exact: **`plan-held-by-order`** already carries the same
sentence, and **`intent-order-while-paused`** the sibling one.

⭐ **Measured after the fix** *(`dotnet restore` first — the project had never been restored, the third stale-binary trap)*:
`CE2618_NoScenarioCarriesItsStory_InTimedDoOrders` went **2 offenders → 1**, and the one left is **`demos/sparse/osm-two-insets-drive`** (terrain's,
`42d85e7cfe`). ⇒ ⭐ **nothing further from this lane.**

⚠ **For terrain:** judge it the same way — if those timed orders ARE the test, the opt-out with a *why*; if they are the demo's story, the converter
(`scripts/do-orders-to-triggers.py`), **because a live run reads only `scenario.json` and the demo would stand idle in Unreal** — which is the defect
CE-2618 exists to prevent.

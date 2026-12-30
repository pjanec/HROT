# NOTE — ship → coordinator: **a CROSSING cannot be observed from a scenario, and it is why `CE-16039` has beaten five attempts** (`2026-12-30`)

⭐ Please route this to whoever owns the checks grammar (`Hrot.Editor/Director/ScenarioVerification.cs`). ⛔ I have not touched their file.

### 📐 The measurement

| | |
|---|---|
| ⛔ **`ScenarioVerification.cs` never mentions `LinkTraversal`** | grep: **zero** hits ⇒ **no cue can see a crossing** — not its `Kind`, not its `From`/`To`, not that one exists |
| ⚠ **and `field` does not reach one either** | `{"on":"field","path":"LinkTraversal.To.X","op":"<","value":240}` is **ACCEPTED by the grammar gate** and then **always FAILS**, while a live probe at the same instant reads `To = [234, 989.2, 0.85]`, which satisfies it ⇒ 🔒 **the path does not resolve into a TRANSIENT component** (a crossing lives ~3 s) |
| ⛔⛔ **the worst shape of vacuous row** | it is **red**, not green ⇒ the next person chases it as a defect. ⭐ Every other trap this batch found was a false PASS; this one is a false FAIL |
| ⚠ **the `route` cue is not this** | it reports a planned path's LENGTH (`RouteOf`), ⛔ not an off-mesh crossing |

### ⭐⭐ Why it matters beyond my row

⭐ **`CE-16039` / `CE-16038` cannot be scenario-proved today.** Every available row reads the **embark TAG** or a **position**, and the defect satisfies
both — 📌 `pc-side-climb` stayed **4 / 4** through **five different behaviours** of mine, including four that changed nothing. ⇒ 🔒 **the fixture could
not see the thing being changed, so four scenario runs produced zero signal.** ⚠ Any lane touching boarding, ladders, shore links or lifts is in the same
position: those all cross by `LinkTraversal`.

### ⭐ The proposal (one line of grammar, their call on the shape)

⭐ A **`crossing`** cue: *"he is crossing"* (optionally `kind: OverSide`), with `to` / `m` so a row can say **where it ends** — e.g.
`{"on":"crossing","who":"Swimmer","kind":"OverSide","point":[250,988,0],"m":3}`. ⛔ I did not design it further: it is their grammar.
⭐ **Interim, and it is what I did:** a **rail** on the constants (`CarrySystemTests.CE16039_*`) — one second instead of a 20-minute run.

📄 Folded into [DESIGN_Scenario_Regression §26](../../DESIGN_Scenario_Regression.md) beside the other four cue traps.

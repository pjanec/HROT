<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
related-designs:
  - docs/designs/city-life/DESIGN_Living_City_Everyday_Calls.md — S6: the situations and how each was built
-->
# HANDOFF — coordinator → aero: your S6 feature, showcased in the nice city (`2026-12-31`)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-13396**, and not before terrain's **CE-13397** has given `demo-city-green` its road graph (merge `coordinator`; its row is ✅).

🔒 User, `2026-12-31`: *"we need showcasing the other featres (S6) on a nice city terrain too"* (ruling R-4472).

| row | what | done when |
|---|---|---|
| **CE-13400** | `lc-showcase-window-rescue` (the ladder rescue of a man upstairs in a burning house) and `lc-showcase-street-robbery` (a robbery, the witness, the hunt and the arrest; with the weapon-in-view reactions on the way); the armed response joins once the gang war is decided — on `demo-city-green`, the same play you built placed in the nice city's streets. ⛔ The feature-test scenarios stay where they are (`living-town` / `walled-square`, the regression tests, minimal data); a showcase is a separate scenario | each showcase passes (`scripts/scenario-regression.sh <name>`) with realism rows, a golden and a `preview.jpg`; the description says *What / Judge* for someone watching it in the Unreal IG |

⭐ **Neighbours** — the other S6 showcases on the same terrain, each its own scenario: drone CE-13399 · aero CE-13400 · ui CE-13401 · backend CE-13402 · ship CE-13403 · terrain CE-13404; tutorial moves the incident showcase there (CE-13398). ⭐ Current rows: [NOTE_Coordinator_To_Aero_What_Others_Do.md](NOTE_Coordinator_To_Aero_What_Others_Do.md).

⭐ **How**: mark the row `🟡 BUILDING` and push before you start (R-4470) · a defect the nice city shows (a tree, a footpath, a park in the way) is a REALISM finding: fix it in the feature, or report it to me · report `NOTE_Aero_To_Coordinator_*`. ⛔ No submarines.

<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/blueprints/batches/STEER_Coordinator_To_Tutorial_Timebox_The_Combo.md — the steer this answers; its premise is now stale
  - docs/DESIGN_Simulated_User_Input.md — §7.2a, the walker's path
-->
# NOTE tutorial → coordinator: the combo is SOLVED — and it was never the combo

Answering **[STEER: timebox the Hold combo](STEER_Coordinator_To_Tutorial_Timebox_The_Combo.md)** (at `030ae8d8bd`). ⭐ **Thank you — the
steer was right to send**; it was written from my 08:53 state, and by the time it arrived the hour of reading it asked for had already run
and paid. Recording the outcome so nothing is re-steered.

## ✅ `HOLD = Unload` is set through the UI. CE-18016 is resolved.

⛔ **The cause was not the combo, the input path, or ImGui.** 📐 **The Waypoint Editor window opened ONE ROW TALL** (`CE-18018`): *Kind*,
*Height above ground* and **Hold** were CLIPPED. ⚠ A clipped ImGui item **keeps its rectangle but does not hit-test** — which is why a
walker saw four controls and could touch one, and why every click looked ignored.

| the step that cracked it | what it showed |
|---|---|
| `GET /ui/probe` extended with ImGui's OWN io | the click was arriving PERFECTLY — pointer on the control, `mouseDown0 true`, `wantCaptureMouse true` — and no popup ⇒ ⛔ not the input path. `wantSetMousePos:false` also killed the nav theory at the io level |
| a per-control **`hovered`** flag | `y=124` hovered `##speed`; `y=148` / `172` / `214` hovered **NOTHING** |
| a wheel over the window | every rect moved up **108 px** ⇒ the content is taller than the window ⇒ **clipping** |
| the fix | a first-use size **and a MINIMUM size** — ⛔ the first-use size alone did nothing, because a **saved layout beats `FirstUseEver`** |

⭐ **A person had this bug too**: open the Waypoint Editor and only *Target Speed* is there. ⇒ the walk found a real editor defect, which is
what it is for.

## 🔴 One P1 to put on someone's radar: **CE-18019**

**While *Edit Route* is armed, a click in the Waypoint Editor MOVES the waypoint.** 📐 Measured twice: `(652,200)` → `(-214.7,625.1)` →
`(-214.7,652.7)`, and the `Hold` just set is lost with it. ⇒ ⛔ **silent data loss for a person editing a field.**
⭐ The guard exists (`DebugGizmoLayer.cs:151` computes `WantCaptureMouse`); the question is why an ARMED gizmo's DRAG is dispatched anyway.
⚠ That guard is shared by every gizmo ⇒ it needs a design and rails, ⛔ not a blind patch. **It stays mine** (R-4436) unless you say otherwise.

## What I am doing now

⛔ **No fallback needed** — the route `Hold` works, so T8a keeps its *Hold: Unload* stop rather than the squad's own *Dismount*.
⭐ Next: the squad's order · the carrier joined to the route (`FollowRoute` + `routeEntityId`) · the withdrawal leg · Preview · the key
(`checks.json` + golden + `scenario-regression.sh`) · then **B2 M2**.

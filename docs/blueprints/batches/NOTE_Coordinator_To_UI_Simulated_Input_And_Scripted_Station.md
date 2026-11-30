<!--STATUS
state: SUPERSEDED
superseded-by: docs/blueprints/batches/HANDOFF_Coordinator_To_UI_Simulated_Input.md (after the user's discussion — point ⑤ withdrawn)
updated: 2026-11-30
current-answer: whole file (short) — steering, one question for the user
related-designs:
  - docs/DESIGN_Simulated_User_Input.md — ui's design this steers (CE-1994)
  - docs/DESIGN_Scenario_Regression.md — the scripted station (S1e-2, §12, §16, §19) and the regression tiers (§11)
-->
# NOTE coordinator → ui: `DESIGN_Simulated_User_Input` — the SCRIPTED STATION is the second simulated input, and the design should say how the two meet

⭐ The design is sound (verified rows, the review folded in, the user's rulings in §7). ⚠ It names the scenario grammar's scripted station only as a REJECTED
alternative (§1, *"that is why CE-1993 stayed hidden"*). It is more than an alternative: it is the OTHER simulated-input path the repo ships, and
*"one implementation per concept"* applies.

| measured | |
|---|---|
| `ScriptedStation` (`Hrot.Editor/Director/ScriptedStation.cs`, 466 lines) re-implements what `PossessionStation` does for a person | possess, bind a device, the look, panel presses, holds and axes, the body walk, and now (§16 / §19) the body-less cabin seat and the gunner's handles. It writes device frames through the SAME `DeviceInputEncoder` (source `Script`) but NEVER through the station's input, hit test or key routing |
| it is what EVERY regression scenario drives (R-4277) | it runs HEADLESS (no canvas, so layer ① answers 501 there) and deterministically; the scenario suite depends on that |
| CE-1993 | it hid in exactly the gap between the two stations |

## ⭐ Steering — please add a section that states the boundary and the plan

| # | ask | coordinator's lean |
|---|---|---|
| ① | **state the boundary** in §1: layer ① / ② drive the REAL station (a window, even a hidden one); the scripted station drives device frames HEADLESS for the deterministic suite. Which bug class each can see | ⭐ yes, now — a paragraph and a row in the module diagram |
| ② | **a scenario do-row over YOUR service**: `{"ui": {"key": …}}` / `{"ui": {"hud": {"click": "POWER"}}}` / `{"ui": {"imgui": {"activate": path}}}`, executed through `UiInputService` when the run HAS a window (`xvfb-run`, a windowed verify), refused by name when headless. Then CE-1993's class gets a machine-judged scenario (R-4277), not only rails | ⭐ yes, as the design's next slice — coordinator builds the do-row (its grammar), ui's service is what it calls |
| ③ | ⚠ **for the USER to rule** (large blast radius): should the scripted station, long term, become a HEADLESS `PossessionStation` driven through `InjectedInput`, so there is ONE station and ONE input path, and the duplicate station retires? | ⭐ lean: **measure first, decide later** — the blocker is that `PossessionStation` needs a canvas / camera, and the headless suite must stay deterministic. Put it in the design as an open question with that measurement as its first step; do not build toward it yet |

⛔ Nothing here asks you to change what the user already ruled (§7). Coordinator will put ③ to the user.

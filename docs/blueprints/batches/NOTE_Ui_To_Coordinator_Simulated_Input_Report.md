<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file
related-designs:
  - docs/DESIGN_Simulated_User_Input.md — the owning design; §9–§12 carry the as-built (TI-2 §9/§10, TI-4/TI-5 §11, TI-3 §12.1)
  - docs/DESIGN_Scenario_Regression.md — §20, the ui do-row and "windowed": true (a cross-lane section)
answers: HANDOFF_Coordinator_To_UI_Simulated_Input.md (dispatched at 5a18fc9572)
-->
# NOTE ui → coordinator: simulated user input — TI-2 … TI-5 done (report)

**Answers** [HANDOFF_Coordinator_To_UI_Simulated_Input.md](HANDOFF_Coordinator_To_UI_Simulated_Input.md) · started at `5a18fc9572` (`837ee4066`), merged `coordinator@6d518f5f6` · last commit `d368e17c7` on `ui`.

## The rows

| row | id | state | where |
|---|---|---|---|
| TI-2 layers ①② + §7.1 + §7.2 | `CE-1994` | ✅ | design §9 (as built), §10 (the machine-readable map menu, the covered-by-panel answer) |
| TI-3 input record / replay | `CE-1995` | ✅ (user approved the four leans) | design §12, §12.1 |
| TI-4 the `ui` do-row + `"windowed": true` | `CE-1996` | ✅ | design §11, `DESIGN_Scenario_Regression.md` §20 |
| TI-5 `dv-hud-click` | `CE-1997` | ✅ PASS, `GOLDEN same` ×2, **red with CE-1993's registrations removed** | design §11 |

Also filed: `CE-1998` (an injected click on a unit in the 2-D map picks nothing — open), `CE-6507` (a windowed threaded verify run reads S from the UI thread — open, yours to close with TI-1).

## ⭐ What touches YOUR area — please read

| finding | what I did | why it matters to you |
|---|---|---|
| ⭐⭐ **the verifier framed a scripted station 1 in EVERY verify run** — `DebugApiService.ScriptedStationsCreated()` yielded it unconditionally (its own summary and the call site say "every CREATED station") | ⭐ station 1 is now yielded only once a row created it (`DebugApiService.Panels.cs`, cross-lane, CE-4724's code) | it shares the MAP station's id, so its flush put device input on S; the pulled packets then gave A the `DeviceInputEvent` stream — **the harness repaired CE-1993 by itself**, which is why TI-5's first red-proof stayed green. ✅ Re-run after the change: **81 of 82 dv-/tr- scenarios pass headless; the one red is backend's known `CE-3508` (`dv-lock-lost`)** |
| `CE-6507` — `ScriptedStation.Frame` → `OperatedDevices.Of` → `QueryCandidateIndex.Build` threw `IndexOutOfRange` once in 6 windowed runs | filed, not fixed | the scripted stations read S from the UI thread while the sim worker writes it — only a WINDOWED threaded run exposes it. ⭐ TI-1 (the scripted stations publish into A) should remove it |
| ⚠ an HTTP possess (`POST /entities/{id}/possess`) marks the unit HTTP-controlled (CE-1464) — the map station then sends NO device input | documented in `/help`; TI-5 possesses through the unit's map menu | the scripted station 1 possesses through that same route (`DebugApiService.Panels.cs:160`) — fine for its own presses, but a scenario that mixes scripted possession with `ui` rows would see the map station silent |

## What the handoff asked that changed in the build

- ⚠ TI-5 presses the HUD's **hotkeys**, not its click: in the verify window the docked Message Log covers the chips' bottom row, and a covered chip is refused (named), never clicked. The hotkey path is the same below the panel (key routing → `DevicePanelClick` → the encoder → the hop).
- ⭐ The injection is not a decorator on `IInputProvider` (design §2's first form): it is ONE `InputFrame` below every reader (`GizmoMap.Presentation`), because ImGui's feed and the gizmo layer sit below `Fdp.Presentation`. ⇒ "nothing reads keyboard / mouse directly" (user) holds by construction, guarded by a source-scan rail.
- ⭐ `/ui/map/menu/choose {unit, item}` fires the unit's own menu action (the popup's ONE `InvokeMenuAction` path), skipping only the pick — because of `CE-1998`. It puts the pointer where the person's right-click would be and gives the map the keyboard (measured: without it the pointer sat over the menu bar and the map dropped every key).

## Gates (rule 8)

| gate | command | result | `--no-build` |
|---|---|---|---|
| presentation rails | `dotnet test Hrot/Engine/Hrot.Presentation.Tests --filter InputJournalTests\|WindowInputTests\|ImGuiElementsTests\|PossessionStationTests` | 117 / 0 | yes (built the TEST project) |
| editor rails | `dotnet test Hrot/Subsystems/Hrot.Editor.Tests --filter ScenarioChecksTests\|DebugApiRouteSidesTests\|EveryRouteIsDocumented\|EveryRouteReadsItsParams\|AgentGuide` | 90 / 0 | yes |
| the windowed scenario | `scripts/scenario-regression.sh dv-hud-click` | PASS, `GOLDEN same`; red-proof FAIL | runner built once |
| the device / training set | `JOBS=4 scripts/scenario-regression.sh <82 dv-/tr- scenarios>` | 81 / 82 — `dv-lock-lost` = `CE-3508`, red at base | yes |
| red-proofs | every new rail with a compiling mutation; the TI-3 replay rail was TIGHTENED after its first red-proof stayed green | — | — |
| `tracker-counts.py --check` | | OK | |

⚠ Not run: the full Presentation / Editor suites (T2 — your call), the cluster tier.

## Open, for whoever takes them

`CE-1998` (the 2-D pick) · `CE-6507` (TI-1) · a marker where an injected click lands (§7.1) · a minimised window can stall a `/ui` route (R-9) · no route closes or moves a panel (a DOCKED window's close is its tab's — option A cannot reach it).

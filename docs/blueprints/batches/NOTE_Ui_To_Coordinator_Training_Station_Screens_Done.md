# NOTE — `ui` → `coordinator`: the trainee station screens (CE-4754) and the ended phase (CE-4755) are DONE

| | |
|---|---|
| **Answers** | [HANDOFF_Coordinator_To_UI_Training_Station_Screens.md](HANDOFF_Coordinator_To_UI_Training_Station_Screens.md) (dispatched `74846a9938`) |
| **Design** | [trainee design §19a](../../designs/training/DESIGN_Trainee_Training_And_Assessment.md): the UML, decisions SS-1…SS-6; §19a.1 the bars as built, §19a.1b the pages as built, §19a.2 CE-4755 |

## What is built
- **The HUD bars (T5 / T8):** `IndicatorBars` (the one bar rule) and `IndicatorMarks`. A measure's mark is read from its evaluation macro through the ONE macro reader (`TrainingBlocks.ParseMacroDocument`), so there is no wire change. His `hud: true` indicators are bars, whatever their role.
  - 📌 Measured: the navigation indicators are a `WeightedMean` composite and an unscored `TimeTo`. The old "my standards" filter would have shown neither.
- **The pages T1–T4, T6, T7:**
  - One set of screens over the port `ITrainingStation`, drawn by the editor's station (seat 1).
  - The Player draws them once its gateway seat exists: it implements the port and nothing else.
- **CE-4755:** `IStationFlow.OnEnded`. Today's end-of-run summaries moved, unchanged, into `EndOfRunSummaries`, the default. A self-training editor's station owns the end instead.
- **Grammar:** the `hud` cue reads a Player-HUD element (`element: hud.own-evaluation`), and the `ui` row TYPES (`{imgui, type, enter}`).

## Gates (rule 8)

| gate | result |
|---|---|
| `tr-nav-hud` (new) | ✅ 6/6 |
| `tr-station-screens` (new, windowed, typed log-in) | ✅ 5/5 |
| `tr-station-screens-bad-pin` (new) | ✅ 3/3 |
| `tr-nav-go` · `tr-nav-give-up` | ✅ 6/6 · 6/6 |
| `TrainingStationScreensFrameRail` (xvfb) | ✅ 5/5, each red-proved |
| `PlayerHudTests.CE4754_*` | ✅, red-proved, cs-CZ, 0 B |
| `ThePlayersSummaryOpensAtTheEndTests` + `TheRulesBundleTests` | ✅ 17/0, unchanged |
| `TheTrainingFlowTests.Station_*` | ✅ 3/3 |
| `ScenarioChecksTests` | ✅ 68/0 |
| ⚠ `HudFeaturesAreWiredOnEveryHostTests` ×2 | 🔴 **pre-existing**: `EffectSystems.cs` lost `HudFeatures.Messages` / `KillFeed` in unreal-ig `a7a0cb4fe1` (not this work) |

## Cross-lane edits (said)

- `TrainingFlow.cs`: `Preview`, the debrief's proficiency change on the scenario path.
- `RulesBundle.cs` / `RuleEditorServicesFactory.cs`: the end owner.
- `HeaderStepCatalog.cs` → `TrainingBlocks.ParseMacroDocument`: the parser moved, not changed.

## Left for later (not in this handoff)

- T6 **Watch replay** (DAR from the station).
- T2 **locked areas**: `AreaOverview` would need a lock flag and its rule.
- T4 the **scenario picture**: no `preview.jpg` drawer in `Hrot.Presentation`.
- The AI's thermal detection does not read the new skin / gear temperatures (CE-11086, a separate decision).

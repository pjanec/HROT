<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: the whole note
related-designs:
  - docs/designs/vehicle-tactics/DESIGN_FPV_Drone.md — §5f owns the setting (FS-5: the editor path); this note is its ui half
-->
# NOTE backend -> ui: the Scenario form needs a "Fibre-optic share" row (CE-13022, FS-5)

**Why:** `FibreOpticShare { float Share }` (Fdp.Toolkits/Motion, id 103, 0-1, absent = 1) is now a World Environment component; `Header.World.FibreOpticShare` saves and loads
with no new code (SR-71), but the Scenario form (`HrotForms.Scenario`, `Hrot.Presentation/Forms/HrotForms.cs` ~l.940) is ATTRIBUTE-driven, so a row needs an attribute.
Measured: `LethalitySettings` (the other World-Environment scale) has no form row either - this is the same gap, not a regression. No ui code was touched by backend.

**Add, mirroring the `Weather.*` attributes (graph: `search_code AttributeIds.WeatherVisibilityM`):**

| where | what |
|---|---|
| `Replication/Patching/AttributeIds.cs` | `WorldFibreOpticShare` (a free ui ordinal), `Float64` |
| `Replication/Attributes/AttributeVocabulary.cs` | `new("World.FibreOpticShare", AttributeIds.WorldFibreOpticShare, AttributeValueKind.CsFloat64, typeof(Fdp.Toolkit.Motion.FibreOpticShare), Unit: "0-1")` |
| `AttributeReaders.cs` | `D<Fdp.Toolkit.Motion.FibreOpticShare>(AttributeIds.WorldFibreOpticShare, static c => c.Share)` - an ABSENT component must read 1.0 (show 100 %), not 0 |
| `FormAttributeInstaller.cs` / `AttributeCompilerFactory.cs` | a handler that ADDS the component on the World Environment when absent, then writes `Share` clamped 0-1 (the way `RegisterHandler<WeatherConditions>` does) |
| `HrotForms.Scenario` | `new FormField { Label = "Fibre-optic drones (%)", Section = "Drones", Attribute = "World.FibreOpticShare", Min = 0, Max = 1, Slider = true }`; tooltip: *"Share of drones guided by fibre - a jammer cannot down those. 100 % = no drone is jammable; 0 % = every drone is radio-guided."* |

**Replication caveat (backend, found while building):** `FibreOpticShare` is in the Brain ownership group and on every node, but has NO network descriptor
(unlike `WeatherConditions` / `dtWeather`, `LethalitySettings` / `dtLethalitySettings`). It works wherever the drone's brain runs on the node that loaded the scenario
(editor, `--mode all`). A cluster whose drone brains run on a node other than the loader needs a `dtFibreOpticShare` descriptor + translators (copy
`EntityLethalitySettingsTranslators`) - not built here; tracked as a follow-up row under CE-13022.

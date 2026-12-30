<!--STATUS
state: LIVE
build-state: BUILT
updated: 2026-12-28
current-answer: §7 AS BUILT · §3 the UML (as built) · §4 the decisions · §5 what is NOT in scope
stale-below: "§2 INVENTORY's MISSING rows and the measured counts in it describe the state BEFORE CE-18107; §7 is what exists now"
known-rot: none
known-conflict: none
related-designs:
  - ../../UX/DESIGN_Details_Forms.md — OWNS the forms (FormDecl / FormField / FormView) this extends, and the Scenario form's Part 2 (wind levels, cloud layers, CE-4346) the preset writes
  - ../naval/DESIGN_Water_And_Boats.md — OWNS the sea state (§3a, NV-3…NV-5): the wave term, SeaState.Of, and the WaveHeightM/WavePeriodS/WaveFromDeg fields this exposes
  - ../aggregate-units/DESIGN_Stochastic_Unit_UI.md — the gated-section precedent (UI-1: a whole section shown only when Has = IsAggregate)
-->
# Weather presets, and the sea on the form  *(CE-18107)*

> 🔒 **User, `2026-12-28`:** *"how can i in the UI set the sea state? i do not see it in the global weather"* ·
> *"what we are missing is also some weather presets picker, UI only, to set various predefined weather conditions"* ·
> *"weather preset should cover everything"*

## 1 · The picture

![the preset and the sea](weather-preset-and-sea.svg)

⭐ **Two controls on the Scenario details form** *(the empty-map click)*, nothing else:
**a `Preset` combo at the head of *Global weather*** and **a `Sea` section of three rows**.
⚠ The mockup's *Wind levels* table and the ten weather rows are **measured context** from a live frame
*(panel x1790-2171, 24 px rows, `sparse-sea-tiny`, `2026-12-28`)* and are **not changed** (R-4151).

## 2 · ⭐⭐ INVENTORY — **what already exists, and the one hole**

⭐ **Queries run:** `search_graph {"name_pattern":".*SeaState.*|.*WaveHeight.*|.*Swell.*","label":"Class"}` → **1**
(`SeaState`, `FDP/Toolkits/Fdp.Toolkits/Terrain/WaterSurface.cs:12`) · `.*WeatherPreset.*|.*WeatherEdit.*|.*WeatherField.*` → **3**
(`WeatherEdit`, `WeatherField`, + its tests) · `grep WaveHeightM` → **5 files, none of them UI** ·
`grep '"Weather\.[A-Za-z]*"'` over the attribute registrations → **10 paths, none for waves**.

| the part | state | where |
|---|---|---|
| the three sea fields | ✅ **exist** on the component | `WeatherConditions.WaveHeightM · WavePeriodS · WaveFromDeg` |
| the sea term itself | ✅ **built and pure** | `SeaState.Of(in WeatherConditions)` → naval motion, ballistics; replicated (`EntityWeatherTranslators`) |
| the whole-component write | ✅ **built** | **`WeatherEdit.Set(world, e, in WeatherConditions)`** — *"a list travels WHOLE"*, owner writes, others ask |
| wind levels + cloud layers | ✅ **built and editable** | `WeatherLayersEditor.Draw` (CE-4346), hung off the Scenario form's `After` |
| the ten scalar rows | ✅ **built** | `HrotForms.WeatherRows("Global weather")` |
| ⛔ **a sea section** | 🔴 **MISSING** | no form row, **and no `Weather.Wave*` attribute** |
| ⛔ **any preset** | 🔴 **MISSING** | `grep preset` over `Weather/` → nothing |

⇒ ⭐⭐ **Nothing needs inventing in the model.** The sea already rides the weather exactly as
`DESIGN_Water_And_Boats` §3a intended — *"the sea state rides the weather that already…"*. **Only the surface is absent.**

## 3 · The UML

### 3a · Classes — **what is new is one static table and two form pieces**

```mermaid
classDiagram
    class WeatherConditions {
        <<existing, unchanged>>
        +float WaveHeightM
        +float WavePeriodS
        +float WaveFromDeg
        +int WindCount
        +float[] WindSpeedMps
    }
    class WeatherEdit {
        <<existing>>
        +TryRead(world, e, out WeatherConditions) bool
        +Set(world, e, in WeatherConditions) bool
    }
    class WeatherLayersEditor {
        <<existing, unchanged>>
        +Draw(world, e, editable)
    }
    class HrotForms {
        <<existing, EXTENDED>>
        +WeatherRows(section) FormField[]
        +SeaRows() FormField[]
        -PresetRow FormField
    }
    class WeatherPresets {
        <<NEW>>
        +All : Preset[]
        +Build(preset) WeatherConditions
        +Match(weather) int
        +Apply(world, e, index) bool
    }
    class Preset {
        <<NEW, readonly struct>>
        +string Name
        +float scalars and sea
        +WindLevel[] Winds
        +CloudLayer[] Clouds
    }
    WeatherPresets o-- Preset : holds 6-8
    WeatherPresets ..> WeatherEdit : Set (ONE write)
    HrotForms ..> WeatherPresets : the Preset combo
    HrotForms ..> WeatherEdit : Weather.Wave* attributes
    WeatherLayersEditor ..> WeatherEdit : already
```

⭐ **Caption — what the picture shows that prose hid:** `WeatherPresets` does **not** reach the form's rows, the layer
editor, or the attributes. It builds one `WeatherConditions` and hands it to the **same `WeatherEdit.Set`** the layer
editor already uses ⇒ **the preset cannot drift from hand editing, by construction**, and "covers everything" is just
"writes the whole struct".

### 3b · The sequence — **one edit, one undo step**

```mermaid
sequenceDiagram
    actor User
    participant Form as Scenario form
    participant S as EditSteps
    participant P as WeatherPresets
    participant E as WeatherEdit
    participant W as World, the owner
    User->>Form: pick "Storm" in Preset
    Form->>S: Run(world, entity, "Weather preset")
    S->>P: Apply(owning world, entity, 4)
    Note over P: Build the preset's whole<br/>WeatherConditions - scalars, sea,<br/>wind levels, cloud layers
    P->>E: Set(world, e, value)
    E->>W: restamp, write, or ask the owner
    W-->>Form: component changed
    Form-->>User: every row redraws, the combo reads Match()
    User->>Form: types 1.8 into Wave height
    Form->>E: the attribute path - the preset is NOT re-applied
    Form-->>User: the combo reads "Custom"
```

⭐ **Caption:** the second half is the point — **after a preset, every row is still an ordinary editable row.** The
combo names the preset the values MATCH (else *Custom*), and ⛔ nothing re-applies it; a preset is a starting point, not a mode.

### 3c · Module — **who draws this, and on which host**

```mermaid
graph TD
    SF["Scenario FormDecl<br/>(HrotForms.cs:1329)"] -->|Fields| WR["WeatherRows('Global weather')<br/>10 scalars, existing"]
    SF -->|Fields NEW| SR["SeaRows('Sea')<br/>3 rows, Has = HasWater"]
    SF -->|Fields NEW| PC["Preset combo<br/>FieldKind.Choice + ChoiceMenu"]
    SF -->|After| WLE["WeatherLayersEditor.Draw<br/>wind + cloud, existing"]
    PC -->|Apply| WP["WeatherPresets<br/>NEW, pure data"]
    WP --> WE["WeatherEdit.Set"]
    SR -->|attributes NEW| WE
    WR --> WE
    WLE --> WE
    WE --> OWN["the owning node writes;<br/>any other node asks it"]
    style SR fill:#1d4d2a
    style PC fill:#1d4d2a
    style WP fill:#1d4d2a
```

⭐ **Caption:** every path ends at **one writer**. ⛔ There is no second way to set weather, so a preset, a typed row and
a layer edit cannot disagree. 🟩 green = new.

## 4 · The decisions

| # | decision | why |
|---|---|---|
| **WX-1** | ⭐⭐⭐ **a preset writes the WHOLE `WeatherConditions`** — scalars, sea, wind levels, cloud layers | 🔒 user: *"weather preset should cover everything"*. ⭐ And it is the honest shape: *"Storm"* with a calm wind would surprise anyone, and wave height / period / wind want to agree |
| **WX-2** | ⭐⭐ **every row stays editable afterwards; the preset is never re-applied** | ⭐ a starting point, not a mode — the combo names the preset the current values match, else *Custom* (as built) |
| **WX-3** | ⭐ **the `Sea` section is gated `Has = HasWater`** | ⭐ mirrors `DESIGN_Stochastic_Unit_UI` UI-1's gated Resolution section; ⛔ no sea rows on a landlocked terrain |
| **WX-4** | ⭐⭐ **three new attributes — `Weather.WaveHeightM`, `Weather.WavePeriodS`, `Weather.WaveFromDeg`** | ⛔ without them the rows cannot write: the other ten rows all go through an attribute path. ⭐ **This is the real work**, not the combo |
| **WX-5** | ⭐ **the preset list is DATA, in one static table** | ⭐ a reviewer reads the numbers in one place; ⛔ no per-preset code |
| **WX-6** | ⚠ **the starting set: Calm · Light airs · Fresh breeze · Gale · Storm · Fog · Overcast rain** | ⭐ named for what a person would say; ⛔ not Beaufort numbers — those are the *values*, not the label |

## 5 · ⛔ What is NOT in scope

⛔ A weather **region**'s own preset *(the same combo could serve it later — this row does the global weather only)* ·
⛔ time-varying weather / fronts · ⛔ any change to `WeatherLayersEditor`, the ten scalar rows, or the sea's simulation ·
⛔ a 3-D look for waves *(`DESIGN_Water_And_Boats` owns that)*.

## 6 · Acceptance

| | |
|---|---|
| ⭐ a frame rail asserts the **Sea** section's three rows and the **Preset** combo at the measured geometry *(R-4138)* | and that **no sea row is drawn** on a landlocked terrain |
| ⭐ a rail picks each preset and asserts the **whole component** matches its table row — sea, wind count and cloud count included | ⇒ *"covers everything"* is machine-checked, not asserted in prose |
| ⭐ a rail edits a row **after** a preset and asserts the preset is **not** re-applied *(WX-2)* | |
| ⭐ the walk: **T28 (sea drones)** re-walked to set *Fresh breeze* and show the boats working a real sea | ⭐ that is the tutorial this unblocks |

## 7 · ⭐ AS BUILT  *(ui, `2026-12-28`)*

| the part | where |
|---|---|
| the Preset row | `HrotForms.PresetRow` — a `ChoiceMenu` combo with the wand glyph (`weather/preset`, blue), the first row of *Global weather*; one edit step (`EditSteps.Run`) around `WeatherPresets.Apply` |
| *Custom* | `WeatherPresets.Match` compares the whole weather (`SameWeatherAs`); it is a word the combo reads, not an entry it offers. ⚠ Superseded: *"a label of what was last picked"* — nothing is remembered |
| the Sea section | `HrotForms.SeaRows`, `Has` = the loaded terrain's `TerrainWater.Any` |
| rails | `TheUnitFormDrawsTests.CE18107_…` (measured layout; no sea row on a landlocked terrain) · `WeatherPresetTests` (every preset writes the whole weather; one edit step; edited after ⇒ kept, *Custom*) · `TheFourRoutingTablesAgreeTests` (the three paths) |

| ⭐ found reviewing the attribute / preset data committed ahead of the form | fix |
|---|---|
| the three `Weather.Wave*` paths had **no reader** (`AttributeReaders`) ⇒ a form row on them could not show | three readers |
| a preset left `LapseRateKPerKm` and nothing else set it ⇒ **0 K/km** written over the scenario's value | 6.5, the built-in weather's |
| `WeatherConditions.SameWeatherAs` ignored the wave fields ⇒ a sea-only change kept the old `Since`, and *Match* could not see it | the three fields added |

⚠ **No scenario cue:** a preset is a UI pick, which `checks.json` cannot perform; the rails above are its proof. The T28 walk (§6) is the tutorial lane's.


<!--STATUS
state: LIVE
updated: 2026-12-20
current-answer: the whole note
related-designs:
  - ../../designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — OWNS buried rooms (§5, the authoring form A1), tunnels (§3), the side dugout (§6.1), the underground post (§6.2)
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — OWNS the V trench and the reshaped dugout (§8 as built)
  - NOTE_Backend_To_Ui_Dugout_Details_Presets.md — the older dugout ask (DG-6), partly overtaken by the next note
  - NOTE_Backend_To_Ui_V_Trench_Presets.md — the dugout is now a V foxhole + a thin roof (no shelter, no ramp)
-->

# NOTE backend → ui: the Ground feature Details view for the underground kinds (CE-3715) and a pick for a buried room (CE-3716)

Dispatched from `backend` at `87725d89ac` (+ this commit). 🔒 User, `2026-12-20`: *"write a note to the ui lane for CE-3715 and CE-3716"*.
Underground stage B is DONE and green on `backend` — merge it first; every kind below exists there.
Tracker rows: [CE-3715, CE-3716](../Blueprint_Issues_Tracker.md). Mockup first for both (R-4143); fidelity checked by you (R-4146).

## CE-3715 — the Details view shows level / raise / lower for every earthwork that is not a ditch preset

📐 `Hrot/Editor/Hrot.Editor.AiShared/Shell/GroundFeatureDetailsView.cs`:
- `:25-27` — `Modes` = level, raise, lower; `Presets` = ditch, at-ditch, foxhole.
- `:81, :93` — `DitchPresets.Of(mode) is null` ⇒ the row offered is `Modes`.

⇒ Select any of these and the form offers to turn it into a ground patch, with read-outs that don't apply (Skirt, "raised 0.0 m"):

| template (`TerrainFeature.Ground`, `f.Template`) | pick (`Hrot.Presentation/AddEntity/TerrainPicks.cs`) | shape | what it is |
|---|---|---|---|
| `dugout` | :120 "Dugout" | point + heading | ⚠ **reshaped by CE-13036:** a V foxhole (1.5 m long, boards 1.5 m down) + a thin `branches` roof that hides but stops nothing. ⛔ No shelter, no ramp, no log-earth roof. ⚠ The pick's own text (:120) still describes the old shelter — fix it too |
| `side-dugout` | :121 | point + heading | a 4 × 3 m room beside a trench under ≥ 1 m of earth, entered from the trench boards down a stepped passage (CE-3602) |
| `tunnel-infantry` / `tunnel-vehicle` | :122-123 | line | 1.2 × 2.1 m clear (infantry) or 4.2 × 3.5 m (vehicle), 1 m under the lowest ground on the line; an end that meets air is open (CE-3601) |
| `underground-post` / `-zigzag` | :124-125 | point + heading | two buried storeys, two rooms each, a stair hut on the surface toward the heading; zigzag = a two-flight shaft (CE-3603) |
| `buried-room` | ⛔ no pick (CE-3716) | point + heading | one 4 × 3 m room, door in its north wall, a board approach out of it (A1) |

**Asked:**
1. **`dugout`** joins the foxhole's row: a click, not a line (treat it like `foxhole` at `:94`, `:100`, `:173`, `:208`, `:219`). The Width read-out is the foxhole's. Add one effect row: *"thin roof — hides, stops nothing"*. ⛔ Drop the shelter / overhead-cover rows the DG-6 note asked for (they are gone).
2. **The buried kinds** (`side-dugout`, `tunnel-*`, `underground-post*`, `buried-room`) get a read-only form:
   - kind, heading, size, *"under ≥ 1 m of earth"*, and the way in (trench boards / hut stair / open ends);
   - for `buried-room`, the depth (`Pad` = the floor's depth under the lowest ground over the footprint, default 3.5 m) is editable;
   - ⛔ never a ditch, level, raise or lower button.
   - The sizes are constants in `FDP/Toolkits/Fdp.Toolkits/Terrain/UndergroundFeatures.cs` (`Post*`, tunnel widths) and `GroundPatches.cs` (`DitchPresets.*`, `GroundShapes.*`). Read them; don't copy the numbers.
3. **Rail:** the frame rail for this view asserts each template's row set (no `Modes` buttons for any kind above). Red-prove it by mapping one kind back to `Modes`.

## CE-3716 — no editor pick for a buried room / building

📐 Stage A built the form and left the pick ([STATUS_Backend_Underground_Stage_A](STATUS_Backend_Underground_Stage_A.md): *"No editor pick for `buried-room` (ui)"*).
- The editor route exists today: Ground template **`buried-room`** (`FeatureKinds.cs:71`, `BuriedRoom` at `:327`; `DitchPresets.BuriedRoom`), `pad` = floor depth.
- The general form (design §5, A1) is a `building` feature with `"buried": true` and an explicit `baseZ`, for any building template.

**Asked, in two steps:**
1. ⭐ **Now (one tile):** an Earthworks pick *"Buried room"* → `TerrainFeature.Ground`, template `buried-room`, point + heading, with a depth field (`Pad`, default 3.5 m). It goes in `TerrainPicks.cs` beside the side dugout, with a name in `TerrainBirth.cs`. Extend `TerrainAuthoringPickerTests`' expected Earthworks list.
2. **Later (needs a mockup + a nod):** *"Buried building"* — any building template, placed buried at a chosen floor depth. This is the `building` + `buried` form, so it needs the template picker.

⚠ **The earth-cover refusal must be shown, not thrown.** Too little earth is refused when the terrain is expanded, with the shortfall named (`TerrainBuildingExpander.cs:473`): *"a buried storey k of 'X' has 0.62 m of earth over its ceiling at (x, y); at least 1.0 m is needed … except within 2.0 m of the wall a door stands in"*. A buried building also refuses `pad` and a missing `baseZ` (`:67-68`). ⇒ Put that message on the pick / Details view: a red line, and the feature kept unbaked. ⛔ Never a silent no-op.

## Proof we used (yours to reuse)

`scripts/scenario-regression.sh ug-earth-rules,ug-dugout-hidden,ug-underground-post,front-side-dugout` (all green at `87725d89ac`) place these kinds from scenario JSON. They show what each kind looks like when baked.

<!--STATUS
state: LIVE
updated: 2026-12-24 (first walk — ui; PLAN_Tutorials R8, CE-13182)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (reserve R8) and its outline; this file is T18's takes
  - ../../designs/aggregate-units/DESIGN_Stochastic_Unit_UI.md — OWNS the stochastic unit's editor surfaces (UI-1 the Resolution section)
  - ../../DESIGN_Add_Entity_Picker.md — OWNS the Add Entity gallery; §2k.2a (this walk, CE-6628) the "as one unit" choice
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab (Defend, Move)
-->
# Tutorial T18 — One unit, many squads

Walked through the editor UI only (`POST /ui/input` with `mapClick` / `drag` / `text`), editor on `ui`. ⭐ Every take is a gesture a person makes;
⛔ no scenario file is edited and no authoring route is used. ⭐ What it teaches: a platoon placed as ONE unit that splits into its squads when an
enemy comes near, keeps its order through the split, and merges back when it is quiet again.

⚠ **Models at the start** (PLAN §1): `agg-split-keeps-order` ✅ · `agg-merge-keeps-order` ✅ · ⛔ `agg-platoon-splits-into-squads` (18 pass / 15 fail) ·
`agg-platoon-merges-back` (7 pass) · `agg-merge-back` (6 pass) — red on the current tree, not the walk's (NOTE to backend:
[`NOTE_Ui_To_Backend_Platoon_Split_Models_Red.md`](../../blueprints/batches/NOTE_Ui_To_Backend_Platoon_Split_Models_Red.md)). ⭐ The platoon built
through the UI splits and merges correctly (§3); what makes the models differ (their authored tables, losses, the pin, the patrol's speed) is not yet measured — the NOTE's owner finds it.

⛔ **The walk could not start without one editor gap fixed** (CE-6628, §2): there was no way to place a unit as one stochastic unit.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 18.1 | 🖥 | Start ▸ *New scenario…* ▸ type *berlin* ▸ OK ▸ folder `tutorials` ▸ name `tut-18-one-unit-many-squads` ▸ Create | An empty field. | ✅ (select the folder first: the Path line shows where it goes) |
| 18.2 | 🖥 | right-click the ground at (300, 300) ▸ *Add Entity ▸ Friendly…* ▸ *Infantry Platoon* ▸ footer: **as one unit** ▸ *Place on map* ▸ click ▸ Esc | One platoon — one symbol standing for 27 men. | ✅ after CE-6628 (the footer had only *with its men* on / off; off placed an empty unit). The side pane's *Men* line says *27 - as one stochastic unit; it splits into its sub-units near the enemy* |
| 18.3 | 🖥 | select it ▸ *Unit* tab — the **Resolution** section: *Stochastic*, Echelon *Platoon* | It is stochastic: it fights as one, until someone comes close. | ✅ (Echelon read *Squad* until CE-6628's fix) ▸ rename it *Blue Platoon* in *Name* |
| 18.4 | 🖥 | *Orders ▸ + Add task ▸ Defend* ▸ *Pick Map* ▸ click its own spot ▸ Apply | Defend here. | ✅ (the picker names *PlatoonDefend* — the order is re-resolved for whatever the unit is at run time, §2) |
| 18.5 | 🖥 | middle-drag the map down; right-click (300, 850) ▸ *Add Entity ▸ Hostile…* ▸ *Infantry Squad* ▸ footer: **with its men** ▸ *Place on map* ▸ click ▸ Esc ▸ rename it *Red Patrol* | An enemy squad, 550 m north. | ✅ (the footer remembered *as one unit* — pick *with its men* for a physical squad) |
| 18.6 | 🖥 | *Red Patrol* ▸ *Orders ▸ + Add task ▸ Move* ▸ type **300**, **1300** in the location ▸ Apply | It walks away, north. | ✅ |
| 18.7 | 🖥 | *File ▸ Save*; Play | The patrol is inside 600 m: the platoon splits — three squads, then their men — and they take up the defence. | ✅ split at 2 s: `Blue Platoon/1..3` run *SquadDefend*, the platoon *PlatoonDefend*, its men in *CombatPosture* |
| 18.8 | 🖥 | (watch) the patrol walks past 800 m; 30 s later | Quiet again: the men fold back into their squads, the squads into the platoon — one unit, the same order. | ✅ merged at 210 s: *StochasticUnitDefend*, 27 of 27 up |

## 2. What the walk found

| id | what | resolved |
|---|---|---|
| [CE-6628](../../blueprints/Blueprint_Issues_Tracker.md) | ⛔ **no way to place a unit as one stochastic unit** — *with its men* off gave a unit with no `AggregateUnit`, so no Resolution section, and the live write cannot add the component | ✅ the men switch is three choices (*with its men* · **as one unit** · *empty*); *as one unit* sets `Aggregate.Resolution = Stochastic` at birth; DESIGN_Add_Entity_Picker §2k.2a + mockup |
| CE-6628 | the Unit tab's *Echelon* read *Squad* for a platoon not yet filled (the fill runs in the sim) | ✅ read from the TKB composite until the fill sets it |
| CE-6628 | the switch's hover said *"Places the squad with its men"* on a platoon | ✅ *"the unit"* |
| P3 (CE-6592) | *Add a task* shows the PHYSICAL resolution's behaviour name (*PlatoonDefend*) for a stochastic unit — correct at run time (the routing table re-resolves it: *StochasticUnitDefend* stochastic, *PlatoonDefend* split), but the picker does not say so | noted |
| P3 (CE-6592) | renaming a squad (*Red Patrol*) leaves its men named *Infantry Squad 1 Leader …* | noted |
| — | three platoon-split MODELS are red on the current tree | NOTE to backend (above); not an editor gap |

## 3. The answer key

`scenarios/tutorials/tut-18-one-unit-many-squads` — the scenario the walk saved (description = What · Judge), `checks.json` 11 rows, `runFor` 300:
**✅ PASS 11 / 11** (`scripts/scenario-regression.sh tut-18-one-unit-many-squads`, `2026-12-24`, ui `c0adfa1e4`+).

| row | kind | what | t |
|---|---|---|---|
| S1 | outcome band | the platoon splits (patrol 550 m off), before 15 s | 2.25 s |
| S2 | ⭐ realism | ONE level: its roster is its 3 squads, never 27 men | 2.25 s |
| S3 | ⭐ realism | the order survives the split: *PlatoonDefend* | 2.25 s |
| S4 · S5 | ⭐ realism | the squads deploy (*SquadDefend*), not freeze | 5.25 s |
| S6 | outcome | the cascade: squad 1's men stand | 5.25 s |
| M1 | outcome band | merged back, between 120 and 290 s | 210.25 s |
| M2 | ⭐ realism | never merged while the patrol is inside 800 m (F-23) | — |
| M3 · M4 | ⭐ realism | the order survives the merge: *StochasticUnitDefend*, never *PlatoonDefend* again | 210.25 s |
| M5 | ⭐ realism | the round trip loses and invents no man: 27 up at the end | 300 s |

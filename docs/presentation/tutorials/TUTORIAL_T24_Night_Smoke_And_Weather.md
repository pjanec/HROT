<!--STATUS
state: LIVE
updated: 2026-12-25 (first walk — ui; PLAN_Tutorials R14, CE-13192)
current-answer: §1 the takes · §2 what the walk found · §3 the answer keys
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (batch 3, R14) and its outline; this file is T24's takes
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — OWNS vehicle lights (§6b, the discipline — CE-6639) and the smoke dischargers (§6f)
  - ../../designs/weather/DESIGN_Weather_And_Time.md — OWNS the weather region and the scenario clock
-->
# Tutorial T24 — Night, smoke and weather

Walked through the editor UI only (`POST /ui/input` with clicks, drags, `text` and keys), editor on `ui`. ⭐ Every take is a gesture a person makes; ⛔
no scenario file is edited (the header's description excepted) and no authoring route is used. ⭐ What it teaches: the hour and the weather as part of
the scenario — a night where an idling vehicle shows its lights, a fog bank that shortens what a man sees, and a vehicle that pops smoke under fire.
⭐ Two scenarios (as T20 / T20b): part 1 needs night, part 2 a town block for cover in daylight.

⚠ **Models at the start** (PLAN §1, one run, `JOBS=2`): `va-lights-night` ✅ · `va-pop-smoke` ✅ · `th-man-at-dawn` ✅ · `ua-weather-sensing` ✅.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 24.1 | 🖥 | *File ▸ New ▸ New Scenario…* ▸ **basic-desert** ▸ `tutorials` ▸ `tut-24-night-smoke-and-weather`; *Scenario ▸ Start* **2025-06-21 22:30** UTC, *Local time offset* **120** min | Half past midnight. | ✅ |
| 24.2 | 🖥 | *Add Entity ▸ Hostile… ▸ **T-72*** ▸ (550, 250) ▸ *Lit Tank*; *Brain ▸ Assign ▸ SOP* **InertSop** | A tank idles in the dark — its lights on. | ✅ |
| 24.3 | 🖥 | a second T-72 ▸ *Blacked-out Tank* ▸ its light discipline **Blackout** | …and one under light discipline. | ⏸ **CE-6639** — the discipline cannot be set in the editor (only a possessed crewman's **U** key); the tank was deleted |
| 24.4 | 🖥 | *Add Entity ▸ Map Graphics ▸ **Weather Region*** ▸ four clicks (20, 380) (340, 380) (340, 520) (20, 520) ▸ Enter ▸ *Fog bank*; *Weather ▸ Visibility* **60** m | A fog bank. | ✅ (corners at negative x are off the terrain and are refused — *needs 3 points*) |
| 24.5 | 🖥 | *Add Entity ▸ Friendly… ▸ Rifleman* at (180, 220) *Observer Clear* and (180, 450) *Observer Fog*; *Hostile… ▸ Rifleman* at (400, 220) *Target Clear* and (400, 450) *Target Fog*; all **InertSop**; each target *Orders ▸ + Move to location* (195, y), speed **1.4**, radius 2 ▸ Apply | Two watchers, two men walking in — one in the fog. | ✅ |
| 24.6 | 🖥 | *File ▸ Save*; Play | The tank's lights burn; the man in the fog is seen only at sixty metres. | §3 key 1 |
| 24.7 | 🖥 | *File ▸ New ▸ New Scenario…* ▸ **test-town** ▸ `tut-24b-pop-smoke` | A town street, by day. | ✅ |
| 24.8 | 🖥 | *Add Entity ▸ Hostile… ▸ **M1 Abrams*** ▸ *Place on map* — press at (262, 195) and drag west ▸ *Tank*; *Hostile… ▸ **Tank Platoon*** at (300, 90), delete its four member tanks, rename *Tank Platoon*; *Tank ▸ Unit ▸ Commander ▸ List…* **Tank Platoon** | A tank in the open, facing west, under its platoon. | ✅ (⚠ the platoon is placed WITH four tanks — P3) |
| 24.9 | 🖥 | *Add Entity ▸ Friendly… ▸ **M2 Bradley IFV*** ▸ drag east from (100, 225) ▸ *Shooter*; *Orders ▸ + **Attack*** ▸ *Target* **Tank** ▸ Apply | A Bradley is told to kill it with a TOW. | ✅ after CE-6640 (the Orders tab showed the previous scenario's #1007's order on this #1007) |
| 24.10 | 🖥 | *File ▸ Save*; Play | The TOW leaves; the tank fires one salvo of smoke and backs behind the block; the Bradley never hits it again. | §3 key 2 |

## 2. What the walk found

| finding | what happened | resolution |
|---|---|---|
| 🟡 **CE-6639** light discipline cannot be authored | `VehicleLights.Discipline` has no editor surface and no attribute; only a possessed crewman's **U** key changes it at run time (the model writes it by hand) | filed, open — lean: an attribute `Lights.Discipline` + a Unit-tab *Lights* row; take 24.3 ⏸ |
| ⭐ **CE-6640** an Orders draft outlived its entity | after switching scenario, the Bradley #1007's Orders tab showed the last scenario's #1007 *Move to location (195, 450)* (its real plan empty, *Revert* disabled) — *Apply* would have sent it | ✅ fixed: the draft is keyed by id AND `EntityGuid` |
| ⚠ realism, not judged | at night the clear target walked into an obstacle at (225, 220) and stood there at z 9 m; the clear observer saw him only then | the clear pair is shown, not judged; the man at z 9 m is a P3 |
| P3 | a *Tank Platoon* is placed WITH four M1s (as the battery in T23) · the SOP list offers only procedures that never move or fire, so a vehicle's *BasicVehicleSop* cannot be chosen (its default serves) · a vehicle's tabs shift (*Crew & cargo*), so *Orders* is one tab further right | on CE-6592 |

## 3. The answer keys

**Key 1 — `scenarios/tutorials/tut-24-night-smoke-and-weather`: PASS 4/4.** The Lit Tank's head and tail lights are on from 0.25 s and at the end;
the fog observer sees nothing while his target is beyond 65 m and sees him once inside (115.75 s). ⚠ Left out: the model's *the clear observer sees beyond
120 m* — a daylight row (the model runs at noon) — and the Blacked-out Tank's rows (CE-6639).

**Key 2 — `scenarios/tutorials/tut-24b-pop-smoke`: PASS 6/6** (the model's rows): the TOW at 19.78 s; one salvo of smoke at 19.85 s, never before a launch,
never two in 30 s; the tank behind the block by 27.5 s; the Bradley never hits it again once screened.

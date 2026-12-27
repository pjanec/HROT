<!--STATUS
state: LIVE
updated: 2026-12-24 (first walk — ui; PLAN_Tutorials R9, CE-13183)
current-answer: §1 the takes · §2 what the walk found · §3 the answer key
stale-below: nothing
known-rot: none
related-designs:
  - ../PLAN_Tutorials.md — OWNS the queue (reserve R9) and its outline; this file is T19's takes
  - ../../designs/naval/DESIGN_Shipboard_Aviation.md — aero OWNS the carrier's air half (the helo's and the jet's recovery onto her)
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md — §8 her flight deck; §8a (this walk, CE-6629) a body born on her deck or on the water
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — the Home runway tab (this walk, CE-6630: a helicopter, a deck)
  - ../../UX/DESIGN_Mission_Plan_Editor.md — OWNS the Orders tab (Wait, Move, Return to base, Move up)
-->
# Tutorial T19 — The carrier

Walked through the editor UI only (`POST /ui/input` with `mapClick` / `mapDrag` / `drag` / `text`), editor on `ui`. ⭐ Every take is a gesture a
person makes; ⛔ no scenario file is edited and no authoring route is used. ⭐ What it teaches: a carrier at sea, a jet off her bow, a helicopter
with men aboard lifting off her moving deck — and the home base being the ship.

⚠ **Models at the start** (PLAN §1, one run each): `nv-carrier-deck` 10/10 · `nv-carrier-heli-ride` 5/5 · `nv-carrier-heli-land` 4/4 ·
`nv-carrier-heli-launch` 4/4 · `nv-carrier-jet-launch` 3/3 · ⛔ `nv-carrier-plane-recovers-underway` 4/5 (F3: she never steams) ·
`nv-carrier-jet-round-trip` 5/10 (R1 = aero's CE-14029) — the two reds are aero's
([NOTE](../../blueprints/batches/NOTE_Ui_To_Backend_Aero_Birth_On_Water_And_Decks.md), [NOTE](../../blueprints/batches/NOTE_Ui_To_Aero_Helo_Recovery_Underway_Never_Lands.md)).

⛔ **Three editor gaps had to be fixed on the way** (§2): a ship was born on the sea bed and an aircraft under her deck (CE-6629); a helicopter
could not be given a home, and her deck could not be anyone's (CE-6630); plus *Edit ▸ Delete* (CE-6592) used throughout.

## 1. The takes

| # | type | on screen — the gesture | subtitles (≈ 3 s each) | walked |
|---|---|---|---|---|
| 19.1 | 🖥 | Start ▸ *New scenario…* ▸ type *coast* ▸ OK ▸ folder `tutorials` ▸ name `tut-19-the-carrier` ▸ Create | The sea. | ✅ |
| 19.2 | 🖥 | middle-drag the map to the sea; right-click (1250, 220) ▸ *Add Entity ▸ Friendly…* ▸ *Aircraft carrier (CVN-65)* ▸ *Place on map* ▸ click ▸ Esc ▸ rename *Carrier* | An aircraft carrier — her flight deck 19.5 m above the water. | ✅ after CE-6629 (she was born on the sea bed, z −25). Born facing north, with her two crew |
| 19.3 | 🖥 | *Add Entity ▸ Friendly…* ▸ search *A-10* ▸ *A-10C Thunderbolt II* ▸ *Place on map* ▸ hold **Shift** and drag from her stern (1250, 85) toward her bow ▸ Esc ▸ rename *Jet* | A jet parked at her stern, facing the bow. | ✅ (Shift parks an aircraft; without it, it is placed flying) |
| 19.4 | 🖥 | *Jet ▸ Home runway* ▸ *cvn65-flight-deck · 36/18 (310 m)* | Home is her deck. | ✅ after CE-6630 (her deck was not in the list) |
| 19.5 | 🖥 | *Add Entity ▸ Friendly…* ▸ search *doors off* ▸ *UH-60A Black Hawk (doors off)* — **Seats 12** ▸ *Place on map* ▸ **Shift**-click her port side ▸ Esc ▸ rename *Helo* | A troop helicopter parked on her deck, its door gunners in place. | ✅ after CE-6629 (born under her). ⚠ the plain *UH-60A Black Hawk* has no seats — *Board…* into it says nothing (P3, §2) |
| 19.6 | 🖥 | *Add Entity ▸ Friendly… ▸ Rifleman* ▸ two clicks on her deck ▸ Esc; each ▸ *Unit ▸ Aboard ▸ Board… ▸ List… ▸ Helo* ▸ OK | Two riflemen climb in. | ✅ (a map pick on the deck hits her, not the helo — use *List…*; the list offers every unit, not only what can carry them — P3) |
| 19.7 | 🖥 | *Carrier ▸ Orders ▸ + Add task ▸ Move* ▸ type **1250, 570**, speed **4**, radius **20**; *+ Add task ▸ Wait* ▸ ⋮ *Move up* ▸ **0.5** min ▸ Apply | She lies stopped half a minute, then sails north. | ✅ (dragging a task's handle did not reorder it; ⋮ *Move up* does — watch, §2) |
| 19.8 | 🖥 | *Jet ▸ Orders ▸ + Wait* **0.1** min *+ Move* **1250, 4300, 600**, speed **150** ▸ Apply | The jet goes first, off the stopped ship. | ✅ (a launch off her while she is UNDER WAY does not roll — §2, NOTE to aero) |
| 19.9 | 🖥 | *Helo ▸ Home runway* ▸ her deck; *Orders ▸ + Wait* **0.8** min *+ Move* **1250, 900, 150**, speed **30** *+ Return to base* ▸ Apply | Then the helicopter, off her moving deck. | ✅ after CE-6630 (no Home runway tab for a helicopter) |
| 19.10 | 🖥 | *File ▸ Save*; Play | The jet rolls off her bow and climbs; she gets under way; the helicopter lifts off her moving deck with the men inside and flies north. | ✅ in the key (§3) |
| 19.11 | ⏸ | (watch) the helo comes back and lands on her; the men step off | Home again. | ✅ lands on her deck wherever she has sailed, about 112 s (aero CE-14032, [NOTE](../../blueprints/batches/NOTE_Aero_To_Ui_The_Helicopter_Comes_Home.md)); the men stepping off: not checked |

## 2. What the walk found

| id | what | resolved |
|---|---|---|
| [CE-6629](../../blueprints/Blueprint_Issues_Tracker.md) | ⛔ a ship placed on the sea was born on the SEA BED (z −25); an aircraft clicked onto her deck was born under her, never boarded; an aircraft placed flying over her was 5 m up (bed + 30) | ✅ the one birth-level place rests a level-0 birth on the water or a moving deck (DESIGN_Vehicles_With_Decks §8a; cross-lane, NOTE to backend + aero) |
| [CE-6630](../../blueprints/Blueprint_Issues_Tracker.md) | ⛔ *Return to base* fits a helicopter but needs a home; the **Home runway** tab was fixed-wing only and listed only the terrain's runways | ✅ offered for rotorcraft; lists her deck (`FramePoses.RunwaysWith`) |
| CE-6592 (used) | *Edit ▸ Delete* — the walk deleted and re-placed units from the ORBAT tree | ✅ built earlier today |
| NOTE → aero | the helo's *Return to base* onto a carrier that has MOVED never lands; `nv-carrier-plane-recovers-underway`'s F3 is red, so it never tests it · a jet's take-off roll off her while she sails does not start | ✅ the helo half fixed by aero (CE-14032; key H3 ends 105 s, new H4 "back aboard"); also CE-14037 (a hand-placed helo on a moving deck destroyed at lift-off) · the jet's roll: not answered |
| P3 (CE-6592) | *Board…* into a vehicle with no seats (UH-60 400) does nothing, then a stale *"Embark got no answer"* toast · the *Board… List…* offers every unit · the carrier draws as a point symbol in 2-D, not her deck outline (deck placement is blind) · the deck runway is named after its template (`cvn65-flight-deck`), not the ship · the Playable slot keeps the old name after a rename · deleting the carrier leaves her two crew standing · the carrier's gallery picture is a plain box · a task handle drag did not reorder | noted |
| watch | `assets/terrain/coast/preview.jpg` was deleted from the working tree once during the walk (restored from git) | watch |

## 3. The answer key

`scenarios/tutorials/tut-19-the-carrier` — the scenario the walk saved (description = What · Judge), `checks.json` 9 rows, `runFor` 150.
**✅ PASS 9 / 9** (`scripts/scenario-regression.sh tut-19-the-carrier`, `2026-12-24`, ui `c70a7c90f`+).

| row | kind | what | t |
|---|---|---|---|
| C1 | outcome | she sails north more than 250 m | 150 s |
| H1 | ⭐ realism | the helo rides her while parked, before it lifts off (aboard, standing) — ⚠ first marked at 46 s, once she is under way (it was 0.25 s before the helo was dragged to her port side): watch | 46.25 s |
| H2 | outcome band | it lifts off her MOVING deck and climbs past 100 m | 59.5 s |
| H3 | ⭐ realism | ... and has left her | — |
| R1 | ⭐ realism | the helo is never below her deck | — |
| P1 | ⭐ realism | the riflemen ride inside it (Rifleman 1 up with it) | 59.5 s |
| J1 · J2 | outcome | the jet is airborne off her bow and climbs well above her deck | 150 s |
| R2 | ⭐ realism | the jet never touches the water | — |
| ⏸ | — | the helo's landing back on her and the men stepping off; the jet's recovery | aero |


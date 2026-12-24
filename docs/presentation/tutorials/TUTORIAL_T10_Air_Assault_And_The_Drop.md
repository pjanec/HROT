<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 and §2 — what it teaches and the INVENTORY; §3 takes are filled by the walk
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §3.7 T10's outline (this) · §2b B3
  - docs/presentation/tutorials/TUTORIAL_T10b_Heavy_Drop_Raid.md — the C-130 raid that FOLLOWS this (CE-13184); this one teaches the waypoint Hold it reuses
  - docs/presentation/tutorials/TUTORIAL_T8a_APC_Dropoff.md — the ground version of the same idea: carry, arrive, let them out
-->
# T10 — Air assault and the drop  *(queue B3, CE-13173)*

## 1 · ⭐ What it teaches, in one line each

| | |
|---|---|
| ⭐⭐ **a waypoint carries the ORDER TO ACT, not just a place** | the whole tutorial turns on **`Hold`** on one waypoint: **`Unload`** sets the aircraft down and lets the squad out; **`Drop`** puts them out of the door in flight |
| ⭐ **the two are the same gesture on the same control** | *Edit Route* ▸ click the waypoint ▸ the Waypoint Editor's `Hold` — ⇒ a person who learns one has learned the other |
| ⭐ **height is part of the plan** | the assault route runs at the deck; the drop route runs at **`HeightAgl: 400`** — set on the same waypoint, next to `Hold` |
| ⭐ **what happens after the aircraft leaves is a SEPARATE order** | the squad's own march to its objective; ⛔ the aircraft's plan does not contain it |

## 2 · ⭐⭐ INVENTORY — **read from the model scenarios before writing a take** *(the rule: enumerate, do not assume)*

⭐ **Queries run** *(the checkable artefact)*: `search_graph {"name_pattern":".*AirDrop.*","label":"Class"}` → **total 5** (`AirDropBehavior` `Hrot/Subsystems/Hrot.AI.Behaviors/Brains/AirDropBehavior.cs:59-303`, `AirDropParams` `:28-37`, + 3 map-definition types) · `search_graph {"name_pattern":".*Parachute.*|.*Canopy.*","label":"Class"}` → **total 6** (`Fdp.Toolkits.Motion.CanopyFlight` `FDP/Toolkits/Fdp.Toolkits/Motion/CanopyFlight.cs:12-116`, `Map3D.DescentDraw.CanopyPiece`, …) · plus `search_code "Hold"` over `scenarios/`, and both models read end to end.
⇒ ⭐ **the drop is ONE behaviour (`AirDropBehavior`) with ONE params type**, and the canopy is a shared FDP motion model — ⛔ nothing for a tutorial to add or duplicate; the teaching is entirely in the WAYPOINT.

| model | what it actually contains |
|---|---|
| ✅ **`ua-air-assault`** *(9 entities, `test-town`)* | `UH-60 (doors off)` (TKB **404**) with **6 passengers already in its `PassengerBuffer`** · `Behavior: FollowRoute {routeEntityId, Speed: 15}` · `Insertion route` (TKB **8802**) = **`[{190,340, TargetSpeed 10, Hold: "Unload"}, {380,390, TargetSpeed 30, HeightAgl 40}]`** · `Air assault squad` (302) with `Behavior: SquadMarch {Objective: [200,195], Shape: 0, Spacing: 4}` |
| ✅ **`ua-airborne-drop`** *(11 entities)* | `UH-60 (doors off)` + 8 × `Paratrooper` (TKB **204**, each `IsEmbarkedTag`) · `Drop route` = **`[{-300,300, HeightAgl 400}, {0,300, HeightAgl 400, Hold: "Drop"}, {500,300…}, {900,300…}]`** · `Airborne squad` carries an `Sop` |
| ⚠ **`ab-c130-heavy-drop-raid`** | **belongs to T10b**, not here (coordinator's handoff, CE-13184). ⚠ Its terrain `airfield` **imports on first use (~3 min measured)** and a cold verify gives up at 30 s — warm it before trusting a red |

⭐⭐ **Both aircraft are the UH-60 (404).** ⇒ the drop half does **not** need the C-130, which is why T10b exists separately.
⛔ **Neither model gives the squad its post-landing order through a MISSION TASK** — the behaviour is on the unit (`SquadMarch`, `Sop`). ⚠ The walk must find out what the UI offers here; that is a question for the walk, not an assumption.

## 3 · Takes — ⏳ **to be filled by the walk**

⭐ Prerequisite now MET: setting a waypoint's `Hold` through the UI was blocked by **CE-18019** (a click in the Waypoint Editor dragged the waypoint); fixed and verified `2026-12-24` (**CE-18029**).
⭐ The driving order that works (measured, worth repeating here because it cost an hour):
`POST /selection {"entity": <route>}` → `POST /ui/map/menu {"unit": <route>}` → ⭐ **`Edit Route`** → `POST /ui/map/menu/choose` → `mapClick` the waypoint ⇒ the panel publishes `##speed` `##kind` `##height` `##hold`.

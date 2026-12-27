<!--STATUS
state: LIVE
updated: 2026-12-27
build-state: DESIGN — nothing built, nothing dispatched
current-answer: §1 the finding that drives it · §2 the four pieces · §3 what it probably also fixes
stale-below: none
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Fast_Craft_And_Low_Flying_Motion.md — OWNS the stack inventory (models, navigation, behaviours) this builds on
  - DESIGN_Water_And_Boats.md — OWNS boat motion and the hull parameters
  - ../air-attack/DESIGN_Air_Operations.md — OWNS the aircraft route whose CORNER-SPEED rule this proposes to port
  - ../terrain/PROPOSAL_Archipelago_Scenario_Showcase.md — the race and chase scenarios this would serve
-->
# DESIGN — RACING AND PURSUIT for fast craft: **boats need the corner model aircraft already have**

🔒 **User, `2026-12-27`:** *"do we need something more for the jet ski and speedboat and helicopter movement dynamics for the chasing/overpassing/sharp turns, and
'racing' behaviors for those?"*

## 1. ⭐⭐⭐ The finding — **a boat does not anticipate a corner at all**

📐 Measured `2026-12-27`, and the contrast is exact:

| | **a boat** (`NavalMotionModel`) | **an aircraft** (`RotorcraftModel`) |
|---|---|---|
| corner speed | `HardTurnSpeedMps = FullRudderMps × 1.5` = **3 m/s**, a flat clamp | ⭐ **`v² κ ≤ g·tan(bank)`** — the real relation (`RotorcraftModel.cs:38`) |
| when | ⛔ **only once it is ALREADY more than 60° off course** (`NavalMotion.cs:292`) | ⭐ *"slowed for the curve **AHEAD** and for the next stop"* (`:478`) |
| so it | ⛔ **blunders into the corner at full speed, then crawls at 3 m/s** | ⭐ arrives at the corner already at the right speed |

⇒ 🔒 **A boat has no corner-speed model. The aircraft one is exactly what it needs** — with a lateral-acceleration limit in place of a bank angle.
⭐⭐ **This is a PORT, not an invention**, and it is the whole of the racing problem's physics half.

## 2. ⭐⭐ The four pieces

| # | piece | size | |
|---|---|---|---|
| **R1** | ⭐⭐⭐ **corner speed with lookahead for `NavalMotionModel`** — `v² κ ≤ a_lat`, where `a_lat` is the hull's lateral limit (📐 the fleet already sits at ~1 g: speedboat 0.96, RHIB 1.06, CB90 0.89; the jet ski's 60 °/s implies 3.2 g at top speed, §3 of the motion design) ⇒ ⛔ **retire the 60°/3 m/s clamp** | **medium** | 🔒 **the one piece that matters.** Without it there is no racing line, because the craft cannot carry speed through a bend |
| **R2** | ⭐ **overtaking** — a pursuer that comes alongside and passes rather than sitting on a stern | medium | ⭐ **`BoatDuel` already closes** and keeps a bearing (50° off the bow outside its band); ⇒ an overtake is *that steering with a different goal* — a line to pass, not a line to fight |
| **R3** | a **race** — a course, laps, positions, a finish | small | ⚠ **no lap notion exists**; ⭐ a first cut is **time-to-waypoints**, which the scenario grammar already judges. ⛔ Do not build laps before a race is wanted |
| **R4** | ⭐ the **helicopter** needs none of R1 — ⭐ it already has the corner model. ⛔ What it lacks is **terrain obstacle avoidance** | — | 📄 `DESIGN_Fast_Craft_And_Low_Flying_Motion` §2 G2; ⚠ unchanged by this design |

## 3. ⭐⭐ What R1 probably ALSO fixes — **an unexplained measurement**

📌 `2026-12-27`: a jet ski ordered 600 m, with the order asking for its full **30 m/s**, **never exceeded 10 m/s**, and I could not explain it
(`NOTE_Aero_To_Backend_The_Jet_Ski_Will_Not_Run_At_Its_Top_Speed`).

⇒ ⭐⭐ **A craft that does not anticipate corners, and is clamped to 3 m/s once 60° off course, behaves exactly like that.** 🔒 **R1 is now the leading candidate
for that cap**, and it would be tested by the same probe — ⚠ **a candidate, not a conclusion**: I have not measured the boat's course error during that run.

⇒ ⭐ **If R1 does explain it**, then one port fixes the racing physics AND the reason the fastest hull in the game cannot use its speed.

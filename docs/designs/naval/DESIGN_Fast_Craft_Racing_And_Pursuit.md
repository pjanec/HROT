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

## 3. ⛔⛔ RETRACTED — **there was no speed cap; my measurement was vacuous** *(backend `CE-3905`, `2026-12-27`)*

⚠⚠ **This section claimed R1 was "the leading candidate" for a jet ski that would not exceed 10 m/s. There was no such cap.**

🔒 **Backend measured it live**: ordered 600 m at `speed: 30`, the ski's `NavigationIntent.TargetSpeed` was 30 and its `SimVelocity` **29.98 m/s after 10 s**;
in the verify run it passes 25 m/s at 8.5 s. ⇒ ⛔ **the craft was never stuck — my ROWS were.**

| 🔒 the defect, exactly as they put it | |
|---|---|
| ⛔ **my `S10` was a ONCE row** — `SimVelocity.Linear.1 > -10` | ⭐ **true at t 0 while the ski stands still**, so it passed whatever the ski did afterwards. ⚠ *"A 'never exceeds' check has to be a `never` cue."* |
| ⛔⛔ **and my `W` (turn-width) rows have the SAME shape** | ⇒ 🔒 **the 1.07 g turn reading is unmeasured too**, and ⭐ **the 3.2 g question is OPEN AGAIN** — and now sharper, because the ski really does reach 30 m/s |

### 3.1 ⭐ What survives, and what does not

| | |
|---|---|
| ✅ **§1 stands** — a boat has no corner-speed model, and slows only past 60° to a flat 3 m/s | ⭐ that is a **CODE READ** (`NavalMotion.cs:292`, `:62`), not a measurement ⇒ untouched by this |
| ✅ **R1 is still worth building** | ⭐ on its own merits — a racing line needs carried speed through a bend. ⛔ But **not** on the story that it fixes a cap |
| ⛔ **R1 explains the cap** | **DEAD.** There was no cap |
| ⭐⭐ **and a real question comes BACK** | 🔒 **does the jet ski pull 3.2 g in a full-speed turn?** ⚠ Unknown — my attempt to answer it measured nothing. ⭐ It needs a `never` cue, and it matters more now that 30 m/s is reachable |

🔒 **The lesson, recorded because it is the THIRD time today:** ⛔ a row that is true at t 0 passes for ever. ⭐ **A "never exceeds" is a `never` cue; an "it reached"
is a once row — and I wrote the second where I meant the first**, in the LAG/OVER probes, in the ferry's stale gate, and here. ⚠ **Backend caught this one, not me.**

## 4. ✅ THE 3.2 g QUESTION, MEASURED PROPERLY — **it never arises, and §1's clamp is why** *(aero, `2026-12-27`)*

⭐ `nv-jet-ski-carve-g` (new, PASSES) — **every width row a `never` cue taken after 38 s**, so it sees the reversal and not the run-in. ⛔ The fix for exactly the
once-row defect `CE-3905` caught.

```
✅ SPEED  it really did pass 25 m/s before the turn        (t 8.5 s)   ← a once row, ON PURPOSE: "did it ever"
✅ W20    it NEVER swings more than 20 m off the line during the reversal
   (W40 · W60 · W80 · W120 · W200 all hold too)
```

### 4.1 📐 What the 20 m swing means

| if it turned at… | radius | lateral g |
|---|---|---|
| **30 m/s** (its speed on the straight) | ≤ 10 m | ⛔ **9.2 g — implausible** |
| 30 m/s at its registered 60 °/s | 28.6 m | 3.2 g — ⛔ **but then the swing would be 57 m, and W20 holds** |
| ⭐ **the clamp, 3 m/s** (`HardTurnSpeedMps`) at 60 °/s | **2.9 m** | ⭐ **0.32 g — and a 5.7 m swing, comfortably inside W20** |

⇒ 🔒 **The ski does NOT carve at 30 m/s. It slows hard and pivots.** ⭐⭐ **The 3.2 g worry is unfounded** — the case never arises, because §1's flat clamp
takes the speed away first.

| ⚠ what is measured and what is inferred — stated plainly | |
|---|---|
| ✅ **measured** | it passed 25 m/s on the straight; its swing in the reversal never exceeded 20 m |
| ⚠ **inferred** | **that it slowed to roughly the clamp.** 📐 The arithmetic leaves little room — 9.2 g is not a boat — ⛔ **but I measured the SWING, not the speed DURING the turn.** A row on speed-while-turning would close it |

### 4.2 ⭐⭐ And this is direct evidence FOR R1

🔒 **A 180° reversal at full throttle becomes a 3 m/s pivot.** ⇒ ⭐ that is §1's clamp, visible in a scenario rather than only in the source — ⛔ and it is exactly
what makes racing impossible: **a racer carries speed through a bend; this craft stops to turn.**

⇒ ⭐ **R1 is now supported by a VALID measurement**, which is what §3's retracted claim never had. ⚠ **Note the difference**: §3 claimed the clamp explained a cap
that did not exist; **§4 shows the clamp doing something real and undesirable.**

<!--STATUS
state: LIVE
updated: 2026-12-17
build-state: DESIGN (an IDEA for the user to revise — not dispatched to any lane)
current-answer: §1 goal, §2 the decision flow, §3–§5 the three parts, §6 scenarios, §7 open questions, §8 the review
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - PLAN_Modern_Front.md — the programme; this is MF-3a (soldiers vs drones) + MF-3b (stillness / camouflage); §11.1 the dugout
  - DUGOUT_Geometry.svg — the roofed hole this idea hides men in (CE-13020)
  - ../../RESEARCH_Modern_Battlefield.md — the evidence: "report, do not shoot", ~25 % small-arms success, drones bait defenders
  - ../../DESIGN_Sensors_And_Doctrine.md — §5.7 OWNS the acquisition delay this idea extends (CE-3260)
  - ../vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the drone: flight, dive, recon orbit, bomber, target pick
  - ../../OVERVIEW_Behaviour_Building_Blocks.md — the "hide from a drone" row (ShelterFromAir, the SOP rows)
-->
# IDEA — against drones: hide first, keep still, fire last

## 1. Goal

On a drone-saturated front a soldier survives by **not being found**. An AI drone (or one a player flies) should find men the way its
operator does — by what its camera shows, mostly by **movement**; a soldier should **hide, freeze and report**, and fire at a drone only
as a **last resort**. A player who hides well survives; one who runs about or shoots at every drone is struck.

⚠ **Drones only.** Air defence against AIRCRAFT (an AA gun or a SAM against a plane or helicopter) is unchanged — the `EngageAircraft`
row stays as it is. The exception is for **small unmanned drones** (`IsUnmannedAir`, `DroneBattery.cs:33`).

## 2. The decision flow

```mermaid
flowchart TD
  S[air contact heard or seen] --> K{small unmanned drone?}
  K -- no: aircraft --> AA[unchanged: AA weapon engages, others take cover]
  K -- yes --> AD{dedicated anti-drone system?}
  AD -- yes --> ENG[engage the drone - its job]
  AD -- no --> H[hide: hole, dugout roof, trees - freeze - report to the squad]
  H --> A{the drone attacks HIM: diving or hovering over him, close?}
  A -- no: watching / passing --> HOLD[stay hidden, hold fire]
  A -- yes --> G{drone gunner, or nowhere better to hide?}
  G -- yes --> F[fire at it - last resort]
  G -- no --> HOLD
  F --> R[firing reveals him for a few seconds]
```
*What the picture shows that prose hid: firing sits at the END of two "yes" answers, and the aircraft branch leaves the existing rule
untouched.*

## 3. The soldier — what exists, what changes

| | today (measured) | the idea |
|---|---|---|
| hide | ✅ `ShelterFromAir`: overhead cover (`FindShelter` = `OverheadCoverTest`), else keep moving; in a hole crouch and hold (`ShelterFromAirNodes.cs:114-127`, H-3) | unchanged; the dugout roof is found as overhead cover (⛔ not measured — the scenario proves it) |
| fire while hiding | ⚠ fires at a SEEN drone when `MayFireAtDrone` allows: a rifle inside 20 m, a shotgun in its range, **an MG at any range** (`ShelterFromAirNodes.cs:241-246`) | fire only when the drone **attacks him** (diving / hovering over him, close) — an MG included; never small arms at a watching recon drone |
| roles | `AirDefenceWeapons.IsDroneGunner` exists (`AirDefenceWeapons.cs:122`) | the drone gunner fires at an attacking drone in his range; the others stay down |
| report | the squad's shared contacts exist (a recon drone's memory joins them, FPV §5c) | the sky-watcher reports the drone; nobody fires to "report" |

## 4. The drone — how it sees (exists) and what is added

| | today (measured) | the idea |
|---|---|---|
| its camera | ✅ the soldier's own eye sensor, 1 500 m (`NedTkbCatalog.cs`, the FPV type) | unchanged |
| the sight test | ✅ lines to the body points of his stance (standing 3, crouched 3, prone 2; `LosStrategies.cs:496-503`) through ground, walls, slabs (the roof), vegetation (transmittance, blocked below 0.5) | unchanged |
| cadence | sensors refresh on an interval, never every frame; broadphase range · FOV · nearest 32 (`VisualPerception.cs:106-147`) | unchanged |
| recognition | ✅ delay = 2 s × (range term + (1 − share of points showing)) × observer skill (`Acquisition.cs:65`, Sensors §5.7) | **× a concealment factor** — §5 |
| target choice | ✅ identified hostiles only; freshness × damage × (vehicle 1, person 0.3) (`DroneTargets.Pick`) | unchanged |

## 5. The concealment factor — stillness is what makes camouflage work

| his state | how hard to recognise |
|---|---|
| moving — **or has just fired** (a few seconds) | normal; camouflage barely helps |
| still, in the open | a little harder |
| still, camouflaged | much harder |
| still, camouflaged, in a hole or behind leaves | very hard |

- ONE factor in the ONE acquisition rule ⇒ every observer has it (drones, soldiers, the player's enemies); no drone-only code.
- Inputs: camouflage = his type's kit · in a hole = `FightingPositionOccupant` (replicated, R-4405: no terrain read) · leaves = the trace's
  transmittance (already computed) · still = no movement for a few seconds · fired = the last few seconds.
- It only LENGTHENS the delay — never a random "maybe seen" (deterministic, R-4277).
- ⛔ Not measured: which component gives perception a target's speed. Values are design values to tune.

## 6. The scenarios (machine-checked rows)

| scenario | rows |
|---|---|
| `front-dugout-vs-bomber` | an overhead drone sees the man crouched in an open foxhole, not the man under the roof · a bomb beside the dugout does not hurt him · a lone man runs under the roof when a drone comes |
| `front-still-vs-recon` (new) | three camouflaged men at one range under a circling recon drone — still in a foxhole / the same, moving after 60 s / walking in the open: the walker is recognised first, the still man not at all, the mover soon after he moves |
| `front-hold-fire` (new) | a recon drone circles over an MG hole: nobody fires, nobody is recognised · an FPV dives at the hole: the drone gunner fires, the others stay down · variant: a man fires at the recon drone ⇒ the hole is recognised soon after |

## 7. Open questions for the user

1. The dugout's open side: away from the enemy (lean) or toward it.
2. The four stillness levels — right strength order?
3. Thermal (night) cameras: does stillness help there too? (lean: later)
4. Out of scope here: recon sighting → report → strike after a delay (MF-2a).

## 8. Independent review against the research

*(pending — an independent reviewer checks §1–§6 against [RESEARCH_Modern_Battlefield.md](../../RESEARCH_Modern_Battlefield.md))*

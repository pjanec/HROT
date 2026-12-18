<!--STATUS
state: SUPERSEDED
superseded-by: DESIGN_Drone_War_Behaviours.md (2026-12-17 — the idea, its review and the user's revisions are folded in there; §8 here keeps the review)
updated: 2026-12-17
build-state: DESIGN (an IDEA for the user to revise — not dispatched to any lane)
current-answer: §1 goal, §2 the decision flow, §3–§5 the soldier and the drone's sight, §6 scenarios, §7 open questions, §8 the review (RV-1…RV-5 folded in), §9 the drone types, §10 the AI drone's behaviour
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
as a **last resort**. A player who hides well survives; one who runs about or shoots at every drone is struck. The AI drone, in turn,
flies its kind's job — the recon drone watches and reports, the FPV hunts, the bomber works static positions at night (§10).

⚠ **Drones only.** Air defence against AIRCRAFT (an AA gun or a SAM against a plane or helicopter) is unchanged — the `EngageAircraft`
row stays as it is. The exception is for **small unmanned drones** (`IsUnmannedAir`, `DroneBattery.cs:33`).

## 2. The decision flow

```mermaid
flowchart TD
  S[air contact heard or seen] --> K{small unmanned drone?}
  K -- no: aircraft --> AA[unchanged: AA weapon engages, others take cover]
  K -- yes --> AD{dedicated anti-drone system?}
  AD -- yes --> ENG[engage the drone - its job]
  AD -- no --> H[hide: roof or hole a few metres away, else go to ground and freeze - report to the drone cell]
  H --> A{the drone attacks HIM: diving or hovering over him, close?}
  A -- no: watching / passing --> HOLD[stay hidden, hold fire]
  A -- yes --> G{drone gunner, or nowhere better to hide?}
  G -- yes --> F[fire at it - last resort]
  G -- no --> HOLD
  F --> R[firing gives his position away - the enemy keeps it]
```
*What the picture shows that prose hid: firing sits at the END of two "yes" answers, and the aircraft branch leaves the existing rule
untouched.*

## 3. The soldier — what exists, what changes

| | today (measured) | the idea |
|---|---|---|
| hide | ✅ `ShelterFromAir`: overhead cover (`FindShelter` = `OverheadCoverTest`), else keep moving; in a hole crouch and hold (`ShelterFromAirNodes.cs:114-127`, H-3) | a roof or hole **a few metres away** ⇒ go there; else **go to ground and freeze** where he is (RV-1: "daylight movement forbidden by default", research L149; "go to ground", L191). The dugout roof is found as overhead cover (⛔ not measured — the scenario proves it) |
| fire while hiding | ⚠ fires at a SEEN drone when `MayFireAtDrone` allows: a rifle inside 20 m, a shotgun in its range, **an MG at any range** (`ShelterFromAirNodes.cs:241-246`) | fire only when the drone **attacks him** (diving / hovering over him, close) — an MG included; never small arms at a watching recon drone |
| roles | `AirDefenceWeapons.IsDroneGunner` exists (`AirDefenceWeapons.cs:122`) | the drone gunner fires at an attacking drone in his range; the others stay down |
| report | the squad's shared contacts exist (a recon drone's memory joins them, FPV §5c) | the sky-watcher reports the drone **to the drone cell**, not only the squad (L171); nobody fires to "report" |
| sky-watch | ⛔ no role | one man per fireteam watches the air; in a hole one watches while one sleeps (L90, L92) — the watcher's sensor faces up and he is the one who reports |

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
| moving | normal; camouflage barely helps |
| **has fired** | he is not just easier to see: the enemy that saw or heard it **keeps the position** (RV-2, L171) — it stays in its memory / report, not a few-second window |
| still, in the open | a little harder |
| still, camouflaged | much harder |
| still, camouflaged, in a hole or behind leaves | very hard |

- ONE factor in the ONE acquisition rule ⇒ every observer has it (drones, soldiers, the player's enemies); no drone-only code.
- Inputs: camouflage = his type's kit · in a hole = `FightingPositionOccupant` (replicated, R-4405: no terrain read) · leaves = the trace's
  transmittance (already computed) · still = no movement for a few seconds · fired = the last few seconds.
- It only LENGTHENS the delay — never a random "maybe seen" (deterministic, R-4277) — and it is **CAPPED**: a drone that keeps watching long enough
  still finds a still, hidden man (RV-3: 1 000–1 500 recon orbits a day, L64; dummy positions exist because real ones are found, L92).
- The camouflage part applies to **daylight cameras only**; a thermal camera keeps its own rules (RV-4: bombers fly at night, thermal defeats
  visual camouflage, L78).
- ⛔ Not measured: which component gives perception a target's speed. Values are design values to tune.

## 6. The scenarios (machine-checked rows)

| scenario | rows |
|---|---|
| `front-dugout-vs-bomber` | an overhead drone sees the man crouched in an open foxhole, not the man under the roof · **a grenade-class drop** beside the dugout does not hurt him (RV-5: a 10–40 kg bomb would, L70) · a lone man runs under the roof when a drone comes |
| `front-still-vs-recon` (new) | three camouflaged men at one range under a circling recon drone — still in a foxhole / the same, moving after 60 s / walking in the open: the walker is recognised first, the still man not at all, the mover soon after he moves |
| `front-hold-fire` (new) | a recon drone circles over an MG hole: nobody fires, nobody is recognised · an FPV dives at the hole: the drone gunner fires, the others stay down · variant: a man fires at the recon drone ⇒ the hole is recognised soon after and stays known · **a drone makes low passes to bait fire: nobody fires** (L92, L162) |

## 7. Open questions for the user

1. The dugout's open side: away from the enemy (lean) or toward it.
2. The four stillness levels — right strength order?
3. Thermal (night) cameras: does stillness help there too? (lean: later)
4. Out of scope here: recon sighting → report → strike after a delay (MF-2a).

## 8. Independent review against the research

*(`2026-12-17` — an independent reviewer, given only this file and [RESEARCH_Modern_Battlefield.md](../../RESEARCH_Modern_Battlefield.md);
the coordinator spot-checked its load-bearing lines L39 · L74 · L78 · L149 · L191.)*

**Supported by the research:** hide in covered holes (L53, L148) · report, do not shoot; fire only at close range (L92, L171) · drones
bait defenders into firing (L92, L162) · ~25 % small-arms success when the position is the target (L92) · dedicated anti-drone systems
engage (L92, L165) · firing gives the position away (L92, L171).

**Beyond the research (plausible, not sourced):** movement as the MAIN cue (only "leaf fall exposes movement", L39) · the designated drone
gunner (the report has an air-WATCHER, L90) · the 1 500 m camera (the report: transparency within 3 km, L22).

**Against the research — the revisions (RV-1…RV-5 folded into §2–§6, user `2026-12-17`; RV-6 → the FPV design's owner):**

| # | the idea said | the research | proposed revision |
|---|---|---|---|
| RV-1 | no overhead cover ⇒ keep moving (today's `ShelterFromAir`) | "daylight movement forbidden by default" (L149); "dismount … when a drone is overhead; go to ground" (L191) | no roof near ⇒ **go to ground and freeze** under any concealment; move only to cover a few metres away |
| RV-2 | firing reveals him "for a few seconds" | it reveals the **position** (L171) | firing gives the enemy a contact that lasts (held in its memory / report), not a short window |
| RV-3 | a still man is "not recognised at all" | 1 000–1 500 recon orbits a day (L64); dummy positions exist because real ones are found (L92) | cap the factor: a long stay under an orbit still ends in recognition |
| RV-4 | camouflage works the same at night | thermal defeats visual camouflage; bombers fly at night (L78) | the camouflage part applies to daylight cameras only (thermal keeps its own rules) |
| RV-5 | a bomb beside the dugout does not hurt him | bomber payloads 10–40 kg (L70); positions fall to "FPVs and bomb drops" (L86) | the row names the munition (a grenade-class drop), not "a bomb" |
| RV-6 | (the FPV design) a person weighs 0.3 against a vehicle's 1 | most drone strikes now land on troops (L74); crews, antennas, EW first (L167) | FYI to the FPV design's owner — not this idea's to change |

**Missed, and in scope (folded into §3 / §6):** the sky-watch ROTATION (one watches, one sleeps; one per fireteam watches the air — L90, L92) · drones that BAIT
fire with low passes, as a scenario row (L92, L162) · the report goes to the drone cell, not only the squad (L171).
**Missed, rightly out of scope:** the sighting → strike delay (MF-2a — but without it "recognised" costs nothing in these scenarios) ·
decoy positions · season / burned tree belts · EW as the common counter (a jammer is NOT the "dedicated anti-drone system" branch) ·
interceptors, fibre FPVs · netting as one more cover.

## 9. The drone types — what the TKB has, and what should differ

📐 **Measured** (`NedTkbCatalog.cs:2279-2400`, `TkbEntityTypes.cs:338-352`, the IG's U-28 in
[DRAFT_Unreal_Image_Generator.md](../IG/DRAFT_Unreal_Image_Generator.md)): three quadcopter types exist, and the sim treats them as **one airframe**.

| | FPV 403 | recon 407 | bomber 408 |
|---|---|---|---|
| DIS (unmanned air) | subcategory 200 | 201 | 202 |
| what differs today | warhead, bursts on impact · 10 min | no weapon · 30 min | drop rack of 2 M67 · 20 min |
| ⛔ the SAME for all three | body 0.35 × 0.35 × 0.15 m (`QuadcopterBody`) · 30 m/s · camera 1 500 m, at 0.1 m · heard as rotors to 300 m · 3-D symbol scale 0.3 | ⟵ | ⟵ |
| the IG draws it | 0.35 m span | 0.5 m | 1.2 m |

⚠ **Two sources disagree**: the IG has its own sizes (`HrotDpsDrone::SpanM`) while the sim's body is one 0.35 m box ⇒ a soldier's sight and a
fragment see a 0.35 m bomber the IG draws at 1.2 m. ⭐ Lean: the size lives ONCE, in the TKB body (`BodyGeometryDto`), and the IG reads it
(the shared-and-unified rule) — an unreal-ig + backend item.

**Proposed characteristics** (⚠ design values from general knowledge of the war, not from the research report — to tune):

| | FPV (attack) | recon | bomber |
|---|---|---|---|
| real kind | a 7–10-inch racing quad with a 1–3 kg charge | a Mavic-class camera quad (and, later, a fixed-wing like Orlan / Leleka) | a heavy hexa / octocopter ("Baba Yaga") |
| size | ~0.25 m | ~0.35 m | ~1.2 m |
| speed | fast, ~40 m/s (≈ 150 km/h) | slow, hovers | slow, ~15 m/s, hovers to drop |
| flies | LOW, fast approach, then the dive | HIGH, 100–300 m, out of rifle reach | 30–100 m over a static target |
| heard | loud, high whine, ~300–500 m | quiet at height, ~100 m | loud, low hum, ~500 m |
| camera | forward, short battery | **zoom**, ~3 km ("transparency within 3 km", research L22) | **thermal**, works at night (L78) |
| when | any time | any time | mostly at night (L78) |

**How a soldier tells them apart:** today a man knows a contact's TYPE once he has IDENTIFIED it (his memory's identification), and a drone
only HEARD stays anonymous. ⭐ Lean: keep that — **heard only ⇒ "a drone", treat as an attacker and hide**; **seen and identified ⇒ its kind**,
which picks his reaction (§2: a high recon drone ⇒ stay hidden; an FPV closing on him ⇒ the last-resort branch). The distinct sound, height
and speed above are what make the identification delay realistic (a high quiet recon drone is identified later than a loud FPV at 50 m).

## 10. The AI drone's behaviour — what exists, what is proposed

| job | exists (measured) | proposed |
|---|---|---|
| **recon** | ✅ `DroneRecon`: fly to a point, circle it (150 m, 80 m up); its sightings join its team's pool, the staff reports them up (`DroneReconBehavior.cs:28-35`) | fly **high** (out of rifle reach); **follow a mover**; **linger over a suspected spot** to confirm (this is what RV-3's cap pays off); return before the battery ends |
| **the kill chain** | ✅ `DroneTeam`: recon drones over the objective, the operator sends armed drones to a strike point (`DroneTeamBehavior.cs:26-34`) — ⛔ the report does not task the strike | MF-2a: a recon sighting becomes a report; the drone team strikes it after the scenario's delay (D-5) |
| **FPV hunt** | ✅ `AirArmedSearch`: fly to an area, pick from its own memory, attack, pick again (`AirArmedSearchBehavior.cs`); the dive with the operator's 0.4 s delay and 0.7 s commit (FPV §5e) | **target priority** per the research — drone crews, antennas, EW, then logistics, then troops (L167; RV-6, the FPV design's owner) · **a lost target is not forgotten**: it circles his last known spot and calls a bomber · **through the opening**: a man seen going into a dugout is attacked through its open side |
| **bomber** | ✅ `HoverDrop`: hover 30 m over the point, drop, fly back; sent again while it has a round (FPV §5d) | works **static** targets — holes, parked vehicles — **at night** with its thermal camera; drops INTO the hole; heavier munitions (L70) |
| **bait** | ⛔ | a low pass over a suspected position to draw fire; whoever fires is recognised and kept (L92, L162) |
| **survive** | ✅ a jammer downs it (CE-7014); battery ⇒ down where it is | avoid known jammers and drone gunners; go home before the battery ends |
| **deconflict** | ⛔ for drones (✅ fighters, CE-10005) | two drones do not take one target |

⭐ The order these unlock things in: **MF-2a (the kill chain)** first — without it being recognised costs nothing (the review's point) — then
the recon drone's linger / follow, then the FPV's priority and lost-target rule, then the bomber's night work, then bait.

## 11. The thermal cloak, and a drone's thermal camera *(user `2026-12-17`: "how can we model that? … do we have a thermal sensor for the drone?")*

📐 **Measured — the thermal sensor exists and is the right hook:**

| fact | where |
|---|---|
| a thermal sensor is vision's chain (range, FOV, the same body-point sight lines through ground, roofs, leaves) **plus a contrast test**: seen only when \|target's hottest part − what it is seen against\| ≥ the sensor's `MinContrastK` — a cold object on warm ground counts as much as a warm one | `ThermalPerception.cs:56-70` (`ContrastOf`, `Reaches`) |
| the hottest part = max(body, hot end, barrel); a living man's body = his CLOTHING 28 °C + up to 6 K when working hard; a fired barrel + up to 120 K | `ThermalScene.cs:244-276` (`Unit`) |
| ⚠ **the face and hands ARE warmer** — `SkinC` = 33 °C + up to 6 K exists (CE-11086, R-11023) and the 3-D map's thermal view draws the head with it, but the AI's `ContrastOf` does **not** read it yet: a deferred decision, *"adding skin would raise every man's contrast by about 5 K and move behaviour goldens"* | `DESIGN_Sensor_View.md` §5g; `ThermalPerception.cs:64` |
| ONE function for the AI sensor AND the 3-D map's thermal view | `ThermalPerception.cs:40-44` |
| who has thermal sight today: the thermal observer (1 500 m, 4 K) and vehicles that author it; ⛔ **no drone** — the three drone types set only a daylight `SensorRange` | `NedTkbCatalog.cs:1760`, `:2279-2400` |

**The face first (user `2026-12-17`: *"Are you sure that the hottest part of a soldier is his clothing? I would say it is his exposed parts, like the face and the hands and maybe the cigarette."*):**
- ⭐ the AI's contrast takes the **skin** too — max(body, **skin**, hot end, barrel) — the decision §5g left open. Refinement: the skin counts
  only when his **head point is in sight** (a man whose head is below the lip shows clothing only). Goldens move by ~5 K of contrast; judged by
  realism (R-3130), not by the old endings.
- ⏭ a **cigarette** (a tiny, very hot point — a classic night giveaway) is a later "light discipline" item, not in this slice.

**The cloak — a kit flag on the soldier, one change in the one heat function:**
- ⭐ an unmanaged, replicated kit component (`ThermalCloak`) on the man — set by the scenario (the M3 tutorial's *Thermal cloak* kit item, MF-3b);
  every node computes perception, so every node must have it.
- ⭐ in `ThermalScene.Unit`, a cloaked living body's surface — **clothing AND face** (the cloak has a hood) — = **the air's temperature + a small leak** (design values: ~1 K still, more when
  he runs; the cloak warms up over a long stay) instead of 28 °C ⇒ his contrast falls below most sensors' `MinContrastK`.
- ⭐ it hides the BODY, not the **barrel**: a man who fires is a hot spot again for ~minutes (the barrel's own cooling) — RV-2 by physics.
- ⭐ the contrast is two-sided, so a cloak at air temperature on ground the sun has warmed can show as a **cold** shape — realistic, free.
- ⭐ the AI sensor and the 3-D map's thermal view read the same function ⇒ the cloaked man looks dim on the map exactly when the drone misses
  him (no second copy). Daylight: the cloak also counts as camouflage in §5's factor.

**The drone's thermal camera — TKB data, no new code:** give the **bomber** a thermal sensor (it works at night, L78; design value ~1 000 m,
`MinContrastK` ~2 K); the recon drone stays a daylight zoom camera (a night recon variant later); a night FPV variant later.

**Scenario** `front-cloak-vs-bomber` (night): two men still in the open under a bomber's orbit, one cloaked — the uncloaked man is found and
attacked, the cloaked man is not · variant: the cloaked man fires — he is found soon after.

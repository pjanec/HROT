<!--STATUS
state: LIVE
updated: 2027-01-02 (coordinator — approved by the user: "approved the sea animals design, give it to ship"; CE-13481)
build-state: BUILT (ship, `2027-01-02`; the showcase waits for a sea terrain)
current-answer: §3 the picture · §4 decisions · §5 scenarios and success conditions · §6 stages · ⭐ §7 as built
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Animals.md — OWNS the species table, the animal behaviour (Calm / Alert / Flee …), the fixed ids and the shared creature components; this design APPENDS two species that live in the water
  - ../naval/DESIGN_Swimmers_On_The_Navmesh.md — OWNS how a swimmer finds his way (the shore band, open sea by steering); the sea animals steer the same open water, and a swimmer who sees a fin uses it to flee
  - ../naval/DESIGN_Water_And_Boats.md — OWNS the water bodies, boats and their motion; a dolphin rides a boat's bow, a shark circles one
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS what is below the surface (diving, sonar); a shark's depth is drawn, never sensed by sonar here
  - ../IG/DRAFT_Unreal_Image_Generator.md — OWNS the IG's kits: the shark and the bottlenose dolphin models (unreal-ig's note of 2027-01-01)
-->

# Sea animals — dolphins and sharks

> 🔒 **User, `2027-01-01` (through unreal-ig), verbatim:** *"sea animal models - please tell HROT to register them and to suggest their realistic sea behavior -
> dolphins doing elegant jumps when swimming on the sea, dolphins swimming by the boats, shark attacking swimmers, shark swimming in circles around a boat etc. - needs
> design first (HROT coordinator to approve with me)"* · **`2027-01-02`:** *"approved the sea animals design, give it to ship"*.

## 1. INVENTORY *(coordinator, `2027-01-02`; grep + reads; ⚠ `check_index_coverage` is not available through the CLI, so no absence is proven complete)*

| need | what exists |
|---|---|
| animal species | `AnimalSpecies` (`Animals/AnimalComponents.cs`): Cattle … HuntingDog (0–15) — land animals, birds, flocks; ⛔ nothing that lives in water |
| animal behaviour | `AnimalBehavior` (`Brains/AnimalBehavior.cs`): Calm / Alert / Flee / Recover / Rest / Guard / Crouch; the dog's attack (CE-13379) |
| a bite | `Melee.Strike` (`Combat/Melee.cs:71`) — the dog's bite (`MeleeBite`) |
| people in the water | `Swim` (`Terrain/Swim.cs`: deeper than a threshold a man swims); swimmers' way-finding (Swimmers on the Navmesh) |
| open-water steering | swimmers and boats steer the open sea (`NavalMotion`, the swimmer design) |
| a group moving as one, the same on every node | a bird flock: each bird a closed-form offset of (seed, index, sim time) (`EntityBodyLayer3D.cs:1678`, CE-4623) |
| circling a target | the helicopter orbit (`AirAttackBehaviors.cs:115`, either turn) |
| fear of a seen danger | `CivilianFearSystem` (an attacking animal in view: 0.9 within 8 m, 0.65 within 30 m — Everyday Calls §17.3) |

## 2. The proven solution, and what we take

Wildlife in simulations and games: a species is a **steering agent with a few behaviour states** (cruise, approach, flee, attack), and showy motion (a dolphin's
leap, a flock's wheel) is **procedural from the agent's pose** rather than simulated physics. ⭐ Adopted: each animal one entity with a small state machine in the
existing animal behaviour; the pod's leaps a closed-form arc like the bird flock (the same on every node and in a replay, no physics). ⛔ Rejected: a fluid /
buoyancy simulation — nothing in the training needs it.

## 3. The picture

```mermaid
classDiagram
  class AnimalSpecies { <<existing enum, APPEND>> ... HuntingDog 15 · Dolphin 16 (NEW) · Shark 17 (NEW) }
  class AnimalBehavior { <<existing>> Calm · Alert · Flee · Recover · Rest · Guard · Crouch }
  class SeaAnimalStates { <<NEW states in AnimalBehavior>> Cruise · Porpoise · BowRide · Curious · Circle · Stalk · Lunge · Retreat }
  class SeaMotion { <<NEW motion domain>> position with depth · heading · pitch · roll · open-water steering (the swimmers' way) }
  class PodLeap { <<NEW, pure>> a pod member's leap arc = f(seed, index, sim time): height 1-2 m, length 3-5 m, nose down }
  class Melee { <<existing>> Strike - the bite }
  class Swim { <<existing>> a man in deep water swims }
  class CivilianFearSystem { <<existing>> + a fin in view is an attacking animal }
  class Orbit { <<existing, AirAttackBehaviors>> circle a target, either turn }
  AnimalBehavior --> SeaAnimalStates
  SeaAnimalStates --> SeaMotion
  SeaAnimalStates ..> PodLeap : Porpoise
  SeaAnimalStates ..> Orbit : Circle (the same circle, in the water)
  SeaAnimalStates ..> Melee : Lunge (the bite)
  CivilianFearSystem ..> Swim : a swimmer who sees the fin swims for the shore or a boat
```
*What the picture shows that prose hid: the only new machinery is a water motion and eight states in the animal behaviour that already exists; the bite, the fear,
the swimming and the circling are reused — the leap is a pure function, so a replay and every node draw the same jump.*

```mermaid
sequenceDiagram
  participant S as Shark (AnimalBehavior)
  participant W as Swimmer (Civilian, Swim)
  participant F as CivilianFearSystem
  participant M as Melee
  S->>S: Cruise - just under the surface, the fin showing, away from big boats and noise
  S->>S: a swimmer in reach (a seeded chance, the scenario's rate) -> Stalk: from behind and below
  W->>F: sees the fin within 30 m -> fear 0.65, past panic
  W->>W: swims for the nearest shore or boat (Swim, the swimmers' way-finding)
  S->>M: Lunge: a fast final run, the bite within 1.5 m (after the phase, R-4212)
  M-->>W: damage (the dog's bite model, sized for a shark)
  S->>S: Retreat, then may return (a seeded chance) or Cruise
```
*What the sequence shows: the attack is the dog's attack in the water, and the swimmer's escape is the fear and swimming that exist — the only new steps are the
shark's approach from behind and below, and its retreat.*

```mermaid
graph TD
  TKB["TKB: Animal_Dolphin, Animal_Shark (NEW types), species 16 / 17"] --> SPAWN["scenario / macro places a pod or a shark in the water"]
  BRAIN["brain phase (parallel, per entity) - every brain node"] --> AB["AnimalBehavior + the sea states"]
  AB --> SM["SeaMotion (NEW) - the muscle moves the body: depth, pitch, roll, open-water steering"]
  AB -->|"bite, a follow-up after the phase"| MEL["Melee.Strike (existing)"]
  FEAR["CivilianFearSystem (existing)"] -->|"a fin in view"| CIV["the swimmer's Flee (existing Swim)"]
  SM --> WIRE["the wire: position, heading, pitch, roll, speed - the IG draws the swim cycle and the leap"]
```
*What the module view shows: every new piece runs where the animals already run (the brain phase, the muscle's motion) — no host needs new wiring.*

## 4. Decisions *(approved by the user, `2027-01-02`)*

| # | decision | why |
|---|---|---|
| SA-1 | two new species (Dolphin 16, Shark 17) and two TKB types; the IG maps them by type id | the IG draws an animal by type, as the horse and the dog |
| SA-2 | a new WATER motion (depth, pitch, roll) steering open water the swimmers' way | no animal moves in water today; pitch follows the leap's arc, roll the turn |
| SA-3 | **dolphins**: a pod of 3–8 · **Porpoise** while travelling — leaps 1–2 m high, 3–5 m long, nose down, shallow between leaps (a closed-form arc, as the bird flock) · **BowRide** — joins a moving boat and holds station at its bow at its speed for a while, then peels off · **Curious** — slows near a swimmer or a still boat, circles at a few metres, surfaces every 30–60 s | the user's list |
| SA-4 | **sharks**: **Cruise** just under the surface, the fin cutting it, away from big boats and noise · **Circle** a boat at 10–20 m, tightening slowly (the existing orbit) · **Stalk → Lunge → Retreat** on a swimmer: from behind and below, a fast final run, the bite (`Melee.Strike`), then away, maybe back | the user's list |
| SA-5 | people in the water who SEE the fin flee for the shore or a boat — the existing fear (an attacking animal in view) and swimming | one fear mechanism (ruling 9) |
| SA-6 | every choice seeded (the scenario's seed, the animal's index, sim time) | the same run twice, on every node and in a replay |
| SA-7 | the IG draws a lunge for the attack (the shark model has no bite clip) | unreal-ig's note |

## 5. Scenarios and success conditions *(R-4277; feature tests on a small sea terrain — `nav-beach` / the smallest with open water; showcases on the nice city's sea only if it has one, else a small coast)*

| scenario | the story | machine rows — ALL must pass |
|---|---|---|
| **`sa-dolphin-porpoise`** | a pod of 5 travels along the coast | ① all 5 leap: each at least one leap in 60 s, peak 1–2 m above the surface, 3–5 m long · ② between leaps each is under the surface (depth < 0) · ③ pitch follows the arc (nose up on the rise, down on the fall, ± 20°) · ④ the pod stays together (every member within 20 m of the pod's centre) · ⑤ the same leaps on a second run (seeded) |
| **`sa-dolphin-bow-ride`** | a boat cruises at 6 m/s; the pod is near its course | ① a dolphin joins the boat and holds within 5 m of its bow for ≥ 20 s at its speed · ② it then peels off · ③ nobody hits the hull (no contact) |
| **`sa-dolphin-curious`** | a swimmer treads water; the pod passes | ① a dolphin slows and circles within 10 m of him for ≥ 15 s · ② it surfaces (depth ≥ 0) at least every 60 s · ③ the swimmer is not hurt |
| **`sa-shark-circle`** | a still boat; a shark nearby | ① the shark circles the boat at 10–20 m for ≥ 60 s · ② the circle's radius shrinks over time · ③ the fin (top of the body) at the surface while it circles |
| **`sa-shark-attack`** | swimmers off a beach; a shark | ① the shark approaches a swimmer from behind (outside his view cone) · ② a final lunge: speed ≥ 2× its cruise in the last 10 m · ③ the bite hurts him (health falls) · ④ the shark retreats ≥ 30 m after the bite · ⑤ the other swimmers who SAW the fin swim for the shore or a boat (their distance to the shore falls within 20 s) · ⑥ nobody on the beach or in a boat is bitten |
| *(parallel safety — not the verdict)* | `sa-shark-attack` under `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`, `stepped-hash --threads 1,4,8` | no undeclared read; the same world at 1, 4, 8 threads |
| *(later, when the terrain has it)* `lc-showcase-sea` | a boat trip with dolphins riding the bow; a beach where a fin is spotted, the swimmers flee, a lifeguard boat comes | the rows above, on the nice city's sea |

## 6. Stages *(ship, in order)*

| stage | what | proof |
|---|---|---|
| 1 | species 16 / 17, the two TKB types (a shark ~4 m, a dolphin ~2.5–3 m), the water motion (depth, pitch, roll, open-water steering) | rails; a note to the coordinator with the type ids and DIS types for unreal-ig |
| 2 | dolphins: Porpoise (the closed-form leap), BowRide, Curious | `sa-dolphin-*` |
| 3 | sharks: Cruise, Circle, Stalk → Lunge → Retreat; the fin in view as an attacking animal for the fear | `sa-shark-*` |
| 4 | the smoke; the showcase when a sea terrain is ready | `--smoke` |

## 7. As built *(ship, `2027-01-02`, CE-13481)*

| what | where | against §3–§5 |
|---|---|---|
| the types 719 (dolphin), 720 (shark), DIS 3.4.0.200.230 / .231, class `SeaAnimal` | `AnimalTkbCatalog`, `BuiltInDisTypes`, `EntityClassTable` | as designed |
| the motion: `LocomotionClass.SeaAnimal` in a domain of its own (`MotionDomain.SeaLife`), `SeaAnimalMotionModel`, run by the boats' `NavalMotionSystem` | `Motion/SeaAnimalMotionModel.cs` | ⭐ not the domain Naval: whoever asks for that one means a vessel (a hull to go round, a route, a berth) |
| it keeps to 1.6 m of water and 1 m off every hull: the smallest turn off its way that does | `ClearWay` | the swimmers' detour keeps a state per mover; this one needs none |
| the leap: one in 9 s, 1.1–1.9 m high, from (id, sim time) | `PodLeap` | as designed; a leap broken off ends on its arc |
| ✏ the brain is its OWN machine, `SeaAnimalHsm` (`SeaAnimalBehavior`), authored: range, speed, notice, attack chance, quiet | `Brains/SeaAnimalBehavior.cs` | ⚠ §3 drew the states into `AnimalBehavior`: none of the land animal's states (graze, rest at night, alert, herd) applies, and every cow would have carried them |
| ✏ the pod has no leader: each goes the same turns at the same time round its own home | `NextPoint` | placed together they keep their places; two pods move alike at the same time |
| ✏ the circles (curious, shark) are its own `Round`, not the helicopter's orbit | `Round` | the orbit is a flight order with an altitude and a gun side |
| the chase: fin out to 28 m, then 3 m down, up behind him, nose on him, a run of up to 12 m at 9 m/s, 35 damage, 45 m away, back after 40–120 s (drawn) | `Stalk`, `Lunge`, `Retreat` | as designed; `AnimalFlags.Dangerous` while it is after somebody: the existing fear sees it |
| a civilian frightened while he swims makes for the nearest shore and does not stop before it (new last state `SwimAshore`); nobody freezes or phones while he swims | `CivilianBehavior` | ⚠ the shore only, not yet a boat |

| scenario | |
|---|---|
| `sa-dolphin-porpoise` · `sa-dolphin-bow-ride` · `sa-dolphin-curious` · `sa-shark-circle` · `sa-shark-attack` | 10 / 10 · 6 / 6 · 6 / 6 · 6 / 6 · 9 / 9, on `beach-deep` |
| strict parallel; threads 1 / 4 / 8; a second run | clean; equal; equal |

⚠ The pitch along the arc (§5 row ③, within 20°) and the same leaps again are judged by a rail (`SeaAnimalMotionTests`): the check grammar has no pitch. Open: the showcase (no nice terrain with a sea), boarding a boat from the water to get away, a body of their own in HROT's 3-D view.

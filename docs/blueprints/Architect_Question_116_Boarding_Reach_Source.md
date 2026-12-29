<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §3b — APPROVED by the user 2026-12-28 and BUILT (CE-16041). §3 and §3a are both superseded.
stale-below: nothing
related-designs:
  - ../designs/naval/DESIGN_Piracy_And_Ship_Defence.md — OWNS the piracy scene and §6b route ②, the side climb this would feed
  - ../designs/naval/DESIGN_Vehicles_With_Decks.md — OWNS decks, ramps and who may stand on them
  - Blueprint_Issues_Tracker.md — CE-16028 (the component-id policy) is the constraint that decides §3
-->
# Q116 — **where does a boarder's REACH come from?**

🔒 **The need** (`DESIGN_Piracy_And_Ship_Defence` §1, §6b): a hooked boarding ladder reaches **6–9 m**, a man's own haul-over about **1.8 m**, and
*"under about 8 m you can be boarded; above it you effectively cannot"* is **the dial the whole pirate scene turns on**. ⭐ `CE-16032` built the climb with
`BoardingReachM` as a **constant**; this asks where the real number lives.

## 1. INVENTORY — the queries actually run (`2026-12-27`)

| query | result |
|---|---|
| `search_graph '{"name_pattern":".*(Kit\|Inventory\|Carried\|Equipment).*","label":"Class"}'` | ⛔ nothing that models a man's carried sim kit (`PersonKit` is **appearance**, `Hrot.Look`) |
| `grep "struct.*Kit\b\|struct Inventory\|struct Carried\|CarriedItem"` over `Fdp.Toolkits` + `Hrot` | ⛔ one hit, the same appearance record |
| `grep -A22 "enum ActorCapabilities"` | ✅ `: byte` — `CanMove 1 · CanShoot 2 · CanInteract 4 · CanPlayAnimations 8 · CanChangeStance 16 · CanAim 32` ⇒ **two bits free (64, 128)** |
| the free **component-id** budget (CE-16028's census, re-run) | 🔴 **5 free ids in `0..511`**: `18, 19, 506, 507, 508` |

## 2. ⭐ The measured basis

| fact | why it decides |
|---|---|
| 🔴 **5 free component ids, and `BitMask512` will not widen** (`R-16001`) | ⛔ **a new component for this spends 1 of 5.** `CE-16028` exists because that budget is nearly gone |
| ⚠ `ActorCapabilities` is about **what the brain may do** (move, shoot, aim) | ⛔ a boarding ladder is **equipment, not an actor permission** — and it would burn one of the last two bits of a byte |
| ✅ **TKB descriptors cost no component id** and are the established home for type data | 📌 precedent, all on the same stack: `HullParamsDto.FreeboardM` (the vessel's own freeboard!), `VehicleOpeningsDto`, `DeckLayoutDto`, `BodyGeometryDto` |
| ⚠ the reader is `CarKinematicsSystem` — **the muscle, a hot path** (`R-2084`: no allocation, no LINQ per frame) | ⇒ whatever the source, the step must not allocate or dictionary-chase per man per frame |

## 3. ⭐⭐⭐ The sub-questions, each with a recommendation

| # | question | ⭐ RECOMMENDED | why / blast radius |
|---|---|---|---|
| **A** | where does the reach live? | ⭐⭐ **a TKB descriptor on the MAN's type** (`BoardingDto { float ReachM }`) | ⭐ **no component id spent** (the decisive argument, §2) · ⭐ it is type data, like `HullParamsDto.FreeboardM` on the other side of the same question · ⛔ rejected: **a new component** (spends 1 of 5 ids) · ⛔ rejected: **an `ActorCapabilities` bit** (category error, and 2 bits left) |
| **B** | per-TYPE, or per-MAN? | ⭐ **per TYPE for now** — a "boarder" type carries a ladder | ⚠ a man who picks a ladder up mid-run is NOT covered; ⭐ say so rather than build for it. Blast radius of changing later: the reader, one call |
| **C** | how does the hot path read it without a per-frame lookup? | ⭐⭐ **resolve once into the step's existing per-entity cache**, as the muscle already does for `VehicleParams` | ⛔ never a TKB dictionary hit per man per frame (`R-2084`) · ⚠ **this is the part I have NOT measured** — what cache the step already has for per-type data |
| **D** | what refuses a boarding today, and should freeboard join it? | ⭐ **join `CE-3875`'s refusal** (`EmbarkNodes`), where seats-and-deck is already decided | 📌 measured `2026-12-27`: a high-sided ship is refused EARLIER by a **quay rule** (*"not at a quay — its ramp's foot is over water"*), so the muscle's gate is never reached — see `CE-16037` |

## 4. ⚠ What is NOT answered

⛔ **C is unmeasured** — I did not establish what per-type cache `CarKinematicsSystem` already keeps. ⭐ One read of its step would settle it, and it may change A's
shape (if there is no such cache, a tiny per-entity component may be cheaper than inventing one — which would put A back against the id budget).
⇒ 🔒 **Nothing is built on this document.** `CE-16032` ships with the constant and says so.

## 3a. ⛔⛔ **§3 IS SUPERSEDED — measuring C changed the answer** *(same day, before anything was built)*

📐 **The measurement §4 said was missing** — what per-type cache `CarKinematicsSystem` keeps:

| 📐 | |
|---|---|
| the muscle reads **`VehicleParams` as a per-entity COMPONENT** (`repo.GetComponentRO<VehicleParams>(e)`, `:251`, `:345`, and ~15 more) | ⛔ **there is NO TKB lookup and NO per-type cache anywhere in it** |
| ⇒ a **TKB descriptor** would force the muscle to acquire a TKB dependency it does not have, **on a hot path** | ⛔ exactly what `R-2084` warns against — so §3's recommendation **A** was wrong |
| ✅ `VehicleParams` is `[ComponentId(GlobalComponentIds.VehicleParams)]` — **an id that already exists** — with **18 numeric fields** of movement params | ⭐ one more float costs **no component id** |
| ✅ it is `[DataPolicy(NoScenario)]` — **DERIVED at spawn from the type's preset**, never authored per man | ⭐⭐ that is sub-question **B**'s "per TYPE" answer **by construction**, with the authoring staying in the type where it belongs |

| ⭐⭐⭐ CORRECTED RECOMMENDATION | |
|---|---|
| **A** | ⭐ **a float on `VehicleParams`** — the muscle's own per-entity movement params, filled from the type's preset at spawn. ⛔ Not a TKB descriptor (a new hot-path dependency), ⛔ not a new component (1 of 5 ids), ⛔ not an `ActorCapabilities` bit |
| **B** | ⭐ **per TYPE**, and now for free: `NoScenario` means it is derived from the preset, so there is no per-man authoring to design |
| **C** | ✅ **answered**: no lookup at all — the step already holds the struct it would read |
| **D** | unchanged — see `CE-16037` |

⚠ **A climb reach is a MOVEMENT property**, which is why it sits sanely beside `MaxSpeedFwd` and `Length`; ⛔ the struct's *name* says "vehicle" but it is what a
MAN's preset fills too (`VehiclePresets.GetPreset(VehicleClass.Pedestrian)`). ⭐ Say that in the field's comment so the next reader is not surprised.

🔒 **The lesson, recorded because it is the house rule working:** §3 was written with C marked ⛔ UNMEASURED, and **C was the row that decided A.** ⇒ ⭐ the
claim-table rule's *"no ⛔-assumed row may be load-bearing"* caught this **before** anything was built on it — one read of the reader's own file.

## 3b. ⛔⛔⛔ **§3a IS SUPERSEDED TOO — the user rejected its MODELLING, and he is right** *(user, `2026-12-28`)*

🔒 **User, verbatim:** *"what a climbing reach has to do with a man's preset? like that we would need to define 'pirate' as type who can reach higher than some
other? does that make sense?"*

⛔⛔ **It does not.** ⭐ A reach on `VehicleParams` (filled from his preset) says **a pirate has longer arms than a rifleman**. ⛔ That is the same category error
§3 rejected for `ActorCapabilities`, committed one step further down. 🔒 **The reach is a property of the LADDER, not of the man** — the same man reaches 1.8 m
before he picks one up and 7 m after, and 1.8 m again when he drops it.

### ⭐⭐⭐ And the pattern already exists — **`CarryLoad.Factor`** *(measured `2026-12-28`)*

| 📐 `FDP/Toolkits/Fdp.Toolkits/Behavior/CarryLoad.cs` | |
|---|---|
| it reads the man's **`PassengerBuffer`** — what he is CARRYING, per entity, **mutable at runtime** | ⭐ picking a thing up and dropping it is the buffer, with nothing to design |
| if the load `IsMountable`, it takes **`Mountable.CarrySpeedFactor` OFF THE LOAD** | ⭐⭐ *"a carried WEAPON slows him by **its own** `CarrySpeedFactor`"* — ⇒ **a carried thing already changes one of his MOVEMENT numbers, and the number lives on the THING** |
| the muscle calls it per step and multiplies **into a local copy, nothing written back** (`CarKinematicsSystem:197`, `CE-8341`) | ⭐ the hot-path cost is already paid and accepted for exactly this shape |

| ⭐⭐⭐ THE ANSWER | |
|---|---|
| **A** | ⭐ **the reach lives on the LADDER** — a carried item, beside `Mountable.CarrySpeedFactor`. ⛔ Not on the man's preset (§3a), ⛔ not a TKB descriptor on his type (§3), ⛔ not a new component on him |
| **B** | ⭐ **per CARRIED ITEM**, so *"he picks a ladder up mid-run"* is **covered by construction** — the limitation §3 and §3a both had to confess simply disappears |
| **C** | ⭐ **a sibling of `CarryLoad.Factor`** — same buffer walk, same per-step cost the muscle already pays |
| **D** | unchanged — `CE-16037`, now approved by the user as a brain-side fall-through |

⚠ **Still to measure before building:** whether a boarding ladder is naturally a `Mountable` (that type is a weapon-ish concept) or wants a sibling marker on the
item, and whether adding a field to `Mountable` costs a component id (it should not — the component exists). ⛔ Not measured; not built.

🔒 **Three recommendations, two of them wrong, and the user caught the one the measurements could not:** §3 was wrong on the hot path (I caught it by measuring),
§3a was wrong on the MODEL (he caught it by asking what a reach has to do with a man's type). ⇒ ⭐ **a measurement can tell you where a number can live cheaply;
it cannot tell you whether the number belongs to that thing.**

## ✅ §3b IS BUILT — `CE-16041` *(user approved `2026-12-28`: "agreed with the Q11g. build those")*

| what | where |
|---|---|
| ⭐ the number lives on the **carried thing** | `Mountable.ClimbReachM` — ⭐ **no component id spent** (`Mountable` already has one; the measurement §3b asked for, now made) |
| ⭐ the reader is the **sibling of `CarryLoad.Factor`** | `Fdp.Toolkit.Behavior.CarryReach.Of(repo, man, ownReachM)` — the same `PassengerBuffer` index walk, read-only, ⛔ no allocation, no LINQ (`R-2084`) |
| ⭐ the muscle asks it **once per call**, not per frame | `CarKinematicsSystem` — hoisted above the frame loop; the old `BoardingReachM` constant is now `OwnReachM` (1.8 m, his own haul-over) |
| ⭐ **the best of what he carries** decides | ⛔ two ladders are not a taller ladder; ⚠ a weapon (`ClimbReachM` 0) must never LOWER his own reach — asserted |

⭐ **Rail, red-proved:** `FrameReaderTests.CE16041_AManCarryingALadder_ReachesHigherThanHisOwnHaulOver` — same man, three states (nothing: 1.8 m · a 7 m ladder: 7 m ·
a rifle: still 1.8 m). ⛔ Mutating the reader to ignore the load turns it red.

⚠ **What is NOT built, and is content work, not engine work:** a ladder ENTITY TYPE. `Mountable.From(WeaponSystemDto)` is the only mint path today and it is
weapon-shaped, so it leaves `ClimbReachM` 0 — ⭐ correct by default (a weapon is no help climbing), but it means **nothing in the catalogue carries a reach yet.**
⇒ the engine is ready; a boarding ladder needs its own mint path and a TKB entry.

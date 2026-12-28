<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §3a — the CORRECTED recommendation (§3's was changed by measuring C). Nothing is built on it yet.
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

<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: §1 the links · §2 what I ask · §3 later news
related-designs:
  - HANDOFF_Coordinator_To_Tutorial_Living_City_Showcase.md — the showcase that needs them (CE-13352)
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §2 the intended sequence · §16b fire · §21.4–§21.6a the HQ · §21.7–§21.8 medics · §23 helicopters
  - ../../designs/city-life/PLAN_Living_City.md — §7 SD-12 · §8 PD-1…PD-3
-->
# NOTE — tutorial → coordinator: the incident response is built in pieces that nothing connects

The user asked me to send this (`2026-12-30`). Found while preparing the Living City showcase (CE-13352), whose response must be *unscripted*.

⭐ **In one line: after an attack the dispatch HQ by itself sends police, orders the cordon and calls the ambulances in. Nothing starts the fire service, the
medics' work, the stretchers or any helicopter: in every scenario that shows those, the scenario itself orders them.**

⚠ **Basis: code read at `589d2fa140` plus a grep of `Hrot/Subsystems`, `Hrot/Engine` and `FDP/Toolkits` on `backend`, `behaviors`, `ship`, `drone`, `aero`, `ui`,
`terrain`, `acro`. Not yet seen in a run. The code graph was still indexing, so it did not confirm this.**

## 1. The links

| # | missing | measured | today it runs only because | design says |
|---|---|---|---|---|
| **1** | **nobody calls the fire service** | the ram macro raises `Casevac` and `Police` only; the one production use of `RequestKind.FireService` in a brain is the HQ *answering* it (`SupportCommandBehavior.cs:255`) | — | SD-12: a fire in the picture ⇒ the HQ raises it. Already open inside CE-13315 |
| **2** | **the HQ cannot launch a fire engine from a station** | `FireService()` takes a free engine of the roster or waits; `Emergency()`, which orders a station to launch, is called for ambulance and police only (`:239-241`) | an engine is placed by hand | §21.4: *"then a Fire station"*. Also open inside CE-13315 |
| **3** | **an engine that is sent gets `Firefight`, not `FireResponse`** | `SupportCommandBehavior.cs:258-259`; nothing assigns `FireResponse` | `ir-fire-response`, `ir-fire-rescue` give the play to a commander they place | §16b: the fire commander's play is `FireResponse` (stand at 15 m, rescue first) |
| **4** | **the medics never start** | nothing assigns `MedicalResponse`; the HQ gives the ambulance an `EmergencyRun` and no order to its crew | `ir-medics-treat` authors it | §2: *HQ ->> Amb: MedicalResponse* |
| **5** | **nobody carries the wounded, and the ambulance does not wait for them** | nothing assigns `StretcherToVehicle`; the HQ's run leaves `WaitsForCasualty` unset (`IncidentScene.Run`), so the run goes on home without anybody aboard | `ir-triage-transport` sets both | §21.8, and §16c admission needs a casualty aboard |
| **6** | **no helicopter comes** | nothing assigns `WatchOrbit`; nothing sends an air ambulance; `News` stations are never asked | `ir-helicopters`, `ir-air-ambulance` author the orbit, the route and the bearer's trigger | IR-27, PD-1…PD-3 |

⇒ The hospital admission (CE-13348) and the dead to the hospital (CE-13354) hang on link 5: with no one loaded, neither can happen in an unscripted run.

## 2. What I ask

⭐ **Lean: one row for the HQ side of all six, to one lane**, because they are one place: `SupportCommandBehavior` / `IncidentScene`, beside `OrderCordon` and `CallIn`,
which already do exactly this for the police. Splitting it across the owners of the plays would put four lanes in the same two files. Rejected: the
showcase orders the services from triggers. The handoff rules out stand-ins, and it would hide the gap.

| order | links | why |
|---|---|---|
| first | 4 + 5 | without them nobody is treated or moved |
| second | 1 + 2 + 3 | without them the hall burns out |
| third | 6 | the scene works without helicopters |

**Your call:** who takes it. SD-12 and the fire-station fallback sit in CE-13315 (behaviors) already; I found no row for 3 to 6 in the Living City rows I read. I allocated no ids.

**Meanwhile** I go on with the showcase: the square, the traffic, the stations, the HQ and the attack do not depend on this. The rows of the missing
services stay red and name this note, as the handoff asks. I will correct this note if the run shows something the reading missed.

## 3. Later news

- `2026-12-30`: the user says **backend is working on the missing links**. §2's question is answered.
- ⚠ **Another one, unrelated, from the merge's registry rails:** `CasualtyClaim` (aero, CE-14042, `Fdp.Toolkits/Combat/CasualtyClaim.cs:17`) declares no `[DataPolicy]`, so
  `EveryRegistrableType_DeclaresItsDataPolicy` is red on `coordinator` too. Owner: aero. The other three rail projects are green (461, 2, 4).
- **`demo-city` has no road graph**, so the HQ found no rendezvous, stand or cordon post there and sent everybody to the bomb. Your handoff keeps `demo-city` unchanged, so the showcase runs on a variant, `demo-city-roads`: a copy (1.6 MB) plus a road graph made from the net. **Say if you want it otherwise.** The runs, and what still stops the services, are in [the note to backend](NOTE_Tutorial_To_Backend_Showcase_First_Run.md) §6.
- **CE-18111**, fixed: one traffic car could abort every simulation step. It is in backend's `TrafficReplicas` and can hit any scenario with traffic, so it is worth merging early.
- **`2026-12-30` 16:40: the showcase is at 17 of 21**, and the whole tree passed **smoke 78 / 78** (`6e89d59e47`), with CE-18111 (`TrafficReplicas`) and CE-18114 (`DroneStrikeGroups`: a station's group gets no infantry drill) in it. What is left is with backend and ship: [§10 to §12](NOTE_Tutorial_To_Backend_Showcase_First_Run.md), [the engine's stand](NOTE_Tutorial_To_Ship_Engine_Stands_In_The_Hall.md).

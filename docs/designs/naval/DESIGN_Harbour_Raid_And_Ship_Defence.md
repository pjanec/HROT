<!--STATUS
state: LIVE
updated: 2026-12-24
build-state: DESIGN (decisions HR-1…HR-14 await the user; nothing built)
current-answer: §3 the decisions · §4 the pictures · §5 the raid · §6 the missile and the ship's defence · §8 scenarios · §9 the build order
stale-below: nothing
known-rot: none
known-conflict: DESIGN_Radar_SAM RS-2 / RS-3 — the radar sees AIRCRAFT only, above a 15 m clutter floor. Right over land; over water it hides a missile that skims the waves and every boat (HR-9 adds the sea case)
related-designs:
  - DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — OWNS the first DEMO cut of the raid: two crewless boats, FPVs from a deck, missiles at a moored ship (DESIGN, 2026-12-24)
  - ../undersea/DESIGN_Undersea_Warfare.md — OWNS the sea drone kinds (§5e), torpedoes, mines, sonar; its slice 1 is built from HERE
  - ../modern-front/DESIGN_Drone_War_Behaviours.md — OWNS drones as a stock launched from a platform (DW-31), swarms, jamming, the kill chain scout to shooter
  - ../vehicle-tactics/DESIGN_FPV_Drone.md — OWNS the drone that is its own warhead; an attack boat is one on the water
  - ../vehicle-tactics/DESIGN_Missiles_And_Ammo.md — OWNS guided rounds, seekers, chaff and flares; the anti-ship missile is one more round
  - ../air-attack/DESIGN_Radar_SAM.md — OWNS the radar sensor, the radar SAM, shoot and move; the coastal battery copies its shape
  - ../air-attack/DESIGN_Air_Combat.md — OWNS an AIRCRAFT's missile defence (it manoeuvres); a ship's defence shoots
  - ../devices/DESIGN_Simulated_Devices.md — OWNS weapons that operate themselves and their consoles
  - DESIGN_Water_And_Boats.md — OWNS boat motion, sinking, ship to shore
  - DESIGN_Open_Sea_Navigation.md — OWNS harbours and berths
  - DESIGN_Small_Boat_Raids.md — OWNS the raid by MEN in boats
-->
# DESIGN — THE HARBOUR RAID BY SEA DRONES, ANTI-SHIP MISSILES, AND A SHIP THAT DEFENDS ITSELF

🔒 **User, `2026-12-24`:** *"what the harbor attack can look like using the sea drones that can carry missiles and fpv drones? what could be the defense against these? Where from can we fire anti-ship missiles and how ships can protext against
those automatically?"* · *"Add both to the design"*.

## 1. INVENTORY *(`2026-12-24`)*

`search_graph`, label Class, over an index of the C# files of commit `fdf7fdd986`'s line (coverage cannot be checked from the command line; grep agrees):

| `name_pattern` | total | says |
|---|---|---|
| `.*(AntiShip\|CruiseMissile\|Interceptor\|PointDefen\|CloseIn\|ActiveProtection\|HardKill\|Harbou?r\|Boom\|Barrier).*` | 6 | ⛔ none of them ours (UI helpers, test doubles) |
| `.*(Decoy\|Flare\|Chaff\|Countermeasure\|Jam).*` | 12 | ✅ `Countermeasures`, `CountermeasureSystem`, `DroneJamming`, jammers |
| `.*(Sam\|AirDefen\|…\|Swarm\|FireControl\|…).*` | 113 | ✅ `RadarSamEngageBehavior`, `AirDefenceNodes`, `DroneStrike…`, `FireControl…`; the rest are "Sample" |

| need | what exists *(measured)* | gap |
|---|---|---|
| a boat that launches FPVs | `DroneStock` on any platform (DW-31), launch point `DroneHqs.LaunchPointOf` | ⚠ it knows "in the air" or "beside a stopped truck" (`DroneStrikeGroups.cs:149`); a boat on waves is a third case |
| a boat that shoots at helicopters | ✅ a `Sam` mount with the heat-seeking rounds; `AirDefenceWeapons.CanEngageAir` | a boat type that carries it |
| a boat that is its warhead | `DroneImpactSystem`, flyers only | the same test for a hull |
| **something that stops a boat** | ⛔ `NavalMotionModel` stops for shallow water and nothing else: no wall, no net, no quay | the net |
| a missile that finds a ship | `GuidedRound`: radar seeker, cone, chaff, cruise height, motor, lifetime | ⛔ it needs its target at launch; it cannot fly to a place and look there |
| **a missile that can be shot down** | ⛔ `PhysicalPresence.IsHidden`: a round in flight is never sensed, targeted or hit | a class of rounds that can |
| a radar that sees it | `RadarPerception`: aircraft only (`IsAircraft`), at least 15 m above the ground | the sea case; no curve of the Earth |
| decoys | ✅ chaff fools radar seekers in the end-game | a ship that carries it; a decoy that lasts |
| guns that fire by themselves | ✅ a weapon can be its own controller (`OperatesItself`), aimed by a console | a brain that points them at missiles |
| permission to fire | ✅ `RoeFire` HoldFire / ReturnFire / FireAtWill | who decides, the man or the machine |
| the launching truck | ✅ `RadarSamEngage`: shoot, pack up, move 200–500 m, hide | the same with another round |
| a target seen by somebody else | ✅ the drone kill chain: scout, headquarters, shooter (CE-13023) | the shooter fires at a place 100 km away |

## 2. The proven solutions, and what we take

| problem | elsewhere | here |
|---|---|---|
| salvo against ships | Hughes' salvo model: hits = missiles sent − missiles stopped; [alertness and decoys decide](https://calhoun.nps.edu/server/api/core/bitstreams/9974f637-75a9-450d-947d-ec65441930cb/content) | ⭐ taken as the TEST: 1, 4, 8 missiles against one ship must show it. ⛔ Never as the rule: every missile is flown |
| layered defence | long missile, short missile, decoy, gun | ⭐ taken, as data on one behaviour. ⛔ No separate long-range system: it is the same row with a bigger range |
| automatic modes | manual, automatic unless forbidden, automatic | ⭐ taken (HR-11) |
| harbour defence | [several rows of nets and barges](https://www.navalnews.com/naval-news/2023/04/new-defenses-show-russia-on-defensive-in-sevastopol-as-ukraine-attacks/), [heavy machine guns](https://www.themoscowtimes.com/2024/03/17/russia-orders-more-firepower-against-ukraine-naval-drones-a84492) | ⭐ taken |

## 3. Decisions — ✋ for the user, each with my lean

| # | question | ⭐ lean | why · what it touches |
|---|---|---|---|
| **HR-1** | how many sea drone types? | ⭐ three on ONE body: **ram** (warhead), **carrier** (four to six FPVs), **hunter** (two heat-seeking missiles against aircraft) | the difference is data: a warhead, a stock, a mount |
| **HR-2** | who runs the raid? | ⭐ one group behaviour, `SeaDroneRaid`, with roles: distract, blind, protect, breach, strike, look | the squad manoeuvre runner; the roles are asked for by what each drone carries |
| **HR-3** | launching from a boat | ⭐ upwards from its own deck, at its speed, only when it is slower than 5 m/s and the waves are under 1.5 m | a third case beside "in the air" and "beside a truck" |
| **HR-4** | the net | ⭐ a line between points, a real entity: stops hulls, not men or rounds; has a **gate**; a burst tears a **gap** as wide as the burst | nothing stops a boat today. ⛔ Not a wall: sight and fire pass over it |
| **HR-5** | does the boat know the net? | ⭐ only once seen. Unseen, it runs into it and is stuck, which is the net's purpose | knowledge per side, as a minefield has |
| **HR-6** | the harbour's defence | ⭐ `HarbourGuard`: rings (far, near, net, berth) and who serves each; one watch officer who sends the helicopter or the boats, opens the gate, switches the jammer | orders to units that exist; no new weapon |
| **HR-7** | what IS an anti-ship missile? | ⭐ **a guided round that may be seen and shot down** (`Interceptable`). ⚠ In chat I proposed a flying body like the FPV; the code says otherwise: seeker, chaff, launch and motor belong to guided rounds, and all would have to be written twice | the one rule `PhysicalPresence` gets one exception; every other round stays hidden |
| **HR-8** | how does it find its ship? | ⭐ flies to a place at a few metres' height, switches its radar on 10 km before it, takes the **biggest echo** in its cone | so it can be fooled, may hit a freighter instead, and warns the ship when its radar comes on |
| **HR-9** | radar at sea | ⭐ over water: hulls count as targets; no 15 m floor but a shorter range in waves; and the Earth's curve | without the curve a ship sees the missile 100 km away and the whole defence is trivial |
| **HR-10** | the ship's defence | ⭐ one behaviour, `ShipDefence`, for every ship and every threat (missile, FPV, attack boat): time to impact orders the list; a table on the type says which layer acts when | the player's ship and the AI's ship are the same ship |
| **HR-11** | who presses the button? | ⭐ three modes on the ship: **Ask me** · **Unless I say no** (fires after 5 s) · **Automatic**. HoldFire forbids all three | the choice the player makes under pressure. Automatic may hit a friend whose transponder is off |
| **HR-12** | the rapid gun | ⭐ real rounds, as the anti-aircraft guns; first a proof that they can hit something 5 m long at 280 m/s. ⛔ If it cannot be made to work or costs too much: a hit chance per burst | the honest way first; the other is known to work |
| **HR-13** | from where are they fired? | ⭐ a coastal truck and a ship first; an aircraft next (same round, new rail); a submarine with the undersea slices | each is a mount, not a system |
| **HR-14** | the combat centre | ⭐ last, as a device console, **mockup first**: radar picture, threat list with seconds left, layers, mode, ammunition | the AI runs the ship without it |

**What would flip the big leans:** HR-7, if a missile must be steered by a player all the way as a drone is · HR-12, the proof itself · HR-9's curve, if no terrain ever offers more than 15 km of open water.

### 3a. Claim table

| the lean rests on | how it IS | how it was MEANT |
|---|---|---|
| HR-7 one rule hides rounds | ✅ `PhysicalPresence.cs:28`, read by the perception grid, the collider hash, the radar's sight and the blast; ⚠ `AreaEffectSystem.cs:88` and `DroneImpactSystem.cs:120` test the round themselves and need the same exception | ✅ CE-2163: hidden because fresh rounds pushed the shooter backwards ⇒ an interceptable round stays hidden for its first second |
| HR-7 other nodes know the round | ✅ replicated as `LightweightRound` (type, place, speed) ⚠ without `BallisticProjectile`, so there the hiding rule does not even apply | ⚠ meant for drawing only: whether the perception node can use it is a proof of slice 0 |
| HR-7 chaff works at once | ✅ `CountermeasureSystem.cs:106` draws for every radar-guided round in its end-game | ✅ Missiles_And_Ammo §3c |
| HR-8 a round can start without a target | ✅ `FireProcessingSystem`: `AtPoint` ⇒ no target; ⛔ no phase in which it searches | ⛔ searched `docs/` and `.dev/`, none found |
| HR-9 the floor hides a skimmer | ✅ `ClutterFloorM = 15`, one rule `AboveClutter` | ✅ Radar_SAM RS-2: it lets helicopters escape low over LAND |
| HR-4 nothing stops a hull | ✅ `NavalMotion.cs`: only `Aground`; no contact with walls or obstacles in it | ✅ Open_Sea: ships among ships is still open (CE-5088) |
| HR-10 the ship must not know launches by magic | ✅ `MissileWarningEvent` goes to aircraft and vehicles when a round is fired AT them | ✅ meant for crews who see the launch; a ship 100 km away does not, and a round fired at a place names nobody |

## 4. The pictures

```mermaid
graph TD
  subgraph Brain node
    RAID["SeaDroneRaid - NEW"]
    GUARD["HarbourGuard - NEW"]
    BATT["CoastalBattery - NEW use of RadarSamEngage"]
    DEF["ShipDefence - NEW"]
    GUNB["DefenceGun - NEW, the gun's own brain"]
    CHAIN["kill chain scout to shooter - existing"]
  end
  subgraph Perception node
    RAD["RadarPerception - existing, + the sea case"]
    RWR["RadarWarningReceiver - existing"]
  end
  subgraph Motion node
    NAV["NavalMotionSystem - existing, + the net"]
    MEET["swept meeting test - lifted out of DroneImpactSystem"]
    GRS["GuidedRoundSystem - existing, + search"]
    BAL["BallisticsSystem - existing"]
    CM["CountermeasureSystem - existing"]
    STOCK["DroneStrikeGroups - existing, + from a boat"]
  end
  ROUND["AntiShipMissile<br/>GuidedRound + Interceptable"]
  RAID --> NAV --> MEET
  RAID --> STOCK
  GUARD --> NAV
  CHAIN -->|"a place, not a target"| BATT -->|launch| GRS
  GRS --> ROUND
  ROUND -->|"echo"| RAD --> DEF
  ROUND -->|"its radar is on"| RWR --> DEF
  DEF -->|"DefencePlan"| GUNB --> BAL -->|hits| ROUND
  DEF -->|chaff| CM -->|fools| GRS
  WARN["MissileWarningEvent"]:::dead -.->|"never sent to a ship"| DEF
  classDef dead fill:#f8d7da,stroke:#b02a37
```
*What it shows: the defence learns of a missile only from its own sensors; the short way through the launch warning (red) is deliberately not taken.*

```mermaid
classDiagram
  class GuidedRound { <<existing, grows>> Phase + Search ; SearchFrom ; SkimHeightM }
  class Interceptable { <<NEW component on a round>> HiddenUntil ; Toughness ; RcsM2 }
  class PhysicalPresence { <<existing, the one rule>> IsHidden }
  class MissileDto { <<existing, grows>> SkimHeightM ; SearchRangeM ; Interceptable }
  class RadarPerception { <<existing, grows>> AboveClutter ; OverWater ; HorizonM }
  class ShipDefenceDto { <<NEW, on a ship type>> layers up to 6 - From, To, Weapon, RoundsPerThreat, LookS }
  class ShipDefenceMode { <<NEW component>> Mode Ask-Veto-Automatic ; DecideBy }
  class DefencePlan { <<NEW component, 8 rows, unmanaged>> Threat ; Layer ; Weapon ; SecondsLeft ; State }
  class ShipDefence { <<NEW behaviour>> }
  class DefenceGun { <<NEW behaviour>> }
  class CarrierStations { <<existing>> OperatesItself }
  class Barrier { <<NEW entity component>> up to 16 points ; gate ; gaps }
  class BarrierKnowledge { <<NEW component>> per side }
  class NavalMotionModel { <<existing, grows>> stopped by a barrier }
  class DroneStock { <<existing>> }
  class SeaDroneRaid { <<NEW group behaviour>> roles, phases }
  class HarbourGuard { <<NEW group behaviour>> rings, gate }
  GuidedRound -- Interceptable
  PhysicalPresence ..> Interceptable : not hidden
  GuidedRound ..> MissileDto
  RadarPerception ..> Interceptable : an echo
  ShipDefence --> ShipDefenceDto
  ShipDefence --> ShipDefenceMode
  ShipDefence --> DefencePlan : writes
  DefenceGun ..> DefencePlan : reads its row
  CarrierStations -- DefenceGun
  NavalMotionModel ..> Barrier
  SeaDroneRaid ..> BarrierKnowledge
  HarbourGuard --> Barrier : opens the gate
  SeaDroneRaid ..> DroneStock
```
*What it shows: the gun reads the ship's plan and writes only itself, so the defence is parallel-safe. The missile adds one component and three numbers.*

```mermaid
sequenceDiagram
  participant S as scout drone
  participant B as coastal battery
  participant M as missile
  participant R as ship's radar
  participant D as ShipDefence
  participant G as rapid gun
  S->>B: a frigate, this place, 40 s ago
  B->>M: fire at the place - then drive away
  M->>M: skims at 5 m, own radar off
  R->>D: echo at about 28 km - 100 s left
  D->>D: mode Unless I say no - 5 s to object
  D->>M: two short-range missiles, look, two more
  M->>M: radar on at 10 km - takes the biggest echo
  D->>D: warned - chaff, turn to the best angle
  D->>G: anything left inside 2 km
  G->>M: hit - it breaks up, pieces may still strike
```
*What it shows: 100 seconds hold about three decisions. A ship that was not looking has only the last two.*

## 5. The raid

| phase | role | ends when |
|---|---|---|
| **Gather** | all, 8 km out, engines slow | everyone is there, or the hour has come |
| **Distract** | flying drones from the landward side | the guns turn, or 60 s |
| **Blind** | carriers stop 3 km out and launch at radars, searchlights and guns that have shot | no known gun covers the chosen gap, or no FPVs left |
| **Breach** | two rams at the net, 30 s apart | a gap is seen, or both are spent |
| **Strike** | rams through the gap from different sides, arriving within 5 s of each other; each its own ship | spent |
| **Look** | one drone films | report: hits, gaps, what still fires ⇒ second wave or stop |
| *all along* | hunters wait where helicopters come from | their missiles are gone |

- **Lost link:** each drone finishes the leg it is on; a ram keeps its last target. The person at the station can take any one over.
- **What the defender sees decides the plan:** the raid picks the gap with the fewest guns it KNOWS of.
- **Harbour rings:** far (coastal radar, patrol drone, helicopter) · near (patrol boats, FPVs) · net (guns laid with crossing arcs over it) · berth (smoke, ships' own guns, a decoy ship).
- **The guard's hard choices, the player's too:** send the helicopter into the hunters' reach · jam, and lose one's own drones · open the gate for a ship in trouble.
- **Net:** a hull faster than 3 m/s is stopped and held; a jet ski or a man climbs over; a burst within 5 m tears a gap of twice its lethal radius; mended by a boat in 20 min.

## 6. The missile and the ship's defence

| number *(⚠ design values unless a source is named)* | |
|---|---|
| speed, height, warhead | 280 m/s, 5 m (rises to 20 m to look), 120–200 kg |
| reach | 250 km for a [truck-launched one](https://www.twz.com/sea/marines-want-naval-strike-missiles-with-double-the-range) (sourced); a place older than 5 min is not shot at |
| seen from a mast of 20 m | `4.12·(√20 + √5)` ≈ **28 km ⇒ about 100 s** (standard radar horizon) |
| echo | 0.1 m² (a fighter 3, an FPV 0.01) |
| short-range missile | 1.5–25 km, two per threat, look 4 s |
| chaff | 3 clouds at 8 km and again at 4 km; a floating decoy lasts 60 s |
| rapid gun | 0.3–2 km, 4 s of fire per threat, 1 s to swing to the next |

**One table on the ship's type** says which layer acts between which ranges and with how many rounds. The behaviour walks the threats by seconds left and gives each the first layer that can still act; nothing is given twice until its result is seen.
- **More missiles than hands** is the point: one gun serves one threat at a time, two launch rails two.
- **Also against FPVs and attack boats**, with other rows: guns first, no expensive missile unless the ship itself is the target.
- **Friends:** a contact that answers the identification call is never engaged. Mode Automatic does not ask about a silent one.
- **Escorts** agree by the same rule on both ships: the nearest ship with a free layer takes the threat; the row is shared through the group's contacts.
- **Radar off** hides the ship from emission finders, and costs the first 60 of the 100 seconds. That trade is the captain's.
- **Hit by pieces:** a missile stopped inside 500 m still throws its pieces on; they start fires, not holes.

**Damage** *(added `2026-12-25` on the user's question: "do the missiles aim under the waterline?")*: no. A skimmer strikes the SIDE, above the water, breaks through and bursts INSIDE; blast and above all fire do the killing, and the ship may sink hours or days later
([Sheffield](https://en.wikipedia.org/wiki/HMS_Sheffield_(D80)): one hit, foundered under tow; [Stark](https://www.military.com/history/only-missile-attack-modern-us-navy-was-fired-iraqi-business-plane.html): two hits, one burst, the fuel burned for hours, she survived). Under the water line strike torpedoes, mines and ram boats.
- ⛔ `Flooding.Share` (a hole above the water line counts a tenth) is right for bullets and small shaped charges and WRONG for this round: 1 500 damage would become 150.
- ⭐ Lean, to settle in slice 2 (CE-19022): a warhead that bursts inside a hull is not a hole. It takes its full damage, knocks out the parts near it, and starts a FIRE that eats the hull for minutes unless fought. Not every hit bursts. ✅ `FireState` exists (CE-4660): a DESTROYED vehicle burns, the same on every node, and hurts the men beside it ⇒ extend it to a ship still afloat, whose own health the fire eats; ⏳ to measure: whether a boat may hold one.
- By room (fire, smoke, flooding, men fighting it): with undersea slice 7.

## 7. What a person does

| seat | what is hard |
|---|---|
| ship's captain, combat centre | mode, radar on or off, saving missiles, turning the ship, what is that silent aircraft |
| harbour's watch officer | helicopter, jammer, gate |
| raid leader | when to blind, which gap, second wave or home |
| drone pilot at a station | one ram through the gap by hand |
| gunner on the mole | an ordinary soldier, one gun, six boats |

## 8. Scenarios *(R-4277: written first; R = realism, strict · F = feature · O = outcome over several seeds)*

| scenario | shows | machine rows |
|---|---|---|
| `hr-net` | a boat against a net, closed, torn, with an open gate | R none crosses a closed net · F it passes the gap and the gate · R a swimmer passes |
| `hr-launch-from-boat` | a carrier stops and launches four FPVs in waves | F four fly · R none starts under water · R none launched above 5 m/s |
| `hr-hunter` | a helicopter attacks the boats | F the hunter fires at it · F the helicopter's flares may save it |
| `hr-harbour-raid` | the whole raid, no person | F each phase in order · F one ram reaches a berth, or every ram is stopped by a NAMED defender · R no strike before a gap is seen |
| `hr-harbour-ready` / `-asleep` | the same port alert, and not | O asleep loses clearly more |
| `sd-one-missile` | one missile, alert frigate | F seen between 24 and 30 km · F stopped, the layer named · R nothing engaged before it was sensed |
| `sd-salvo-4` / `sd-salvo-8` | four, then eight, within 10 s | R never two threats on one gun at once · O 4: mostly stopped · O 8: some hit |
| `sd-asleep` | radar off, one missile | F the first act comes from the missile's own radar · O usually hit |
| `sd-decoy` | chaff alone | F the seeker leaves the ship · R a freighter behind the cloud can be hit |
| `sd-modes` | the same missile in the three modes | F Ask: nothing without a yes · F Unless: fires after 5 s · R HoldFire: nothing at all |
| `sd-friend` | a friendly helicopter comes home through it all | R never engaged while it answers |
| `sd-coast-battery` | scout, truck, ship | F fires at a reported place · F has left before the reply · R does not fire at a place older than 5 min |
| `sd-convoy` | two escorts, four freighters, drones, boats and missiles from three sides | F no threat taken by both escorts · O at least three freighters arrive |

## 9. Build order

| slice | task | delivers | judged by |
|---|---|---|---|
| **0** | CE-19018 | the scenarios with their rows; three proofs: bullets against a 5 m body at 280 m/s · the perception node senses a replicated round · radar cost with 30 rounds in the air | the proofs' numbers in this file |
| **1** | CE-19008 | the attack boat (one body, three types), its burst on a hull, radio, the net with gate and gaps | `hr-net` |
| **1** | CE-19019 | FPVs launched from a boat, the hunter's missiles | `hr-launch-from-boat`, `hr-hunter` |
| **1** | CE-19020 | `SeaDroneRaid`, `HarbourGuard` | `hr-harbour-raid`, `-ready`, `-asleep` |
| **2** | CE-19021 | `Interceptable` rounds; the radar's sea case and the horizon | `sd-one-missile` as far as "seen" |
| **2** | CE-19022 | the anti-ship missile (skim, search), the coastal battery | `sd-coast-battery`, `sd-decoy` |
| **3** | CE-19023 | the frigate type, `ShipDefence`, `DefenceGun`, the three modes | the `sd-` set |
| **3** | CE-19024 | two ships sharing threats; the convoy | `sd-convoy` |
| **4** | CE-19025 | the combat centre (mockup first), the harbour watch officer's view | the mockup's own checks |

Slices 1 and 2 do not depend on each other. Every slice is judged in the editor, on a cluster, and at 1, 4 and 8 threads.

⭐ **The water exists:** the `opensea` preset is 40 × 40 km (Open_Sea_Navigation §"measurement terrain"), enough for 28 km of warning; a launch from further off starts outside the map, as aircraft may (Radar_SAM RS-2a). ⚠ Its spatial grids get coarse (~200 m perception cells): measured in slice 0 · ⏳ a note to unreal-ig with slices 1 and 3: the net, the frigate with its guns, chaff clouds, the missile's trail over the waves.

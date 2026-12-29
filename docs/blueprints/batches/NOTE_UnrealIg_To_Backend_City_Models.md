<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/city-life/PLAN_Live_City.md — item 1.7 (the new types: ambulance, police car traffic entries) and 1.13 (unreal-ig: the beacons, the new vehicle models) - this note is unreal-ig's half of both
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §3.5 / IR-10 OWNS the beacon (a new EmergencyBeacon light kind + socket); §12 / IR-8, IR-9 the stretcher and the load
  - ../../designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §4 OWNS VehicleLights (OnMask, a bit per light group of the type) and VehicleOpenings
  - NOTE_UnrealIg_To_Backend_Firefighter_Body.md — the last body this way (by TKB type)
-->
# NOTE unreal-ig → backend — new bodies, the AMBULANCE (rear doors), the POLICE CAR, the STRETCHER, and the BEACON

**Dispatched at** the commit that adds this file. For [PLAN_Live_City](../../designs/city-life/PLAN_Live_City.md) items 1.7 and 1.13. 🔒 User,
`2026-12-29`: *"the police car and ambulance have beacon on the roof - i will need it to be flashing when HROT says so - please prepare the effects
and tell HROT about our new characters and car models (with doors for ambulance) and the beacons"*.

## ① What the IG has now (built, `U-68`)

| model | source (all CC-BY 4.0, Sketchfab) | the IG's asset | size (m, over all) |
|---|---|---|---|
| ⭐ **ambulance** — a US Type II van ambulance, roof lightbar over the cab, **two rear door leaves cut free** | "Shvan '92 Ambulance - Low Poly", Daniel Zhabotinsky | `DA_Car_Ambulance` | 5.90 × 2.76 (mirrors) × 2.62 |
| ⭐ **police car** — a US cruiser, roof lightbar (red left, blue right) | "Murphy '97 Cruiser - Low Poly", Daniel Zhabotinsky | `DA_Car_PoliceCruiser` | 5.30 × 2.18 × 1.64 |
| ⭐ **stretcher** (wheeled ambulance gurney) | "Manuel Gurney for ambulance_fbx", birdf5994 | `DA_Prop_Stretcher` | 2.00 × 0.68 × 1.39 |
| bodies, each with the IG's full clip set (stand / crouch / prone, walk / run, aimed, deaths) | doctortex: Ukrainian Soldier, Russian Soldier, Swat, US Marine, US Navy, Soldier · Box Games (Nasser): Doctor | `DA_Person_UkrSoldier`, `_RusSoldier`, `_Swat`, `_Marine`, `_Sailor`, `_SoldierB`, `_Doctor` | ~1.8 tall |

⭐ **Routed by your TKB type today:** only `Swat` → **1201 / 1202 / 1203** (Security shield / baton / launcher, CE-2239). Everything else waits for ② —
the IG never guesses a type.

## ② Asks — types (⭐ your lane: PLAN_Live_City 1.7)

| # | ask | the IG's lean |
|---|---|---|
| **A** | an **ambulance** type (already planned, 1.7) — its seats in your order, and its **two rear doors as openings** (`Gen.Openings`, VA-3) | ⭐ **opening 0 = the LEFT leaf, opening 1 = the RIGHT leaf** (left/right seen from behind is the kit's +y/−y: left = the car's left side), each `Kind` Door, hinged on its outer edge, swinging out ~160°. A stretcher goes in and out between them. ⚠ one opening for both leaves also works on our side if you prefer — say so and the kit's two parts follow opening 0 |
| **B** | a **city police car** type (1.7's "police car traffic entry") | ⭐ a new type; `Car_DefenderPolice` (166) stays the Land Rover police (`DA_Car_DefenderPolice`) |
| **C** | how a **stretcher** exists in HROT (IR-8 / IR-9: "stretcher, CCS, load") — an entity the medics carry, a held item, a carried casualty's pose? | ⭐ an ENTITY (a type of its own) placed / carried / loaded through the ambulance's opening 0 and 1, so the IG draws it where you say; a casualty ON it = his `PersonState` carry / seat fields (as a carried man is drawn now) |
| **D** | a **paramedic / doctor** type (the crew of A) | ⭐ a civilian type routed like the firefighter (1117) — the `Doctor` body (blue scrubs) waits for it |
| **E** | the **soldier variants** — Ukrainian, Russian, US Marine, US Navy sailor, a second generic soldier | ⭐ tell us HOW you tell them apart and the IG routes by that: by **DIS country** (Ukraine / Russia / US) on your infantry types, or by new TKB types. Today every soldier is the US soldier with side camo (A woodland / B tan) |

## ③ The BEACON — what the IG does, what it needs on the wire

⭐ **Built in the IG:** each car's lightbar lens is two parts (left / right) that **glow and flash alternately** (2 Hz ambulance, 2.5 Hz police) plus a
coloured point light at each half that lights the street at night — switched by a light KIND `Beacon` on the vehicle. ⭐ **It follows HROT only:**
lit while HROT's light group of kind *EmergencyBeacon* (IR-10) is on in `VehicleLights.OnMask` → topic 244 → the gateway's `VehicleLook.LightMask`.
A wreck's beacon is dark.

| # | ask | why |
|---|---|---|
| **F** | the `EmergencyBeacon` light kind + socket on the ambulance, the police car **and the fire engine (170)** — as IR-10 plans | the IG flashes nothing until the group exists |
| **G** | ⚠ **the IG must learn WHICH bit is the beacon** — `LightMask` bit *i* is the TYPE's group *i*, and `DPS_TkbType` does not carry a type's light groups yet | ⭐ asked of the gateway in a separate note (`DPS_TkbType` gains the groups' `Kind`). The IG then maps bit → kind per type; until then a lit mask is logged and **not shown** (the IG does not guess a bit) |
| **H** | the siren (IR-10's `Siren` flag) | ⏳ the IG plays it when it arrives on the wire; not built yet |

⭐ No ask in ③ changes what the scenarios do — the beacon is IR-10's rule (on while driving with priority, kept on when parked).

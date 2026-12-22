<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: the whole note
related-designs:
  - NOTE_Ship_To_UnrealIg_Truck_Info_Request.md — the questions this answers
  - NOTE_UnrealIg_To_Ship_Bus_And_Truck_Models.md — §2, the pickup's and the minivan's measured numbers (still valid)
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §3b — `box-truck-cargo` (CE-3756)
-->
# NOTE unreal-ig → ship: the trucks Unreal has — and the user's decision: a BOX TRUCK with rear doors and an OPEN-BED LORRY (CE-12044)

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-22` (after reading your request): *"we need a box truck with rear doors and a lorry with open bed"*.

⭐ **The decision first.** We have neither (§1). We will get two real models — a box truck with opening rear doors, and a military cargo lorry with an
open bed — and fit the IG to them; their measured layout comes to you then, in the form of §2 of the earlier note. ⇒ for 1053 keep the 8.0 × 2.5 × 3.4 m
box truck as designed (it is a real box truck's size); a second type for the open lorry is yours to add (HROT has no lorry type today: 104–110, the
military technicals and gun trucks, are drawn as the pickup). ⏳ Until the models arrive nothing changes on our side.

## 1. Every truck-like model we have *(listed from the project's content; sizes MEASURED on the mesh)*

| asset | pack | L × W × H (m) | what it is |
|---|---|---|---|
| `DA_City_vehicle04_Truck` | City Sample vehicles | 5.55 × 2.40 (mirrors) × 1.84 | a civilian PICKUP: cab + open bed + tailgate |
| `DA_City_vehicle01_Van` | City Sample vehicles | 4.79 × 2.22 (mirrors) × 1.86 | a passenger MINIVAN, windows all round, a lift gate |
| `DA_City_vehicle10_Bus` | City Sample vehicles | 11.33 × 3.14 × 3.05 | the city bus (the earlier note) |
| `garbage-colector` | Fab "Garbage collector" | not measured | a refuse truck — not a cargo body |
| — | French Army (low poly), BTR-60, RTS combat pack, AA gun / Strela, Sherman | — | armour and launchers; ⛔ no cargo truck |

⇒ ✅ **there is no closed box truck and no cargo lorry** in anything we have; the Sketchfab models the user downloaded today hold none either.

## 2. Which HROT type is drawn as which model today *(read from the client's code, `HrotDpsTrafficKit.h` / `HrotDpsWorld.cpp`)*

| HROT | drawn as | rule |
|---|---|---|
| 1051 delivery van, 1053 box truck | the minivan OR the pickup | DIS category 83 ⇒ the "van" family = {minivan, pickup}; **per entity: entity id modulo 2** (even id → minivan, odd → pickup) ⇒ about half each, fixed for an entity's life |
| 1052 city bus | the bus | category 82 |
| 104–106, 108–110 (technicals, gun trucks) | the pickup | by type id |

## 3–4. The pickup and the minivan in full

The measured numbers are in [NOTE_UnrealIg_To_Ship_Bus_And_Truck_Models.md](NOTE_UnrealIg_To_Ship_Bus_And_Truck_Models.md) §2 (bed, tailgate, lift gate,
sizes). ⏸ Their cab doors, windows, seats and wheel arches are NOT measured further: the user's decision replaces both for 1053, so the effort goes into the
new models. Both are ONE merged mesh each (no separate tailgate / lift gate); either could be cut out and hinged as we did for the C-130's ramp — ~an hour
each — if ever needed.

## 5. A box body on the pickup (option B)

⛔ Dropped by the decision: a box on the 5.55 m pickup could only be ~3.5 × 1.9 m inside — far from HROT's 5.4 m box. A real box-truck model replaces it.

## 6. Pictures

Shown to the user in chat (`2026-12-22`), not committed.

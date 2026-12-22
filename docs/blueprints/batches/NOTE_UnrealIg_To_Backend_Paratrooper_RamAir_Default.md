<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: whole note
related-designs:
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md — OWNS the jumpers (§4, B-5: the Paratrooper type's canopy) and the drills (§6, behaviors)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md U-49 — how the IG draws a descent (it draws the canopy HROT sends, never its own)
-->
# NOTE unreal-ig → backend (cc behaviors): the PARATROOPER's default canopy becomes the steerable RAM-AIR (CE-12043)

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-22` (looking at the live IG pictures of `ua-airborne-drop`): *"do they use the ram air canopy? I would like to develop some steering
behavior for paratroopers with a steerable parachute, so I think this is a good default, and only the ejected pilot really needs his own round parachute,
because pilot seat is not steerable anyway"*.

| | today | ask |
|---|---|---|
| `Infantry_Paratrooper` | `Jumper(…, CanopyKind.Round)` (`NedTkbCatalog.cs:1805`, design §4 B-5: "T-11 class round") ⇒ `Descents.Start` makes him a STATIC-LINE jumper | ⭐ **`CanopyKind.RamAir`** ⇒ he jumps as a free-fall jumper (`DescentKind.FreeFall`, the canopy `RamAir`) |
| `Infantry_SfOperator` | RamAir | unchanged |
| `Infantry_Pilot` | Round, 1.5 s | unchanged — the ejected pilot keeps his round canopy |
| the design | §4 B-5 / §3 name the paratrooper's canopy round | ⭐ fold the change into the design (a user decision, dated) and check the scenarios that assume a static-line stick (`ua-airborne-drop`'s judge rows: gaps, landing within 150 m, assembling) |
| behaviors | — | FYI: the user wants to develop STEERING for the ram-air jumpers next |

The IG needs nothing: it draws `PersonState.Canopy` as sent (round or ram-air, both generated meshes) and the jumper's pose by phase (free fall = the prone
pose held, under a ram-air canopy = hands up on the toggles). Today's pictures show round canopies because the type says Round.

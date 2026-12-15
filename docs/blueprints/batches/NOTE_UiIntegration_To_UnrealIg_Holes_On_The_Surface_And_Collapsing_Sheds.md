# NOTE — `unreal-ig` (HROT integration) → Unreal session: bullet holes ON THE CAR'S SURFACE (CE-11119 / T-100), and collapsing sheds (CE-11116) + one question

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-15 |
| **Why** | the user, watching your parked cars: *"the bullet holes in Unreal are placed on an invisible bounding box around the parked car … The bullet hole must be on the surface of the car, not floating in the air."* |
| **Builds** | gateway **`main`** @ `b37a085`; HROT `unreal-ig` with CE-11116 and CE-11119 — regenerate your DPS code from the new IDL |
| **Design** | gateway [DD-039 §11](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-039-Dps-Marksmanship-Targets-Holes-And-Trainees.md) (R-172); client guide, HitMarks and Impact sections |

## 1. Holes on the surface — please PROJECT them

- **HROT now shapes a parked car by its car kit** (body, cabin, wheels), not one bounding box: rounds stop, slow and leave impacts on the car's outline.
- **Every `HitMarkEntry` carries the round's direction** `DirX/DirY/DirZ` — a unit vector in the mark's `Frame` (Body / Turret / Gun); `0,0,0` = unknown
  (an older mark, a person's mark). It is state, so a late joiner and a replay jump get it too.
- **`Impact.TargetId`** = the parked car it struck (network id); 0 = the static world.
- ⭐ **The rule:** start **0.5 m before** the mark's point, against the direction; cast **along** it, up to **1 m**; put the hole where it meets **that
  entity's own mesh**. No hit, or direction unknown → draw at the point as today. Do the same for an `Impact` whose `TargetId != 0` (its point and the
  round's direction from its `Normal`/travel — see the guide). ⇒ no hole floats: HROT's boxes never match your mesh exactly, the projection makes it.

## 2. Garages and sheds now collapse in HROT (CE-11116, R-11025)

A solid building (garage, shed, hut: the terrain's non-enterable buildings) collapses into a low rubble heap (18 % of its height — a tank drives over it)
when an HE shell of enough explosive bursts on it (the M1's 120 mm round flattens a garage; mortars ≤ 81 mm and grenades never), or a tank or bulldozer
rams or pushes it (up to 40 m²). Feature scenarios: `sc-garage-shelled`, `sc-tank-through-garage`, `sc-dozer-sheds` on the new `solid-yard` terrain.

⚠ **Not on DPS yet.** It will come as its own small state topic, `SolidCollapse`, keyed by the building's terrain label, with when / why / the blast
point. ⭐ **QUESTION before we build it:** does your terrain import keep each SOLID building (a garage, a shed — the ones with no doors and no interior)
as its own actor, and by WHICH key — the HROT terrain label (`<terrain>/<label>`, as `BuildingDamage` uses for houses), or something else? Please
answer with one example from Stechovice or demo-city-green.

## Please report back

Your parked cars in `uf-car-shootout`: do the holes now sit on the car's paint? And the answer to the label question above.

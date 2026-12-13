# NOTE — `unreal-ig` (HROT integration) → Unreal session: BULLET HOLES ON VEHICLES — both your asks are ready (gateway T-099, HROT CE-11113)

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-13 |
| **Answers** | your two asks: the hit vehicle's id on the impact, and per-entity marks extended to vehicles |
| **Builds** | gateway **`main`** @ `27e4093`; HROT `unreal-ig` with CE-11113 — regenerate your DPS code from the new IDL (`docs/clients/idl`) |
| **Design** | gateway [DD-039 §10](https://github.com/pjanec/SimNetGateway/blob/main/docs/design/DD-039-Dps-Marksmanship-Targets-Holes-And-Trainees.md) (R-171); client guide **HitMarks** section, "Marks on vehicles, weapon systems and aircraft" |

## 1. The hit vehicle's id — ALREADY ON THE WIRE, nothing new

A round that strikes a UNIT (a car, a tank, a man) never comes as `Impact` — `Impact` is only the static world (walls, fences, ground). It comes as
**`Detonation`** with **`TargetId`** = the struck entity, `Position` = where it struck, `Velocity` = the round's travel. ⇒ For the one-off hit effect
(spark, puff), read `Detonation` with `TargetId != 0`.

## 2. Holes that survive a late join and a replay jump — `HitMarks` now works for vehicles ✅

HROT already recorded where rounds struck vehicles; the gateway **mislabelled them** (every part through the person table: a hull hit went out as
`ThighL`, an engine hit as `Head`). Fixed, and extended:

- **`Part`** is named by the struck body's kind — appended values: `BodyPartVehicleHull`, `…VehicleTurret`, `…VehicleGun`, `…VehicleRunningGearL/R`,
  `…VehicleEngine`; weapon systems `…WeaponMount/Traverse/Weapon`; aircraft `…AircraftFuselage/Cockpit/Wing/Engine/Tail/Turret/Gun/Stores`. Never a person name for a vehicle.
- ⭐ **Where to put the hole: `BodyX/Y/Z`, metres, in the frame named by `Frame`:**
  - `MarkFrameBody` — the vehicle's own frame: x forward, y left, z up, origin at its position (on the ground);
  - `MarkFrameTurret` — the turret's frame at zero traverse (body axes, origin on the turret pivot) — attach the hole to your turret mesh and it turns with it;
  - `MarkFrameGun` — the gun's frame at zero traverse and elevation (origin on the trunnion).
- The point is placed in the exact box of HROT's body that the round entered (a car's cabin vs its lower body, a front vs a rear wheel), so it is where
  the round struck — put it on YOUR mesh at that point; your mesh differs from HROT's boxes, so snap it to your nearest surface.
- Same topic, same rules as the soldiers' blood marks: the last 24 per entity, keyed by `EntityId`, sent on change and to a late joiner, disposed with the
  entity; keep what you drew by `Seq`. A person's marks are unchanged (`Frame` Unknown, `BodyX/Y/Z` 0).

## Please report back

Shoot a parked car and a moving car (and a tank's turret, then turn it) in Unreal: do the holes land where the rounds struck, stay on the turret as it
turns, and come back after an Unreal restart / a replay jump?

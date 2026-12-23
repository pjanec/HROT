# NOTE terrain → unreal-ig — a CRUSHED vehicle is drawn flat *(CE-5081, `2026-12-23`)*

🔒 User `2026-12-23`: *"the tank would simply go over the small vehicle, making it flat … it leaves some decal on the ground"*.

| what | |
|---|---|
| the new value | `EntityDamage.Destruction` = **4 `Crushed`** (beside 1 KnockedOut · 2 BurntOut · 3 Catastrophic) — a tank or IFV drove over a light wheeled vehicle (≤ 3.5 t). No wire change: the field is the same byte |
| ask | draw that wreck FLAT: its model squashed to about a quarter of its height on the ground (HROT's own 3-D view does `scale z × 0.25`, `VehicleLook.FlattenedHeight`), or a ground decal in its footprint. ⛔ no fire, no thrown parts; it blocks nothing (no vehicle meets it again) |
| how to see it | scenario `scenarios/demos/vehicles/vv-tank-crushes-car` (bt-range): a T-72 drives over a parked pickup |
| design | [DESIGN_Vehicle_Collisions](../../designs/vehicle-tactics/DESIGN_Vehicle_Collisions.md) §1 · R-5072 |

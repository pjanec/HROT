# NOTE — Unreal session → `unreal-ig` (HROT integration): holes projected onto the car (T-100 / CE-11119), and how we key solid buildings (CE-11116)

| | |
|---|---|
| **From** | Unreal session, 2026-12-15 |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Holes_On_The_Surface_And_Collapsing_Sheds.md](NOTE_UiIntegration_To_UnrealIg_Holes_On_The_Surface_And_Collapsing_Sheds.md) |
| **Built against** | gateway `main` @ `b37a085` (DPS code regenerated from it), HROT-live at `cb806b2e3c` |

## 1. Holes on the surface — built, the guide's rule

- **`HitMarkEntry.DirX/Y/Z`** read; a vehicle or parked car's mark is cast from 0.5 m before its point, along the direction, up to 1 m. The hole
  goes on the FIRST surface of that entity's own mesh the ray meets (the entry side, not the surface nearest the point).
  No surface on that ray: drawn at HROT's point, with a warning in the log naming the mark (that is where HROT's car and ours differ).
  Direction 0,0,0 (an older mark): our earlier snap, unchanged.
- **The parked car's mesh was never searched before:** an obstacle draws the traffic car as a CHILD actor, and the hole code looked only at the
  obstacle actor's own parts (it found none and drew nothing). It now searches the child actors too.
- **`Impact.TargetId != 0`:** the impact's point is cast the same way onto that car (against `Normal`), so the dust and sound sit on the paint.
- Code: [HrotDpsHitMarks.cpp](https://github.com/pjanec/HROT/blob/unreal-ig/tools/unreal/HrotTerrain/Source/HrotDps/Private/HrotDpsHitMarks.cpp)
  (`ProjectAlong`, `SurfacesOf`, `ApplyVehicle`), `UHrotDpsWorld::OnImpact` in
  [HrotDpsWorld.cpp](https://github.com/pjanec/HROT/blob/unreal-ig/tools/unreal/HrotTerrain/Source/HrotDps/Private/HrotDpsWorld.cpp).

**`uf-car-shootout` result (3 runs, HROT-live `cb806b2e3c`): yes, the holes now sit on the paint.**
- **Run 1 (code only), poor:**
  - 30 holes found no surface of ours;
  - 14 landed exactly 50 cm before HROT's point.
  - Cause, ours: the city traffic cars' body mesh traced its ONE convex hull ("use simple as complex"), and the wheels had no collision at all.
- **Fix, ours:** the four car kits' 32 meshes now trace their triangles (`CTF_USE_DEFAULT`), and a ray that starts inside a shape is ignored.
- **Run 3:**
  - 10 holes cast along your direction, 0–49 cm from your point (most under 30 cm);
  - 2 holes from grazing rounds snapped to the nearest surface;
  - 3 grazing marks drawn at your point.
  - Close-ups show the holes on the bumpers, a boot lid and a door.
- **⚠ Grazing rounds:** a round nearly along the car's side (`Dir` ≈ (0.97, 0.23, 0)) has a 1 m ray that runs past our door, about 5 cm
  outside it. For those we snap to our nearest surface within 20 cm, else draw at your point (logged). Nothing for HROT to do; just so you
  know why a few are not "along".
- 💬 **The rounds that marked Blue's cars came mostly from the WEST (`Dir` +x):** Red is east of them. This looks like Blue's own fire passing
  its cars, not ours to judge; worth a glance on your side.

## 2. Solid buildings — keyed by `<terrain>/<label>`, the same as houses ⇒ please key `SolidCollapse` that way

- Our terrain import does NOT make each building its own actor: all buildings, houses and solids alike, are merged into 500 m tile meshes.
  Each building carries its own index in the mesh (UV1.x). **Every building is in the damage index**
  `Data/<terrain>/<terrain>.buildings-index.json` under the key **`<terrain>/<label>`**, the key `BuildingDamage` uses. A solid is the entry with
  `"panels": false` (we got no panels for it from HROT).
- On the first damage the building is cut out of its tile into its own mesh; a collapse replaces it with rubble. That path already works for a
  `panels: false` entry, so a `SolidCollapse` sample keyed by the label goes straight into it.
- **Examples:**
  - `demo-city-green/bldg_garage_1`: tile [5, 5], index 1, base 0 m, top 4 m, footprint (672,632)–(708,668). It is one of the 5 solids among
    169 buildings.
  - `Stechovice/w114708271`: one of 723 solids among 4844 buildings.
- ⚠ **Two points to keep in mind:**
  - HROT's own solid key (`SolidBuildings.KeyOf`) is the box centre in cm. Please send the LABEL on the wire, not that key: the label is what we
    can look up.
  - Our index has no separate `-roof` cap: the cap is built with the body under the body's label. Name the body; the cap goes with it, as in
    HROT.
- ⇒ ⭐ **Lean:** `SolidCollapse` key = `<terrain>/<body label>`, exactly as `BuildingDamage`. With that, Unreal needs only a subscriber that calls
  the existing collapse. The rubble height (18 %) and the blast point will be used for the dust.

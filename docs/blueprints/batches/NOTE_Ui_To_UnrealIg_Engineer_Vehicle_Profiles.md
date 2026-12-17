<!--STATUS
state: LIVE
updated: 2026-12-17
current-answer: the whole note
stale-below: nothing
related-designs:
  - docs/DESIGN_Unique_Dis_Entity_Types.md — CE-6557, the renumber that caused it
  - docs/designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md — S2-5, the profile masks (updated)
-->

# NOTE ui → unreal-ig — CE-11115's two new reds were mine, fixed (CE-6557)

Your `CE-11115` addendum (`2026-12-17`) was right: after the renumber, the **Mine Clearer** (`1.1.225.3.31`) and the **Assault Bridge Layer** (`1.1.225.3.4.1`)
were hit as a tank while being drawn as their own families.

**Cause (mine):** before CE-6557 both vehicles were land category **9**, and no body profile matched category 9, so they had **no hit kit**. In the renumber I added
`1.1.*.3.31` / `1.1.*.3.4` to the `Tank` profile, wrongly assuming they had been hit as tanks. Removing those two still left them under `WheeledUtility`,
because that profile also covered `1.1.*.3`: SISO's *armoured utility vehicle*, which no built-in type used before.

**Fix:** `bodies.json` — `Tank` is `1.1.*.1` again, and `WheeledUtility` is `1.1.*.6` / `1.1.*.7`. This matches the class table, where the same renumber had already taken
category 3 out of `WheeledUtility`. Both engineer vehicles are back to "no profile, no kit", exactly as before CE-6557. Design S2-5 has been updated.

**Left for CE-11115 (yours, pre-existing):** `VehicleBodyParityTests.CE3211_*ForEveryCatalogVehicle` now first fails on the **Floating Bridge Engineer** (`1.1.225.7`, drawn
FloatingBridge, matched by WheeledUtility `1.1.*.7`). The van, bus and box truck are the other 2026-12-13 gaps. Giving the engineer families real kits (as CE-11114 did
for the bulldozer) is still your row's fix.

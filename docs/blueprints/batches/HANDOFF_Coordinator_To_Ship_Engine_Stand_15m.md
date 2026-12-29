<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the row table, then the measured basis
related-designs:
  - docs/designs/city-life/PLAN_Living_City.md — §9 SP-3 (the engine stand, revised by R-4459 / R-4460) and SP-4 (every fire + 15 m, kept)
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — §16b FireResponse (yours: where your play sends the engine)
  - docs/designs/weapons/DESIGN_Water_Jets_And_Firefighting.md — §6.2 F-2 (water douses its own side of a wall) — SUPERSEDED for burning buildings by R-4460
  - docs/designs/weapons/DESIGN_Flame_Weapons.md — §9 W2 / §9.8 (the dousing law, CE-3900 / CE-3909)
  - docs/blueprints/batches/DECISIONS_Backend.md — "CE-13322 the engine's stand" (backend's 2 m lean, REJECTED by the user)
-->
# HANDOFF — coordinator → ship: water on a burning house knocks it down, and the engine stands 15 m off (`2026-12-29`, R-4459, R-4460)

Dispatched at `f00bf5af57` — ⚠ RE-DISPATCHED (rule 1a, unstarted: `ship` has not merged `5467f3147f`) with the user's R-4460. Your scope is FROZEN at
that sha. **After CE-13348 and CE-13349.**

🔒 User, `2026-12-29`: *"is 2 meters from the big fire safe?"* → *"yes, keep 15 m and give it to ship"* (R-4459) · *"We are not building firefighting
simulator … spraying water on the house should somehow suppress the fire, no matter where the water actually lands … Our goal is to show the rescue services
in action and actually extinguishing the fire of the house."* → the coordinator's five suggestions → *"Approved."* (R-4460).

| # | row | what | done when |
|---|---|---|---|
| 1 | **CE-13350** — the approved five | **①** water landing on the OUTSIDE of a burning building (wall, window frame, roof) douses the spots it reaches at **half strength** (`ExteriorShare` 0.5, one named constant): the CE-3909 same-side check (`FireDousing.cs:105` `SameSide`) becomes that factor instead of a block; water landing inside counts in full. ⛔ No second dousing model — the existing `Douse` law, `Reaches` and the litres sharing stay. **②** the storey rule stays (`VerticalReachM`); a hit on the ROOF counts for the top storey. **③** `FindEngineStand` keeps `HazardTest` at 15 m (SP-4); drops the `StreamLandsInsideTest` FILTER; needs only that the monitor reaches the burning building from the stand (and the crews can reach the house); `FirefightBehavior` aims the monitor at the outside of the burning room nearest it. ⭐ Use the catalogue's monitor speed (`MunitionTkbCatalog.MonitorStreamMps` 24.3 m/s) — the template's own `32f` is a drifted second copy; ⛔ one constant. **④** the crews unchanged: rescue first, then room by room inside at full strength. **⑤** nothing new for spread (a cooled spot already spreads slower, §9 W5) | rails, red-proved: outside water halves the cooling of an inside spot (`SameSide` as a block restored ⇒ red); a roof hit cools the top storey; `FindEngineStand` answers on `living-town` with the 15 m hazard ON. ⭐ `ir-blast-fire`'s engine rows put back (backend left them out) and passing — a realism row: the house is OUT, with the monitor and the crews both having doused spots. ⭐ Designs updated to the as-built: PLAN SP-3, Urban Incident §16b, Water Jets §6.2 and Flame §9.8 (the same-side rule marked SUPERSEDED by R-4460) |

⭐ Expected, from the catalogue's numbers: a burning room's spot ≈ 150 m² ⇒ ≈ 300 L; the monitor 30 L/s at half strength ≈ 20 s per room, one hose inside
8 L/s ≈ 40 s — a two-storey house burning in about six rooms out in a few minutes. ⛔ Not a firefighting simulator: no heat model, no new spread physics.

⭐ Report with the gate contract (CLAUDE.md) and ONE SMOKE row covering CE-13348, CE-13349 and this.

## The measured basis (coordinator)

| claim | code — how it IS | design — how it was MEANT to be |
|---|---|---|
| the dousing law: intensity falls by litres / (2 L/m² × area), out below 0.05 | ✅ `FireDousing.cs` `Douse`, `DemandLitresPerM2 = 2`, `OutBelow = 0.05` | ✅ Flame §9 W2 (CE-3900) |
| water reaches only its own side of a wall, on its own storey | ✅ `FireDousing.cs:105` `SameSide`, `VerticalReachM = 2` | ⛔ Flame §9.8 / Water Jets §6.2 F-2 — SUPERSEDED for burning buildings by R-4460 |
| a fire is a circle the size of the burning room; the stand's margin is from its EDGE | ✅ `FireZones.cs`, `SceneQueries.cs:266-294` `HazardTest.FireMarginMetres = 15` | ✅ SP-4 |
| the engine stand FILTERS on the stream landing inside the room — and so finds no stand on living-town | ✅ `SceneTemplates.cs` `FindEngineStand`; backend measured (DECISIONS_Backend CE-13322) | ⚠ SP-3 (revised) |
| the monitor: 30 L/s, 24.3 m/s, ≈ 60 m reach; a hose 8 L/s | ✅ `MunitionTkbCatalog.cs:74-78` | ✅ CE-3901 / CE-3915 |
| the crews fight inside, room by room; the monitor plays on the nearest spot | ✅ `FirefightBehavior.cs:40` | ✅ FR-5 |

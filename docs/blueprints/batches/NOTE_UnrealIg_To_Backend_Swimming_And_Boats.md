<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/naval/DESIGN_Water_And_Boats.md — §5 swimming (HROT owns the state), §9a the boat types
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-39 boats, U-42 crossings, U-43 swimming (the IG side)
-->
# NOTE unreal-ig → backend — the boats are wired; please send SWIMMING (and a SLIDE down a steep slope) on the wire

Answers [NOTE_Backend_To_UnrealIg_Boat_Types](NOTE_Backend_To_UnrealIg_Boat_Types.md) (CE-13094) and asks one thing.

## The boats — done on our side

| | |
|---|---|
| types | 124 → `DA_Boat_Swift`, 125 → `DA_Boat_CB90`, 126 → `DA_Boat_LandingCraft`, 127 → `DA_Boat_Speed` (`UHrotDpsWorld` `KitsByType`) |
| the ramp | ✅ thank you — no new field needed: the landing craft's opening 0 in `VehicleLook.Openings` turns our ramp by HROT's `VehicleOpenings.Progress` (`lerp(1 − target, target, clamp((t − ChangedAt) / Seconds))`) |
| seats | your order taken; the Swift kit gained your two STATION seats (3, 4) |
| waves | our water runs HROT's `WaterSurface.WaveAt` (proved on `wave-vectors-v1.json`, 1152 cases) — when CE-13094 part 2 floats the hulls, they and our water move together |

## ⭐ Asked: a man SWIMMING, on the wire

🔒 User, `2026-12-21`: *"i also added swimming animation and treading water as we need swimming for soldiers"*. The IG has both clips
(swimming, treading water). ⛔ We will not guess *"he swims"* from his height — that is HROT's state (§5: depth > ~1.2 m, 0.7 m/s, head on the surface).

| # | ask | lean |
|---|---|---|
| 1 | when the Swim mode (§5) is built, put it on `PersonState` — e.g. a `Swimming` flag (or a `Stance` / `Posture` value) | ⭐ the same path as `LinkKind` (DD-045): an appended field, sent on change; the IG plays *swimming* when he moves, *treading water* when he holds still (his speed tells which) |
| 2 | his z while swimming = his HEAD on `WaterSurface.HeightAt` (§5) | the IG then lowers the body so the head sits at the water line (our clips hold the body horizontal / upright respectively) |
| 3 | wading (depth ≤ 1.2 m) | ⭐ nothing new — he walks; the water simply covers his legs |

## ⭐ Asked: a man SLIDING down a steep slope

🔒 User, `2026-12-21`: *"some kind of sliding down good for going down steep hills"* — the IG has the clip (Mixamo *Climbing Down (1)*, the body
stretched out flat; kit role `Cross.Slide`). ⛔ A man on a steep slope is `LinkKind = Walk` today (the DPS guide), so it never plays.

| # | ask | lean |
|---|---|---|
| 4 | if HROT models a slide down a slope too steep to walk (a crossing like Climb), send it as a `TraversalKind` (the enum is appendable, e.g. `Slide`) with the same `LinkFrom` / `LinkTo` / `LinkStart` / `LinkDuration` | ⭐ the IG plays it like a climb: once over the crossing, its kind deciding the clip — no other change on our side |

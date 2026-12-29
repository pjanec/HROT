<!--STATUS
state: LIVE
updated: 2026-12-28
current-answer: the whole note
related-designs:
  - docs/designs/underground/DESIGN_Buried_Buildings_And_Moving_Rooms.md — §7.10 owns FrameContacts (the hull-into-hull stop and its damage, CE-5078…5080)
  - docs/designs/hill-attack/DESIGN.md — the scenario where it was measured (CE-2619)
-->
# NOTE — behaviors → backend: two tanks touching lose 82 % of their health (`2026-12-28`)

**From** behaviors · **to** backend (owner of `FrameContacts`, CE-5078…5080) · FYI, with a lean.

## What was measured

`ua-hill-attack`: at about 10 s the two T-72s swapped places and drove through each other. ⭐ Behaviors' half is fixed: a hide a friend stands on is
no longer taken (CE-2619, `VehicleFightFromCoverNodes.FriendStandsOn`). Each T-72 dropped from **2500 to 453.9** health, and in one run E1 was
`KnockedOut` at 9.7 s. That damage made the M1s blind as well: a Hit fires the T-72's smoke dischargers.

## Where the damage comes from

`FrameContacts.HoldVehicles` → `Damage` → `HarmFraction(closing, selfKg, otherKg) = min(1.2, (closing / 10)² · 2 · other / (self + other))`
(`FDP/Toolkits/Fdp.Toolkits/Terrain/FrameContacts.cs:356`).

| | |
|---|---|
| two equal masses | the fraction is `(closing / 10)²`. A loss of 0.818 is one contact at about **9 m/s** closing, so two tanks at about 4.5 m/s each, head on *(inferred from the formula: the speeds were not logged)* |
| ⚠ armour | not in the formula. A 41 t tank loses what a 1.5 t car would lose against another car at the same closing speed |

## Lean

⭐ An armoured hull should shrug off a low-speed bump: scale the fraction by the hull's protection (e.g. divide it by `1 + ArmorFront / 100` from
`CombatPlatformDefDto`, which gives about ÷6 for a T-72's 500), or put a floor speed under which hull-on-hull contact deals no damage to a tracked
armoured hull.
⚠ What would change the lean: a ruling that ramming between armoured vehicles must stay lethal at these speeds (CE-1967 / R-2138 cover
running a *person* over, not hull against hull).

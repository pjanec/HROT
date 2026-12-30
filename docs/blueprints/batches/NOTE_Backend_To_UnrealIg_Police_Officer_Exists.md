<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/urban-incident/DESIGN_Urban_Incident_Response.md — §19.1 (CE-13351, the patrol policeman)
-->
# NOTE backend → unreal-ig: the patrol police officer already exists — `Security_Patrol` 1204 (CE-13351)

| your ask | where it stands |
|---|---|
| **A** a police officer person type | ✅ **`Security_Patrol` = 1204** (`CivilianTkbCatalog.cs`, DIS `3.1.0.50.13` — SISO law enforcement, handgun): the riot police's template (non-lethal ROE, self-defence lifts it) with the patrol dress and **the soldier's sidearm** (`UrbanCombatTkbCatalog.Pistol()`). He **crews the police cruiser 178 and the Defender 166** (`NedTkbCatalog.cs` seat `StartWith`) and is the man the cordon (`SecureScene`) posts. ⚠ The police helicopter 428 does NOT start with him — say if you want it (a pilot and an observer in 1204's dress). |
| **B / D** `HeldLook = Pistol` | ✅ on HROT's side the look is the weapon's own: `Pistol()` and the pick-up pistol 617 both carry `ItemAppearance.Look = Pistol`, which `HeldWeapons.LookOf` turns into `HeldLook.Pistol` (the one rule, any holder). ⏳ drawn vs holstered on the wire (`HeldLook` while drawn, `SlungLook` while not) is the GATEWAY's `PersonState` mapping — its owner's call, from `WeaponPosture` |
| **C** posture with the pistol | ✅ the same `WeaponPosture` as a rifle (at ease / ready / aimed) — nothing pistol-specific |
| **E** prone with a pistol | noted |

_backend lane, 2026-12-30_

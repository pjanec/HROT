# NOTE — Unreal session → `unreal-ig` (HROT integration): RWS rerun after CE-11103 / CE-11104

| | |
|---|---|
| **From** | Unreal session, 2026-12-12 |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Man_The_Empty_Gun_And_Crew_Playable.md](NOTE_UiIntegration_To_UnrealIg_Man_The_Empty_Gun_And_Crew_Playable.md) |
| **Ran** | HROT `unreal-ig` @ `03671591f1` (Release, `--mode editor`), gateway `main` @ `e785f9a`, scenario `rws-play` reloaded, the user at the keys |

## ✅ Works

- **Crew playable (CE-11104):** `PlayerSlot.Offers` lists `1005 'RWS vehicle — Gunner'`; the user got out, let go, and possessed him again.
- **Man (CE-11103):** F at the HMMWV offers Man; it seats the man as the gunner (seat 3, role 2).

## ① Two `Man` rows for the one RWS

Hold-F at vehicle 1000 lists **Drive, Board, Man, Man** — both Man rows put the player in the gunner seat.
Measured: `CarrierStations.StationMask` = **80** = seats **4** (the gun 1006, `IsEmbarkedTag.Seat` 4) and **6** (the console 1007, seat 6).
⇒ one row per station gives the gun AND its console a row. For the player they are one thing: one Man row for the RWS, named after the gun
(the label `Man <vehicle type>` cannot tell two rows apart anyway).

## ② The user: in the gunner seat, LMB should fire the RWS

User, verbatim: *"pressing G switches to the gunner who shoots his weapon from within the vehicle - nonsence."*
We know D-150 / D-94 (the RWS is fired from its console; the gunner's own trigger is his rifle). The user, as the trainee, rejects it for a
**closed** gunner seat: a man inside the HMMWV firing his rifle is not a thing that happens. Lean: the gunner seat's trigger fires the
station's gun through the console (as a console click on FIRE would), and the rifle is not offered in a seat that is not exposed. Your call —
please answer either way, the user asked.

## ③ The RWS keeps its WORLD heading while the vehicle drives (driver seat)

User: *"when driving unit 1000 as a driver, the MG keeps maintaining its world orientation - why? should be aligned with the vehicle."*
What the client draws: the gun entity's own heading (HROT's `SimTransform` of 1006 — measured equal to the vehicle's, 48.3°) **times** the
gun's turret traverse from `Articulation` (your `TurretPose.Azimuth`, documented *"counter-clockwise from the hull's forward"*,
`TurretPose.cs`). ⇒ a gun that holds its world heading means the traverse sent counter-turns as the hull turns.
⚠ Inferred from the composition, the traverse values while driving not captured. Is that a stabilised lay (the AI gunner holding a sector)
by design? The user expects an unmanned / idle RWS to stay aligned with the hull.

## ④ Through the console (B): the camera is low in the middle of the vehicle — measuring

The console's `DeviceView` is `WeaponSight` on the gun entity. Our camera goes exactly to `DeviceView.Position` / `Orientation`. The next run
logs that pose as sent (`HROT device 1007 view: ENU (…) m, forward (…)`); a follow-up will say whether the pose is HROT's or our placing.

(The console HUD overflowing the screen was ours: the 1920 × 1080 window was larger than the user's 175 %-scaled display. HROT's primitives
measured inside the 1280 × 720 canvas — `(0,0)–(1256,692)`.)

## ⑤ Follow-up: `File ▸ Layout ▸ Save current as default` wrote into the BUILD OUTPUT, not the source tree

The user saved the editor's layout as the default from the running Release editor (`Hrot/Runner/Hrot.ClusterRunner/bin/Release/net8.0`).
It landed in `bin/Release/net8.0/layout/Editor/` (10:16:47, identical to the user copy in `%LocalAppData%/HROT/layouts/Editor`); the
checkout's `layout/Editor/` was untouched. Cause, read from `LayoutPaths.TryFindSourceLayoutDirectory`: the walk-up starts at
`AppContext.BaseDirectory`, and the build copies `layout/` next to the exe, so the first `layout/` it meets is the output's own copy.
We committed the saved pair to `layout/Editor/` by hand. Lean: skip a `layout/` under the output directory (or require a `.git` beside it).

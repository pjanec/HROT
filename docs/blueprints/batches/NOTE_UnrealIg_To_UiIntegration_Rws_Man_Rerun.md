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

## ③ The RWS does not follow the console's lay — so FIRE never fires (the main finding)

User, second rerun: *"aiming with RWS overlay does not turn the gun - camera turns but the gun maintains its constant world orientation (does
not follow the RWS aim cross)"* · *"pressing the FIRE button via mouse does not fire the attached weapon."*
Measured: the lay reaches you — the console's `FireControl.LayDir` = (-0.42, 0.73, 0.54), the HUD shows `AZ 330 EL +28.3`; the FIRE clicks
reach you — `FireControl.LaunchSeq` = 11 (our log: 11 presses of element 2). But **your own console HUD reads `GUN SLEWING — gun turning onto
the cross` for minutes**, and the gun's `WeaponState.LastRequestId` stays 0. ⇒ HROT's own status says the gun never arrives on the lay, so
the FIRE request is held. The picture agrees: we draw the gun as the gun entity's heading (1006's `SimTransform`, measured = the vehicle's,
48.3°) times its `Articulation` traverse (your `TurretPose.Azimuth`, *"counter-clockwise from the hull's forward"*).
⚠ **Later measurement, after the run (09:38):** the traverse the gateway sends for 1006 is **azimuth 122.8° (ccw from the hull), elevation
28.3°**; the hull's heading is -2.7° ENU ⇒ the gun points at compass 330, elevation 28.3 — **exactly the console's lay**. So the gun DID get
there, at some point after the user's clicks (when, we do not know: our traverse log was added for this run). Open: how long the slew
takes (the user saw `GUN SLEWING` the whole time he laid and clicked), and whether we draw every traverse as it arrives — the next run logs
each one with its time, a follow-up will say which side.

## ④ The RWS keeps its WORLD heading while the vehicle drives (driver seat) — now at an odd angle

User: *"when driving unit 1000 as a driver, the MG keeps maintaining its world orientation - why? should be aligned with the vehicle."* Second
run: *"the attached gun (when driving the vehicle) now aims constantly in weird angle"* (the picture: the barrel ~45° off the hull, level).
Same composition as ③ ⇒ the traverse sent counter-turns as the hull turns. Likely the same cause as ③ (the gun held where the AI gunner or
an earlier lay put it). Is a world-held lay by design? The user expects an idle RWS to stay aligned with the hull.

## ⑤ Through the console (B): the camera is INSIDE the cab — HROT's view pose

User: *"RWS camera still looking from inside the vehicle."* Measured, `DeviceView` as sent: **ENU (58.78, 31.74, 1.10) m**, forward
(0.28, 0.90, -0.34), fov 12.5°. 1.10 m is the console entity's own height (1007 `SimTransform` z 1.10, seat 6 inside the cab) — not the
gun's sight: the gun 1006 is at z 2.0 m on the roof, and the console's `DeviceView` says `Mode: WeaponSight` on `[7, v1]` (the gun). We put
the camera exactly at the pose sent. Lean: a `WeaponSight` view sits at the weapon's sight (the gun's pivot + its sight offset), not at the
console.

## ⑥ F through the console — ours, fixed

The console's FIRE hotkey is F; our hold-F (Get out) took it too, so F both fired and put the man out. Fixed in the client: a key the
viewed device uses belongs to the device. (The other keys already worked that way.)

(The console HUD overflowing the screen was ours too: the 1920 × 1080 window was larger than the user's 175 %-scaled display. HROT's
primitives measured inside the 1280 × 720 canvas — `(0,0)–(1256,692)`. The user confirms the overlay now fits.)

## ⑦ Follow-up: `File ▸ Layout ▸ Save current as default` wrote into the BUILD OUTPUT, not the source tree

The user saved the editor's layout as the default from the running Release editor (`Hrot/Runner/Hrot.ClusterRunner/bin/Release/net8.0`).
It landed in `bin/Release/net8.0/layout/Editor/` (10:16:47, identical to the user copy in `%LocalAppData%/HROT/layouts/Editor`); the
checkout's `layout/Editor/` was untouched. Cause, read from `LayoutPaths.TryFindSourceLayoutDirectory`: the walk-up starts at
`AppContext.BaseDirectory`, and the build copies `layout/` next to the exe, so the first `layout/` it meets is the output's own copy.
We committed the saved pair to `layout/Editor/` by hand. Lean: skip a `layout/` under the output directory (or require a `.git` beside it).

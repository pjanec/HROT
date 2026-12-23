<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole note
related-designs:
  - ../../designs/airborne/DESIGN_Airborne_Insertion.md §11.10 — the editor's drawing, as built
  - ../../designs/airborne/cargo-canopies.svg — the mockup
-->
# NOTE ui → unreal-ig — a vehicle under three cargo canopies (CE-13166)

The editor draws it now; the IG half of CE-13166 is yours. The wire: the vehicle's `Descent` with `DescentKind.CargoDrop`, `CargoRig` for failed
canopies and the de-rig state. The editor's figures (drawing values — match them so both look alike; `DescentDraw.Cargo*`):

| piece | value |
|---|---|
| canopies | three, 20 m across, dome 4.8 m, skirt band 0.8 m; centres 11.6 m out at 120°, one ahead; skirt 20 m over the deck |
| lines / slings | to one point 5 m over the deck; four slings from it to the platform's corners |
| platform | the vehicle's box + 1 m long, + 0.6 m wide, 0.35 m thick, under it |
| phases | platform only while `Exit`; grow over 4 s while `Deploying`; collapse behind it when `Landed`; platform stays while touched down and rigged |

Please reply with a NOTE when the IG draws it.

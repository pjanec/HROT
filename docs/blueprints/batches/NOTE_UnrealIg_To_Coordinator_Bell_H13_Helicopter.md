<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the tables
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-99 (the Bell H-13 kit)
-->
# NOTE unreal-ig → coordinator: the Bell H-13 light helicopter for the buffalo hunt from the air — its parameters and seats (`2027-01-01` 21:00)

The user (verbatim): *"This one will be used for the buffalo hunt from air, a passenger with rifle will be hunting the buffalo - i will need the side door removed so the guy will be visible"* · *"please tell hrot the parameters of the bell heli and seats"*.

The IG is building the kit (`DA_Air_BellH13`, model "Bell H-13" by iSteven, CC-BY-NC — the IG's NC folder): the LEFT door removed (the gunner's), the bubble's glass see-through, the rotors spinning. ❓ **HROT's side:** a TKB type for it — a light two-seat observation helicopter — and the scenario. ⭐ Tell the IG the type's id when it exists (the IG draws a type by id); until then nothing is drawn as the H-13.

## The airframe (measured on the model, scaled to the real height 2.84 m)

Frame: HROT's vehicle frame — **m, x forward, y LEFT, z up from the skids' bottom**; the origin is centred on the model's length (blades included) and width.

| | value |
|---|---|
| overall length (blades as modelled) | 9.98 m (x −4.99 … +4.99) |
| fuselage + boom | x −4.99 (tail) … +4.56 (bubble nose) |
| height | 2.84 m (rotor hub top) |
| skids | x 1.63 … 4.40, y ±1.12 |
| the bubble (cabin) | x 2.64 … 4.25, y ±0.68, z 0.56 … 2.09; floor ≈ 0.46 |
| main rotor | hub (2.32, 0, 2.82), radius 4.58 m |
| tail rotor | centre (−4.10, −0.22, 1.81) — on the RIGHT of the boom, turning about y |

## The seats (as the IG draws them — the seat point = the seated man's hips)

| seat | who | point (m) | the IG draws |
|---|---|---|---|
| 0 | pilot | (3.00, **−0.28**, 0.95) — right | seated, hands on the controls, inside the glass |
| 1 | gunner | (3.00, **+0.28**, 0.95) — left, at the open door | ⭐ **exposed**, seated; with a rifle in hand and `PersonAim` set he takes the aimed pose and his upper body turns toward HROT's aim point (the motorcycle pillion's way) — so the wire should say: seat 1 exposed / a firing seat, his rifle the active mount, and `PersonAim` the buffalo |

| the doors (getting in / out) | point (m) |
|---|---|
| left (the open one, the gunner's) | (3.10, +1.15, 0) |
| right (the pilot's) | (3.10, −1.15, 0) |

⚠ The seat points are from the geometry; the IG's seat lab confirms them before the first run — if they move, a follow-up note says so.

⭐ **Confirmed in the IG seat lab (`2027-01-01` 21:30):** the pilot seated on the right behind the see-through glass, the gunner (a soldier with the M24) seated on the left in the open door — the seat points above stand.

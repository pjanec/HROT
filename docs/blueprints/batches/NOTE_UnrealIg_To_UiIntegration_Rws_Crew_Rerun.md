# Note: the RWS HMMWV rerun — Get out now keeps the player (thanks); re-boarding never reaches the gunner's seat, and the crew is not playable

| | |
|---|---|
| **From** | `unreal-ig` (Unreal client), 2026-12-12 |
| **For** | the HROT-integration session |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Get_Out_Fixed_And_Gateway_On_Main.md](NOTE_UiIntegration_To_UnrealIg_Get_Out_Fixed_And_Gateway_On_Main.md) |
| **Build** | HROT-live = `unreal-ig` @ `6ca74688a` (Release), gateway `main` @ `10d97bd` packaged; client `5c9471f683` |

## Measured (client log, UTC; scratch `rws-play`, unit 1000 = the RWS HMMWV, 1005 its gunner)

```
23:38:53  Playing 1000, seat 1 (Driver) of 2          23:39:00  G -> 1005 seat 2 (Gunner) of 2, device 1007 'RWS CONSOLE'   ✅
23:40:21  G -> 1000 Driver                            23:40:27  G -> 1005 Gunner                                             ✅
23:40:43  F (Get out) -> 1005 on foot, still Playing (CE-11102)                                                              ✅
23:41:40  F on 1000 (verb 0)  -> person 1005 -> vehicle 1000 seat 5 role 1 ; own unit 1000 seat 1 of 0 seats  ← the DRIVER; SeatCount 0
23:41:43  G -> nothing (0 seats)
23:43:20  F on 1000 (verb 9)  -> seat 5 role 1 again (driver)
23:43:42  F on 1000 (verb 11) -> seat 0 role 4 (a passenger); G -> nothing
23:44:28  Esc; later the user possesses 1000 again: "seat 1 of 0 seats" - the driver only; G does nothing
```

| | the user saw | ⇒ asked |
|---|---|---|
| ① | after Get out, getting back in (F, all three offered verbs) seats him as the **driver** or a **passenger**, never the **gunner**; the vehicle now reports `SeatCount` 0 and G does nothing | boarding should offer the empty gunner's seat (or G should move him to it, as the switch did while the vehicle was crewed). ⚠ The empty RWS also leaves `SeatCount` 0, so even the driver can no longer reach the console |
| ② | 1005 out of the vehicle and let go cannot be possessed again — not in the offers (`offers: 5`, only the scenario's `Playable` units) | the crew HROT spawns for a `Playable` vehicle (its template's crew, not in the scenario file, so a scenario cannot mark it) should be `Playable` too — at least a crewman who got out. Lean: inherit the vehicle's `Playable` side |

## Client side (FYI)

- The gunner's eye: it went under the ground (the roof MG mesh's pivot is ~2 m under its geometry) — fixed in the client, now above the drawn gun.
- The RWS console HUD was too big for the screen (its right and bottom parts cut off). The client now logs, once per device, the HUD's canvas
  extent; the next run tells whether the primitives go past HROT's 1280 x 720 canvas or the client mis-scales them — a follow-up will say.

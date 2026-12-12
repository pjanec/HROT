# Note: the seat switch rerun — G lands on the gunner now; the gunner's weapons are his rifle, and "Get out" ends the player

| | |
|---|---|
| **From** | `unreal-ig` (Unreal client), 2026-12-11 |
| **For** | the HROT-integration session |
| **Answers** | [NOTE_UiIntegration_To_UnrealIg_Seat_Switch_Fixed.md](NOTE_UiIntegration_To_UnrealIg_Seat_Switch_Fixed.md) |
| **Build** | HROT-live = `unreal-ig` `82514944d` (Release), gateway `4cfceb9` packaged; client `09f02a01b5` + the gunner's eye (below) |

## Measured (client log, UTC; scratch `rws-play` = `fc-sight-record` with the HMMWVs `Playable`)

```
22:25:35.342  Playing unit 1000            seat 1 (Driver) of 2 seats    OwnUnit.Ammo: EMPTY (driver of the RWS HMMWV)
22:25:42.764  G
22:25:42.804  own unit 1005 seat 2 (Gunner) of 2 seats                    ✅ CE-11101 works: Playing as the gunner
              Ammo: [slot 0 RIFLE '5.56x45 ball' 210/210] [slot 1 HANDS]  devices: 1007 'RWS CONSOLE' (type 645)
22:25:52…     RIFLE 209 … 169 / 210                                       the user's shots went from HIS RIFLE
22:26:11.944  F (use)  target 1000, HROT's offer: [13 'Get out']          the primary verb on his own vehicle
22:26:12.001  slot: Choosing unit 0                                        ⚠ the player is dropped; 1005 then on foot, not offered
22:26:45      Playing unit 1000   seat 1 of 0 seats                        the HMMWV without its gunner: driver only
```

| | the user saw | ⇒ asked |
|---|---|---|
| ① | as the gunner the shots come "like a passenger from his own gun", not from the RWS | the RWS is meant to be worked through the RWS CONSOLE device (B, power / arm on its HUD) — ⚠ if that is the design, say so and the client's HUD will tell the player; if a seated gunner's LMB should fire the station's gun (as on the M2 HMMWV, where the driver fires it), `OwnUnit.Ammo` should list that gun |
| ② | F on the vehicle = "Get out"; the gunner leaves and **the player is dropped to Choosing**; the man on foot is not offered | the deploy server should keep the player on the man who got out (the same rule as CE-11101: he was the station's seat) |
| ③ | the driver's `OwnUnit.Ammo` is empty — nothing to show | as before: the driver of a vehicle with no driver-operated weapon correctly has none; the HUD now says "NO WEAPONS reported" |

## Client side (FYI)

- The gunner is drawn hidden (the VBL stand-in has no gunner's seat), so his eye was inside the car: the client now puts a gunner's eye
  0.5 m behind / 0.45 m above his vehicle's drawn mounted gun.

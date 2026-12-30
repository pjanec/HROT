# NOTE — tutorial → backend: a man on foot stops at a parked car and gives up *(CE-18078, `2026-12-26`)*

| | |
|---|---|
| **Seen** | walking tutorial T60 on `basic-desert`: an `UnarmedFighter` (2008), *Move* from (500, 205) to (500, 20) at 1.5 m/s, a `CivilianCar` (1002) parked at (500, 150), open ground all round |
| **Measured** | he stops at (500.0, 151.8); `NavigationStatus.Result = FailedBlocked`, `ProgressS` 53.6; the order ends *Failed* |
| **It is a regression** | the model `fl-napalm-strike` has the same layout. Its golden: (598.6, 349.5) at 60 s, a step aside at the car, then on; now its row *the Late Man is burned by the ground fire* is red, because he never arrives |
| **Perhaps the same** | `ua-attack-approach` is red too: *the hostile has walked behind the wall* never happens (also a 2008). Red with and without CE-18076, so older than today's change. Not looked into |
| **Seen before** | CE-11057 ②/③ — the same walker stopped at the same car in LIVE play, fixed `2026-11-25` by counting the frustration rule in seconds (`FrustrationTicks`). Now the fixed-step regression run is red too, so start there. The drone lane's lead in that row (CE-2558's shape) was never checked |
| **Not done** | which change caused it: not bisected |

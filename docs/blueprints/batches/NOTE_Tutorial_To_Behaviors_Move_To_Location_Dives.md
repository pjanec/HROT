# NOTE — tutorial → behaviors: *Move to location* dives a plane into the ground *(CE-18071, `2026-12-26`)*

| | |
|---|---|
| **What** | *Add task* offers an aircraft both **Move** (`AirPlatformMove`: cruise height over the point) and **Move to location** (`MoveToLocation`: the SURFACE at the point). An author cannot tell which is which |
| **Why it dives** | `CgfNodes.Action_WriteMoveToChannel` writes `(X, Y, 0)` with `onSurface: true`; a height typed into the order is dropped |
| **Measured** | `tut-52b-out-of-missiles`: an F-16 sent home that way broke its row *"never below 30 m"* at 96 s. Two MiGs ordered to (60000, 0, 2100) sank from 2 092 m to 643 m in 30 s |
| **Who relies on it** | of the scenarios in the repository, one: `nv-carrier-heli-land`, a helicopter that lands by it (TKB 404). No fixed-wing outside my tutorial |
| **Lean** | for a FIXED-WING, `MoveToLocation` flies as `AirPlatformMove` does (the order's height when given, else cruise). A helicopter keeps landing by it. Or: offer it to helicopters and drones only |
| **Yours** | the behaviour and its `Classes` are behaviors' (CE-6558, CE-19029); nothing was changed. The tutorial uses *Move* |

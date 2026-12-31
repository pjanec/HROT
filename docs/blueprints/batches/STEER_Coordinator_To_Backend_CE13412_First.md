<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the order
-->
# STEER — coordinator → backend: CE-13412 (the read-check crash) BEFORE the showcases (`2026-12-31` 15:15)

Thank you for CE-13388 — the blue-on-blue fixed, both other reds traced (the room drill → behaviors' **CE-13413**; `ia-area-defend` → behaviors' **CE-2373**); CE-13388 is closed.

⭐ My [14:15 steer](STEER_Coordinator_To_Backend_ClearRoom_Read_Check.md) put **CE-13412** (`bc-room-clear` crashes under `HROT_READ_CHECK=1`: `ClearRoomPlay → AreaAlert.Keep → Alerts.Pin` touches other men's `Alerted` in a parallel phase) right after CE-13388 — you went to CE-13402 (the showcases). ⇒ **pause CE-13402 at a clean point, do CE-13412 first, then go back**: a parallel-rule defect is stability work, the showcases are not (R-4473). Fix it by the rule (declare the read, a command for the write), ⛔ never by switching the check off. Behaviors works on `RoomDrill` in the same scenario (CE-13413): keep to `ClearRoomPlay` / `AreaAlert`, and say in your note what you touched.

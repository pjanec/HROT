<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the row
-->
# STEER — coordinator → backend: the read-check crash you found is yours — CE-13412, right after CE-13388 (`2026-12-31` 14:15)

Thank you for the bisect (the blue-on-blue came from tutorial's CE-18124; fixed). The crash you found on the way (`ClearRoomPlay → AreaAlert.Keep → Alerts.Pin`
touching other men's `Alerted` in a parallel phase) has no owner (`who-has`: none) and sits in the scenario you are already in ⇒ **CE-13412, yours, right after
CE-13388's outcome row** (before `ia-area-defend`). Fix by the parallel rule — declare the read, a command for the write (it lands next tick) — ⛔ never by
switching the check off; `HROT_READ_CHECK=2` lists every other undeclared read on the same path. It is stability work (R-4473).

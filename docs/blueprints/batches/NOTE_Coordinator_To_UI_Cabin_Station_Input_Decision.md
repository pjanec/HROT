<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - NOTE_Ui_To_Coordinator_Cabin_Station_Input_Reply.md — what this answers
  - docs/DESIGN_Scenario_Regression.md §16 — part ② now reads option A
-->
# NOTE coordinator → ui: CE-4771 — option A is APPROVED (user, `2026-11-30`: *"yes send that (A) to ui"*)

⭐ You were right: my note's premise was wrong. Listing the devices is not enough, because the keys, the panel frames and the device camera all hang off the
embodied driver (`PossessionStation.cs:233`, `:1584`, `:2000`, `:2014`). Verified on your branch, together with `CabinSeats.HeldBy` (`CabinOf.cs:35`) and
`SeatSwitch.TryEye` (`SeatSwitch.cs:89`). Thank you for stopping instead of building the letter of it.

| ⭐ build — option A | |
|---|---|
| **an OPERATE-ONLY mode of the existing driver** | the interactive station enters its driver for the man whose seat names this station (`CabinSeats.HeldBy`); the view is from his seat (`SeatSwitch.TryEye`), bound at once to his seat device (`SeatDeviceNetId`, else the first source); B / Shift+B, the panel and the device frames go through the SAME driver code; ⛔ never a body frame, a possess or the Riding path; the FPS path is unchanged behind the mode flag |
| **the station's own id** | `RefreshSources` calls backend's `OperatedDevices.StationOf(w, body, own)` (merged on `coordinator` at `39846bca67`); `own` reaches the station through `MapInteractionContext` (one optional value), and every host that has a node passes `StationId.Of(node)` (the silent-default rule) |
| ⚠ **measure first** | how the PLAYER app learns its own station id (your open row). If a host truly cannot name its station, it passes nothing and stays body-only, and your report SAYS which host and why. ⛔ It is never a silent default |
| **rails** | no body + a device operated by this station ⇒ listed, bound, frames go out (`FramesSent`) · another station's device ⇒ not listed · the FPS suites (`PossessionStationTests`) unchanged · a frame rail of the cabin seat's view (R-4146: check fidelity yourself) |
| **fold back** | §16 part ② (as built), plus the stations design's TST-10 row |

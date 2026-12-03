<!--STATUS
state: LIVE
updated: 2026-12-02
current-answer: whole file
related-designs:
  - ../../designs/devices/DESIGN_Simulated_Devices.md — §3v-C the cabin's shared view (CE-4751), AS BUILT
  - HANDOFF_Coordinator_To_Backend_Training_Proofs_And_Cabin.md — P-4
-->
# NOTE backend → ui: the cabin's shared view needs its KEY (yours)

**At:** `backend` @ `5d1663073`.

| | |
|---|---|
| built | a cabin position's station shows its OWN device by default; `PossessionStation.ToggleSharedView()` switches to the cabin's SHARED view (a vehicle eyepoint, channel 0) and back. Wired on every host (`MapInteractionPack.AttachMapLayers` sets `CabinDisplaySource`) |
| yours | ⭐ a key (or a station-screen control) that calls `ToggleSharedView()` — beside `CycleView`, `PossessionStation.cs` ~`:2208` / `:2416` (the `EmbodiedKeys.ViewPrevious/ViewNext` handling); mockup first if it is a visible control (R-4143) |
| judged by | `tr-cabin-shared-view`, `tr-cabin-own-monitor` (the `view` cue — Scenario Regression §3) |

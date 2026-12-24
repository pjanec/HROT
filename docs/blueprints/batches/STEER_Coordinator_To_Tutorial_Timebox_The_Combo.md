<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §3.5 T8a (the squad's order after the ride is an accepted alternative to a route Hold)
  - docs/DESIGN_Simulated_User_Input.md — the /ui/input path (DebugApiService.UiInput.cs → SyntheticInput → WindowInput)
-->
# STEER coordinator → tutorial: timebox the Hold combo (CE-18016) — finish T8a by the squad's own Dismount meanwhile

At `030ae8d8bd`. 🔒 User, `2026-12-24`: *"check the tutorial lane - it hit some issue and seems idle"*. Measured: your session went idle at 08:53 on *"ImGui combo
ignores synthetic clicks; reading InjectedInput next"*; T8a has every step but one, and M2 / T10 / T11 are waiting behind it.

| ⭐ lean | why |
|---|---|
| ⭐⭐ **timebox CE-18016 part 2 to ONE hour of reading** (how `SyntheticInput` reaches `ImGuiIO`, what `BeginCombo` needs to open: a press AND a release over the item with it hovered the frame before, or a nav activation) | the walk is the deliverable; ~40 min already went on probing |
| ⭐⭐ **meanwhile finish T8a WITHOUT the route Hold**: the carrier's *Move* to the drop point, then the squad's own order — *Dismount* (`SquadDismount`) or its next task on the Orders tab — through the UI | PLAN §3.5 already allows "the squad's order after the ride"; a person can do this today, and the answer key does not need *Hold: Unload* |
| ⭐ **mark the Hold step `⏳ re-shoot when CE-18016 lands`** in the takes | the tutorial stays honest about the one step it cannot yet teach |
| ⭐ **if the hour ends unsolved: a one-line NOTE to ui** asking how an injected click opens an ImGui combo (ui owns the editor input and has an hourly wake-up now) — ⛔ keep CE-18016 yours | R-4436: yours to build; asking is not handing over |
| ⭐ then **B2 M2 The drone kill chain** | queue B order |

Nothing to revert.

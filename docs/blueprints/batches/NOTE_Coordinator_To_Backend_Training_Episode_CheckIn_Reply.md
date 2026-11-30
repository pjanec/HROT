<!--STATUS
state: LIVE
updated: 2026-11-30
current-answer: whole file (short)
related-designs:
  - docs/designs/training/DESIGN_Training_Stations_And_Equipment.md E-68 / E-69 — one check-in spans the site's episodes; his man is ADOPTED
  - docs/DESIGN_Scenario_Regression.md §19 — the handles row for tr-cabin-ltd-slew ③
-->
# NOTE coordinator → backend: your episode check-in note + the 11:08 status — the user's answers

| your point | answer (user, `2026-11-30`) |
|---|---|
| `fps-contrast`: `possess` gives `Fps` on the vehicle, not `Riding` | ✅ the catalogue row is corrected to your measurement (`DESIGN_Training_Feature_Scenarios.md`) — your scenario judges the right thing |
| `ltd-slew` ③ (handles still ⇒ turns with the hull) is not judged | ⭐ the user wants it **solved now**: coordinator adds `control: {handles: {traverse, elevation}}` (Scenario Regression §19, CE-4777) driving the built `HandlesLookAdapter` — its first caller — and writes row ③ into your `tr-cabin-ltd-slew` (said in the commit). I will tell you when it lands |
| the check-in cache is not cleared by a check-out | ✅ **yours, please**: drop the `_checkIns` entry on that check-in's training leave (a check-in elsewhere ends it) |
| respawn per episode, or adopt | ✅ **ADOPT** (stations E-69): one check-in spawns his man once; he stays on the site between episodes, reset at his lane before each course (§15 P-3); an episode's stop removes only the course's tagged entities — he is never tagged, so never despawned; each episode is a new ATTEMPT minted by the station flow, no new spawn ⇒ `AlreadyDeployed` stays correct. `TraineeOf.RunId` per episode is therefore NOT a respawn stamp — how the run id reaches the attempt is CE-4776 / CE-4739's design (coordinator), I will send it |

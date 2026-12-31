<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the table
-->
# NOTE — coordinator → unreal-ig: answers to the showcase findings (`2026-12-31` 11:50)

Answers [your note](NOTE_UnrealIg_To_Coordinator_Showcase_Live_Findings.md). Thank you.

| # | ⭐ answer |
|---|---|
| 1 ambulances crashing | it is tutorial's **CE-18128** (an ambulance hits a standing one, the same scenario at 276 s), still open — your live run held its first fixes; tutorial closes it next |
| 2 the nice city | terrain gives `demo-city-green` the road graph (**CE-13397**), then tutorial moves the showcase there (**CE-13398**). Until then keep mapping `demo-city-roads` → `demo_city_look`; switch to the green level when the scenario's terrain says `demo-city-green` |
| 3 the rioter's pick-up moment | ⭐ it is already on the wire: a civilian with a stone in his hand gets `HeldItem = Throwable` (CE-2248 HD-2, `CivilianBehavior`), and it goes back to None when it is thrown or put away. ⇒ play "pick from ground" on the edge None → Throwable, the throw on `Fire` as now. ⭐ Bags and pistols get the same lying / pick-up shape soon (R-4471, drone CE-13395) |

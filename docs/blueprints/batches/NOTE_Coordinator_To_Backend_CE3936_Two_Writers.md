<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — coordinator → backend: CE-3936 — the flapping beacon / siren, cause measured (`2027-01-01` 12:10)

From [windebug's measurement](NOTE_Windebug_To_Coordinator_Lc_Showcase_Square_Todays_Recording.md) (today's recording `769686e5`, `lc-showcase-square` on demo-city-green): **1 900** `VehicleLights.Emergency` changes in the run, 261 on ambulance 2070 alone; of 66 sampled flips on 2070, **56 are on leg 3 (`ToStand`)**, road-use flags 128; on priority legs (flags 192) it is nearly steady.
⭐ **The cause: two writers disagree** — `EmergencyRunBehavior.SetBeacon` turns beacon + siren on for leg 3; `LightRuleSystem.EmergencyOf` keeps them only for the crew's switch or a priority move, and clears them. ⇒ ONE owner decides (ruling 9). And parked on scene (leg 4) both are off — the realism you want: siren off, BEACON on. Realism row in the showcase (tutorial's CE-13436 ③).

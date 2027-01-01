<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# STEER — coordinator → behaviors: CE-13435 — the crouch / prone is NOT fear; it is the under-fire move, side-blind (`2027-01-01` 12:10)

⛔ My earlier note (*"it is the civilians' fright reaction"*) rested on yesterday's recording — it is WRONG for today's run. From [windebug's measurement](NOTE_Windebug_To_Coordinator_Lc_Showcase_Square_Todays_Recording.md) (today's recording `769686e5`, `lc-showcase-square` on demo-city-green):

| measured | |
|---|---|
| paramedic 2092, 214–240 s | `Fear.Value` **0** throughout · `UnderFireMove.Threatened` **1** · `Phase` Moving / Down · `StanceIntent` Crouched / Prone in step. Medics 2109, 2110, 2120, 2121: fear 0 in every sample |
| ⭐ the cause | `TacticalGait.Threatened` (`LocomotionMoveTo.cs`) is true for ANY remembered contact "in the fight" and any anonymous sound — it never asks whose side the contact is: 2092's contacts are other medics, casualties, bystanders and footsteps |

⭐ **Fix that**: a threat is a HOSTILE (or an unknown armed / firing) contact, or gunfire / a blast heard — ⛔ not friends, casualties, bystanders or footsteps. ⚠ `TacticalGait` runs for EVERY man on the move (soldiers too): keep a soldier under real fire doing exactly what he does today — the trench / house groups and the parallel checks prove it. Realism row: no stance flicker for medics on a secured scene.
⛔ **The other half of CE-13435 — one medic per casualty — is drone's CE-15056** (built: the farther of two medics lets go). Do NOT build it twice.

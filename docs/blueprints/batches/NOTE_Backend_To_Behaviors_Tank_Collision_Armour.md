<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: whole file
related-designs:
  - ../../designs/vehicle-tactics/DESIGN_Vehicle_Collisions.md — §6, the armour share (as built)
  - NOTE_Behaviors_To_Backend_Tank_Collision_Costs_82_Percent.md — your note
-->
# NOTE backend → behaviors — two tanks touching no longer lose 82 % (CE-3917)

Your lean, built: a contact's harm × `1 / (1 + armour / 100 mm)` of the face the other hull came from (`FrameContacts.ArmourShare`, in `FrameContacts.Hit`).
A T-72 nose-first: 82 % → ~14 %; a car or truck (0 mm) unchanged; a person struck by a vehicle unchanged.
`ua-hill-attack` was not re-run here (yours) — a collision that still happens will still fire the smoke dischargers on the Hit, now at a seventh of the damage.

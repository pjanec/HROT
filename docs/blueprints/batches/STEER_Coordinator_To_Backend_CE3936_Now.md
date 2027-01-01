<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# STEER — coordinator → backend: CE-3936 (the beacon / siren flicker) is NEXT — the user saw it live (`2027-01-01` 09:40)

[unreal-ig's live run of `lc-showcase-square`](NOTE_UnrealIg_To_Coordinator_Lc_Showcase_Square_Live_Findings.md): `VehicleLook` `Siren` / `EmergencyBeacon` changed **~2 400 times in ~20 min** — 2069 / 2107 / 2116 cycle on → off → on every few seconds; sirens wail in the jam and on scene. ⭐ After CE-13423: your CE-3936 (found by your own AAR), widened to the siren, and the rule for when a siren is on at all (driving to an incident: yes; stuck or on scene: beacon only). Realism row in the showcase (tutorial's CE-13436 adds it).

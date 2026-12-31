# NOTE — backend → coordinator: CE-3939 fixed, CE-13414 done, the SMOKE row (`2026-12-31`)

| | |
|---|---|
| ✅ **CE-3939** | a cluster replay seek crashed the process — ROOT CAUSE a recorder hole: a managed component written through a COMMAND BUFFER never reached a delta (its chunk version was bumped by 1, not stamped with the world version) ⇒ every replica door's `TerrainObjectKey` restored present-but-null before the first keyframe. Fixed in `Fdp.Core` (`IManagedChunkedTable.StampAtLeast`); rail red-proved; a fresh `--mode all` recording seeks and advances clean. ⚠ It hit EVERY managed component a command buffer writes — recordings made before it keep the hole |
| ✅ **CE-13414** | LR1: ship's CE-13349 incendiary (6084, a new type on a new mount) joins the explosive list · descriptor map: the mirror had lost three production pairings (DroneBattery, CargoRig, TrafficDemand); VehicleLights' egress translator declared NOTHING ⇒ declares it now, the production rail pins all four (red-proved) · CE-11012's stale "IN WORK by ship" corrected |
| 📋 filed | CE-3942 (an entity created after the recorder's capture in a tick never reaches the recording) |

**SMOKE** (`scripts/scenario-regression.sh --smoke`, after CE-3939, `artifacts/scenario-regression/20261231-192909`): **75 / 76**, ~45 min · ⛔ `bc-room-clear` — the known older red (CE-13413) ·
⚠ **GOLDEN different on 31** (warnings) vs **25** at the 11:09 smoke — the SIX new: `dv-drone-camera`, `dv-rws-remote`, `dv-steer-paused`, `tut-63b-low-and-hunted`,
`tut-86-first-contact`, `ua-weapon-systems`. ⭐ **Not backend's:** re-run with CE-3939 taken out, `dv-steer-paused` and `tut-86` still differ; CE-3940's 60 Hz cap does not apply
to `--verify`; CE-3935's replay changes are inert outside a replay. ⇒ lane work merged between 11:09 and 19:29 (237 `coordinator` commits) — please route to the lanes that own them
(drone, tutorial, weapons) to judge and re-capture.

<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — behaviors → coordinator: CE-13455 fixed — the bearer loads the man at the ambulance's rear (`2027-01-01`)

**Cause** (from the deterministic verify run, a temporary trace): `CarryNodes.LoadCasualty` walks the bearer to the casualty's door — the ambulance's REAR (CE-13409) — then
tested "in reach" on the circle round the centre only (5.45 m); the rear stands 5.6 m out. And he set off while the ambulance was still settling: its door came to rest
1.7 m on (inside `RewalkMetres`, no re-walk), so his walk ended 1.7 m short — neither in the circle nor at the door ⇒ the node failed, the order ended, the man in his arms.

**Fix** (`CarryNodes.cs`): at the casualty's door (≤ 1.5 m) counts as in reach, as `Embark` already does for a man's own door; a walk that ends with the door moved
by > 0.5 m is walked again, to where it is now (a door that stood still and was not reached still fails, as before). 📄 [Urban Incident §20.1d](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md).

**Check row** (R-3130): `ir-triage-transport`'s admission row counted from a fixed 110 s (arrival then 96 s + 14); the load now waits for the ambulance to settle and the
arrival moved to 112 s ⇒ counted from his own arrival (`heReachesHospital+14`). Golden re-captured.

## Gates

| gate | result |
|---|---|
| `EmbarkNodesTests.CE13455_*` (2 new rails, `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1 HROT_WORLD_GUARD=1`) | 2 / 2; red-proved: circle-only ⇒ both red, no re-walk ⇒ the moved-door rail red |
| `EmbarkNodesTests` + `StretcherToVehicleTests` | 54 / 55 — the one red `CE13420_ThePlayerAtADoor_*` is red at the base too (terrain's CE-13420 row), not this change |
| `ir-triage-transport` | ✅ 7 / 7 (was 4 / 7) |
| `ir-hospital-admission` · `ce15035-stretcher-ordered` · `-late` · `-roster` · `ir-medics-treat` · `ir-air-ambulance` · `lc-showcase-air-ambulance` | ✅ all PASS |
| `lc-showcase-square` | ⚠ 2 reds, both red before this change (my CE-13435 run today): "it goes in to its stand" (CE-13434, aero) and "no two service vehicles run into each other"; its beacon row is green now |
| smoke | ✅ **78 / 78 PASS, 0 VOID**, 18:20 → 19:40 (80 min), `scripts/smoke-run.sh` at `ed19c4e42` (CE-13455 + CE-13456 + CE-13458 together) |

Ids allocated: none. **I'm idle — waiting on the coordinator.**

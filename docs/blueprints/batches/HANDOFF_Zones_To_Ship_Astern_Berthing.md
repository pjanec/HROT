<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole handoff
related-designs:
  - docs/designs/naval/DESIGN_Open_Sea_Navigation.md — §3 OS-R5…R7 and §7 the berth as built (CE-5087): the leg into a Moor, and backing out
  - docs/designs/naval/DESIGN_Vehicles_With_Decks.md — §5m the ferries; the Cinderella's stern ramp (zones, branch zones-cinder)
  - docs/blueprints/batches/HANDOFF_Zones_To_Ship_Vehicle_Drive_On.md — CE-5123, whose os-carrier-loads vehicle rows need this berth
-->
# HANDOFF zones → ship — **CE-5132: a ship BERTHS STERN-FIRST** (the Cinderella's stern ramp at the quay)

**Dispatched at** the commit that adds this file. Your scope is FROZEN at that sha; later documents are FYI.

🔒 User, `2026-12-25`: *"give the astern berthing to the ship lane, They are still fighting with their current assignment."* ⇒ ⭐ **queue it after your current assignment and after CE-5123** (the drive-on handoff). It is not urgent.

## Goal
A ship whose ramp is at the stern (the Cinderella, TKB 159) backs into a `Moor` berth so that her stern ramp meets the quay. Then the open-sea boarding scenarios can use her: `os-carrier-docks`, `-loads` and `-sails`, today red because no deep ship has a ramp (CE-5112).

## What exists — measured (frame; **you design the details**, UML in `DESIGN_Open_Sea_Navigation.md` §7)

| piece | where | today |
|---|---|---|
| the leg into a berth | `FDP/Toolkits/Fdp.Toolkits/Motion/NavalMotion.cs:235`, `:290`, `:317` (CE-5087, OS-R5) | from the approach point the hull runs the berth's axis slowly, sailing **forward**, and moors within 0.5 m / 2° of the Moor point on the **leg's heading** ⇒ ⛔ the bow always meets the quay |
| backing out | `NavalMotion.cs:368` (OS-R7) | ⭐ astern along the berth's axis, heading kept, until the leg's length is backed. ⇒ **the astern step already exists, outbound.** Reuse it inbound (one implementation per concept) |
| the berth's data | `RouteWaypointKind.Moor` (route tool, the wire) | ⚠ nothing says which end meets the quay. Your call where that lives: on the waypoint (the author picks), or derived from the type's ramp (`OpeningDto` facing 180°). Argue the choice |
| the ramp opens only moored | §7 | unchanged — the Cinderella's stern ramp must open only once she is moored stern-to |

## Scenarios — DONE = they pass

| scenario | expect rows |
|---|---|
| ⭐ **`os-cinderella-berths-astern`** (new; `sparse-sea-mini` harbour) | F the Cinderella `Moored` with her stern within 0.5 m / 2° of the quay berth · F the stern ramp open after mooring · R `never` the hull touching the quay or the ground while backing (realism) · R `never` the ramp open before moored |
| `os-carrier-docks` / `-loads` / `-sails` | re-pointed onto the Cinderella stern-to: the men's boarding rows pass; the vehicle rows pass with CE-5123 |
| `os-carrier-backs-out`, `os-carrier-round-the-shoal` | ⛔ stay green |

⚠ **Depends on zones:** the Cinderella's stern ramp, garage deck and seats are being built on zones now. Merge `zones` once that lands (zones will tell you in a NOTE).

## Fences
- Parallel rule: the new rails with `HROT_PARALLEL_SIM=1` + `HROT_READ_CHECK=1`; `stepped-hash.py --threads 1,4,8` on `os-cinderella-berths-astern`.
- No allocation on the hot path.
- Ids from your block. CE-5132 stays zones' row: tick it with *(cross-lane row edit by ship)*. Fold the as-built into `DESIGN_Open_Sea_Navigation.md` §7 and CE-5112's row.

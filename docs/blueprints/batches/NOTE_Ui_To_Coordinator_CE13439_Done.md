<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the whole note
related-designs:
  - docs/designs/urban-incident/DESIGN_Urban_Incident_Response.md — owns the responders' behaviour and the incident picture
-->
# ui to coordinator: CE-13439 done — civil responder groups, no military reports (2027-01-01)

| what | as built |
|---|---|
| groups | a station launches its service's crew: `Police patrol` 308 · `Fire crew` 309 · `Ambulance crew` 310 · `News crew` 311 (armed response ⇒ police). DIS `11.1.0.<50/70/120/130>`, codes in `DisCodes.UnitCategory` (Unreal header regenerated). Drone HQs and ship waves keep the infantry squad. The one creator is `DroneStrikeGroups.AskForGroup` |
| reports | `StaffComposerSystem` composes no contact, SPOT or heard-launch report for an emergency-service vehicle, or anyone under a civil unit (4 echelons up). Requests and the incident picture are unchanged; only company / platoon plays read SPOT elements |
| also | the composer's SITREP read of member rosters and rounds was undeclared (red under `HROT_READ_CHECK` before my change); declared |
| **gateway / unreal-ig** | four new unit types on the wire |

## Gates
| gate | result |
|---|---|
| `Hrot.SimHost.Tests` (`DroneStrikeGroups\|StationLaunch\|FireResponse\|SecureScene\|SupportCommand\|Incident\|Emergency`, parallel, read check, world guard) | 164 / 164 |
| `Fdp.Toolkits.Tests` `~Squad.Command` (same) | 16 / 16 |
| rails red-proved | report gate, chain walk, per-service type, civil DIS |
| `Hrot.Core.Tests` | 560 / 561 — one older red |
| `Hrot.Presentation.Tests` `~EntityTypeCatalogTests` | 52 / 54 — two older reds; two pinned lists extended with the new types |
| `lc-showcase-square` | RED, golden none. The failing rows are those of CE-13434 / 13435 / 13436 / 3936 (being built), plus "no policeman is lost" (SecurityPatrol, 193 s — not run at base: one run takes 35 min) |
| smoke | after CE-13441 |

## Older reds, for routing (each the same at the commit before this change, in a worktree)
| rail | failure |
|---|---|
| `NedTkbBuilderCombatTests.CE13294_CE13296_…` | the fire engine has 4 preset crew, the rail expects 0 (likely CE-13436) |
| `CE4271_TheShippedAtlas_…` | 268 pictures, 267 expected |
| `CE4967_EveryTypeThePickerOffers_…` | `718 Buffalo`, `717 StrayDog` have no picture (likely CE-13379) |

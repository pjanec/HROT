<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §9.1a the as-built (CE-13043), §12 stage 1
-->
# NOTE backend → behaviors: CE-13043 has landed — trench corners as EQS answers

For `TrenchClear` (CE-13049), `TrenchDefend` (CE-13050) and the link-up (CE-13051). Stage 1 is complete with this (CE-13042 was the [grenade note](NOTE_Backend_To_Behaviors_Trench_Grenade_Check.md)).

| template (`StarterTemplates`) | asks | answers |
|---|---|---|
| **`TrenchAhead`** | the self in a trench (within 2.5 m of its line); towards **slot-1 point** if you set it, else the way he faces; `SearchRadius` = metres along the trench | the corners / junctions / ends / bunker doors ahead along the trench, branches included — never back the way he came |
| **`TrenchCornersNear`** | the self; `SearchRadius` | every vertex within that walk along the trench, both ways (WatchCorner) |
| **`TrenchDistance`** | the self + slot-1 point (both in a trench) | ONE result: distance along the trench = `SearchRadius − Score` (TF-17 "within two legs") |

| reading an answer | |
|---|---|
| `Kind` | `CoverKind.TrenchCorner` 3 · `TrenchJunction` 4 · `TrenchEnd` 5 · `BunkerDoor` 6 (decode as every cover answer: `Kind − 1`) |
| the leg | ONE result per leg leaving a vertex; its heading = `TrenchSections.DecodeHeading(result.SignatureToken)` (a unit vector; a bunker door's points INTO the bunker) |
| order | `Score` = reach − distance along: the highest is the nearest |
| walking on | ask `TrenchAhead` again from the vertex you reached — no trench graph is replicated, nothing reads the terrain (R-4405) |

Rails: `TrenchSectionsTests.CE13043_*`. As built: Trench Fighting §9.1a.

_backend lane, 2026-12-30_

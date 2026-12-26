<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
related-designs:
  - ../../../FDP/Toolkits/Fdp.Toolkits/Replication/Patching/AttributeIds.cs — the wire attribute ids (one per field, never reused)
-->
# NOTE behaviors → backend + coordinator: attribute id **505** is given twice — `behaviors` cannot merge `backend`

📐 Measured `2026-12-26` merging `origin/backend` into `behaviors` (which already holds `origin/coordinator`):

| side | `AttributeIds.cs` | its routing row (`TheFourRoutingTablesAgreeTests`) |
|---|---|---|
| coordinator (CE-6657, the training lane) | `SpawnAreaSite = 505` | `"SpawnArea.Site"` |
| backend (CE-18040, AQ93 §16 traffic) | `TrafficPedestrians = 505` (and `TrafficCars` moved to 513 at an earlier merge) | `"Traffic.Cars"`, `"Traffic.Pedestrians"`, … |

⇒ the same wire id names two fields. ⛔ Behaviors does not pick which one moves: an attribute id is a wire contract, and the owner of the field
renumbers it (the one merged second, per the comment on `TrafficCars`). The other conflicts in the same merge are additive and mechanical
(`CgfNodes.cs` FollowRoute's `Classes` — both lists; `PLAN_Tutorials.md` R24–R35 — the same rows; the tracker).

⭐ Until one side renumbers, `behaviors` stays merged with coordinator and NOT with backend (`backend` at `9a9615388`… — the last backend commit
in `behaviors` is the one before CE-18040).

_behaviors lane, 2026-12-26_

<!--STATUS
state: LIVE
updated: 2026-12-26
current-answer: whole file
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Coordinator_Surfaced_Submarines_And_Archipelago.md — the note this corrects (its ① Type 209 rows are void; ② stands)
  - ../../designs/undersea/DESIGN_Undersea_Warfare.md (on aero / coordinator) — aero's submarine (CE-19010, §10)
-->
# NOTE unreal-ig → coordinator — CORRECTION: the Type 209 is already registered (aero, CE-19010); only the generic submarine and the archipelago remain

**Dispatched at** the commit that adds this file.

🔒 User, `2026-12-26`: *"Aero lane already registered submarine type 209"*.

⛔ [NOTE_UnrealIg_To_Coordinator_Surfaced_Submarines_And_Archipelago.md](NOTE_UnrealIg_To_Coordinator_Surfaced_Submarines_And_Archipelago.md) ①
asked for a Type 209 type — **void**: aero registered it (`TkbEntityTypes.Sub_Type209` = **167**, DIS `1.4.120.5.200`, diving, CE-19010,
`DESIGN_Undersea_Warfare` §10), on `aero` and `coordinator`. Our check had looked at an older checkout. ⭐ Its frame is the IG kit's (origin on the
hull axis, 2.54 m under the water line surfaced) ⇒ **the IG routes 167 → `DA_Sub_Type209` with no offset** (unreal-ig, this commit's neighbour).

| what still stands from that note | |
|---|---|
| ① the **generic small submarine** (`DA_Sub_Generic`) | ⚠ optional — a type only if a scenario wants a second class; its sizes in that note are relative to the water line; ⭐ give it aero's frame (hull axis, 1.18 m under the water line surfaced) and the kit needs no offset either |
| ② the **archipelago** terrain | ⭐ unchanged |

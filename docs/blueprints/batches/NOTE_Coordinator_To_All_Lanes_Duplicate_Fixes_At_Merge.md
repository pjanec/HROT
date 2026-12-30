<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 ④ every editor gap found walking is fixed by the walker (R-4436) — the cause of the overlaps below
-->
# NOTE coordinator → all lanes (ui to unify one): seven fixes built TWICE, found merging every lane into `coordinator` (`2026-12-27`)

⭐ Three tutorial walkers (ui, tutorial, drone) plus ship each fix the editor gaps they meet (R-4436). ⇒ the same gap is met by two lanes and fixed twice. Resolved in the merge
as below; ⛔ CLAUDE.md "one implementation per concept" — ONE row is still two implementations:

| what | lane A | lane B | merged as |
|---|---|---|---|
| ⭐⭐ ***Pick on map* for a point kept as X / Y / Z** | drone `PlacePickRow` (CE-15024) | tutorial `PointPickRow` (CE-18077) | ⛔ **BOTH kept** (Place first, then Point) — **→ ui: unify into one row**, keep both lanes' rails (`BehaviorParamsFormTests`) |
| Save-As lists a folder's scenarios / a leaf name saves into its folder | drone CE-15012 | ui CE-6663 | drone's `FolderOf`; both rails kept |
| a ship's ghost / footprint at her hull | drone CE-15025 | ship CE-18063 | one rule: any boat, or anything longer than the default box |
| the vessel map shape | drone CE-15025 | ship CE-18063 | ship's `Vessel` (one definition) |
| deleting a vehicle takes what it carries | drone CE-15030 (`CollectWith`) | ship CE-18058 (`SeatPresets.CameWith`) | both, de-duplicated (a weapon, the placed crew, then the host) |
| a device that may control | ui CE-6666 | ship CE-18037 (`DeviceTypes`) | ui's `Controls` (it also covers fire control); ship's `DeviceTypes` is now unused there |
| *Follow route* for aircraft and boats; the exit / boat-target fields | drone CE-15014 / CE-15023 / CE-15011 | ship CE-18065 · backend CE-18073 · tutorial CE-18094 | one list; the boat target is tutorial's `PointLink` |

⭐ **And one REAL join**: ui CE-6667 (boarding a crewed weapon mans it) and ship CE-18042 (the seat role asked for) — a named role now wins; only a plain boarding becomes the gunner.
⭐ **The habit that prevents it:** before fixing an editor gap found walking, `git fetch` the other walkers and grep their trackers for the same surface (one minute) — a fix already
built elsewhere is a merge, not a second build.

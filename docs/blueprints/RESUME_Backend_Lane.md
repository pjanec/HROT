<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: §1 START HERE, then §2 the queue
stale-below: nothing — ⛔ the PREVIOUS resume doc (updated 2026-11-11, 671 lines: terrain authoring 1+2, scenario presets, checkpoint / dry-run restore, the struct editor, replay review — all finished programmes) was replaced on 2026-12-23; read it in git: `git show ee9602faac~1:docs/blueprints/RESUME_Backend_Lane.md`
related-designs:
  - ../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md — the NEXT work (revision 3; S-0 first)
  - ../designs/motion-models/DESIGN_Motion_Domains.md — §5l amphibians (CE-3815), designed, not broken into items
  - batches/STATUS_Backend_Queue.md — the running queue log (dated sections, newest last)
  - batches/DECISIONS_Backend.md — every decision asked of the user, with the answer
-->
# RESUME — the backend lane (handed to a new session `2026-12-23`)

🔒 User, `2026-12-23`: *"I would like to start this on a different session. Please write a resumption document for a backend line in another session.
Pause any hourly wake up here."*

## 1. START HERE

| | |
|---|---|
| branch | **`backend`** (the stable lane branch — never the session's random branch). HEAD at hand-over: `5c2b03773e` |
| first | `RELEARN` per CLAUDE.md (RULINGS.md, `design-digest.py`, `rulings-check.py`), then `git fetch` the lanes (`coordinator behaviors ui unreal-ig aero ship terrain drone`) and read any new `NOTE_* / HANDOFF_* / STEER_*` addressed to backend |
| the hourly self-wake-up | ⏸ the old session's (`trig_01Tiv57vi46ehyxagfrY9one`, bound to that session) is DISABLED, not deleted. If this session wants one, create its OWN (PROTOCOL_Autonomous_Lanes §1a) — never re-enable the old one here |
| the user's standing instructions | continue the queue autonomously · *"do not stop, if you need decision, just record it and skip that task"* (record in `DECISIONS_Backend.md`, newest on top, with a lean) · check every row is not already done by another lane before building · R-3130 realism first · ids from backend's block **CE-3000…3999 — last used CE-3836** |
| the next task — the user asked for it | ⭐ **S-0 of [DESIGN_Swimmers_On_The_Navmesh](../designs/naval/DESIGN_Swimmers_On_The_Navmesh.md)**: the Detour tile-cache spike (§5 S-0). Measurement only, no production change; it decides how S-3 (ship carving) is built |

## 2. The queue

| # | item | state | note |
|---|---|---|---|
| 1 | **Swimmer design S-0** — tile-cache spike | ✅ DONE `2026-12-23` (CE-3822): copy-on-write at the mesh level; the tile cache rejected (design §4 ①) | `DotRecast.Detour.TileCache` is NOT referenced today (DotRecast 2026.1.3). Measure both it (behind an R-218 snapshot wrapper) and copy-on-write into a new `DtNavMesh` incl. the whole-mesh assembly; write the verdict into §4 |
| 2 | Swimmer S-1 (water + `MaySwim` + the entry pass, together), S-2 (shore links), S-6 (retire the splice) | ✅ DONE `2026-12-24` (CE-3824, CE-3826, CE-3831) | ⚠ S-1 and S-4's entry rule ship TOGETHER (review 2, N5) |
| 3 | Swimmer S-3 ✅ (CE-3829), CE-3823 ✅, CE-3828 ✅, CE-3830 ✅; **S-5 (open sea) READY, waits on terrain's B1 `WaterRoute`** (Swimmers §8.2 ⑩) | see STATUS_Backend_Queue `2026-12-24` | |
| 4 | CE-3817 — air-defence vehicles' body-part profile | ✅ DONE `2026-12-24` | the CE-3788 drawn-vs-hit shape; a profile from the drawn kits + the parity rail |
| 5 | CE-3734 — on a split cluster the trench crossing is not seen low (intermittent) | OPEN | long cluster investigation; CE-3725's split-cluster proof is folded into it |
| 6 | CE-3815 — amphibians plan on one mesh (Motion_Domains §5l) | DESIGNED | the user will break it into tracked items later; needs MD-F's motion model; shares the swimmer's water source (R1) |
| 7 | zones' handoff (`NOTE_Terrain_To_Backend_D3_Fords_Capability.md`): Z-1 men wade the outer Ford links · Z-2 the sparse-land-mini acceptance (truck 0.8 m crosses with the bridge blown, a man wades, a 0.5 m vehicle does not) · Z-3 S-5 on zones' WaterRoute + the one OpenWaterSteer for swimmers and open-sea ships | ⭐ QUEUED after the amphibians (`2026-12-25`) | see STATUS_Backend_Queue |

## 3. What this lane did `2026-12-22 … 23` (for context, all pushed)

Moving buildings and boats: CE-3785 / 3792 (LCM paths aboard, the side step), CE-3622 (`mb-c130-board`), CE-3793 (never under a frame), CE-3623 (5th carrier
refused), CE-3624 (`small-ship-decks`, `nv-ship-decks`), CE-3796 (frame doors), CE-3738 (stand on a full craft's deck), CE-3801 (climb onto a ramp from deep
water), CE-3812/3813/3814 (a man aboard stays aboard; `OrderedOffDeck` on the wire), CE-3627 (cover aboard), CE-3810 (the user's "Crawl to it."), CE-3811
(the C-130's para doors). Damage: CE-3789, CE-3752 (`nv-cb90-magazine`), CE-3755 (RPGs burst on hulls), CE-3798 (the HEAT jet), CE-3802 (one warhead one
burst), CE-3768 (smoke in a cabin). Catalog: CE-12042 (the C-130 new model), CE-12043 (ram-air paratroopers), CE-3816 (ten new vehicle types, hull-sized
boxes), CE-3818 (the aircraft carrier, `nv-carrier-deck`). Health: CE-16015 / CE-3803 (world-boundary leaks, state classification 60 → 16), CE-3732,
CE-3799, CE-16020, CE-6589, CE-6598.

## 4. Filed for other lanes (watch for their answers)

CE-3794 (behaviors / ship: a move onto a vehicle asks its ramp down) · CE-3795 (ship: CE-16002 rail) · CE-3797 (behaviors: `agg-squad-holds-house`) ·
CE-3804…3808 (unclassified state fields, per lane) · CE-3809 (terrain: train cars' fixed 1/60 s velocity) · **CE-3819 (aero: a parked aircraft does not
ride the carrier's deck — the user's own ask)** · CE-3820 (terrain: the ship layer can ground the carrier) · CE-3821 (ui: the carrier's kit) · ui / behaviors:
`tut-9-underground` F1 (the squad starts on the surface beside the trench, CE-13040).

## 5. Working habits that this lane learned the hard way (read before delegating)

| | |
|---|---|
| ⭐ the Sonnet worker commits its CODE (rails green) BEFORE any long scenario run; results follow in a second commit | a stop hook forces a clean, pushed tree at the end of every lead turn — twice unverified WIP landed on `backend` |
| ⛔ never commit a worker's probe (a scratch test, a stripped scenario `checks.json`) | park it in the scratchpad or `.git/info/exclude`; a probe in another lane's scenario must be restored from git |
| measure what WE WANT IT TO DO, not what today's code does (user, `2026-12-23`) | a design value is set from realism, not surveyed from current scenarios |
| an independent review before calling a design READY | two reviews of the swimmer design found 4 + 3 blockers the author missed; give the reviewer the code, not the author's conclusions |
| ⚠ the codebase-memory graph does not index `Terrain/Swim.cs` or `Motion/NavalMotion.cs` | grep those; say so in any absence claim |
| `scenario-regression.sh` with `NO_BUILD=1` runs the host as last built; scenario runs delete `assets/terrain/*/preview.jpg` (`git checkout -- assets/terrain`) | |

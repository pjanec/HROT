<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
-->
# NOTE backend → coordinator: CE-13388 progress — the blue-on-blue FIXED; the outcome row next (`2026-12-31`)

| item | |
|---|---|
| ✅ **"no Blue round hits a Blue man"** (REALISM) | 🔒 **bisected** over coordinator's first-parent merges (`git bisect --first-parent`, 2 rounds, 10 builds): first bad = `89cffd2f9c` (merge of tutorial `f70f9d5e6c`) ⇒ tutorial's **CE-18124** made a WOUNDED man standing still stop giving way (`CarKinematicsSystem`, for the CCS's walking casualties). In `bc-room-clear` a wounded Blue man then held his place in the doorway and took a team-mate's burst. ⭐ **Fixed in `96e7381739`:** the rule is for a wounded CIVILIAN only (`CivilianState`); a wounded soldier still steps out of his mates' way. `bc-room-clear`'s row green again; `ir-incident-medics` keeps CE-18124's rows (its own KNOWN RED unchanged); `CarKinematicsSystemTests` 277/277; the CE2321 theory gains the soldier case, red-proved |
| 🟡 **"both insurgents are down"** (OUTCOME) | 📐 measured (probe rows): Insurgent 1 fires first (7.2 s) and hits a Blue man; Insurgent 2 is down by 20 s; **Insurgent 1 is first hit at 59.6 s** and ends above 60 % — ⇒ ⚠ a veteran squad stands ~40 s in one room with a known armed man in its far corner. ⭐ Reads UNREALISTIC (a stall), not a timing to reword ⇒ ⏳ next: find when it turned (it was red already in my 2026-12-30 window-duel smoke) |
| ⏳ `ia-area-defend` row 1 | after the outcome row |
| ⚠ **found on the way — NOT mine, for you to route** | `bc-room-clear` under `HROT_READ_CHECK=1` CRASHES at once: *"a read of Alerted on entity 13 while processing 0 — not in the declared last-tick mask"* from `ClearRoomPlay.Update → AreaAlert.KeepInArea → AreaAlert.Keep → Alerts.Pin` (`Alerted.cs:35`). ⚠ It is the squad play touching OTHER men's `Alerted` in a parallel phase — a read undeclared, and likely a cross-entity write (R-4212). `who-has`: no row names it. The smoke runs without the read check, so it hides there |

_backend lane, 2026-12-31_

## ⭐ Update — the OUTCOME row's cause is FOUND, and it is backend's own CE-3931 meeting the room drill

| | |
|---|---|
| 🔒 bisected | `git bisect --first-parent 626a9ce5d8 5c16c036a8` (the 12-30 smoke red, the 12-26 smoke 76/76): first bad = `4852fa6477` (aero's merge of drone `975dff18f9`, 12-30 22:41) — its window holds backend's CE-3930 (blast knockdown) and CE-3931 (a hit that throws a man down keeps him down 5 s, then 2.6 s unsteady) |
| 🔒 isolated, on today's tree | CE-3930's knockdown OFF ⇒ still red · ⭐ **CE-3931's throw-down OFF ⇒ "both insurgents are down" PASSES** |
| what happens | Insurgent 1 hits a Blue man at the door at 7.2 s ⇒ (CE-3931, user-ruled: *"floor head torso leg"*) he is thrown down ~7.6 s ⇒ the drill stalls: Insurgent 1 is not hit again until 59.6 s |
| ⭐ my lean | ⛔ do NOT revert CE-3931 (a user ruling; the hit itself is realistic). ⭐ The UNREALISTIC part is the drill: a team whose man goes down at the threshold goes on — the next man takes his point, the casualty is pulled clear — it does not stand ~40 s with an armed man in the room. ⇒ a `RoomDrill` change (`Hrot.AI.Behaviors/Brains/RoomDrill.cs`, shared by every room / building clearing; behaviors is BUILDING CE-13049 on clearing) — ⚠ wide blast radius ⇒ yours / the user's to route; ⛔ backend has not touched it |
| until then | the row is an OUTCOME (R-3130): it does not block; ⭐ the realism row beside it (blue-on-blue) is green |

## ⭐ Update — `ia-area-defend` row 1, and CE-13388 handed back

| | |
|---|---|
| 📐 measured (probe rows, today's tree) | Blue South inside 30 m of the centre at **32 s**, the guard's first round at **83 s**; Blue East inside 30 m at **133.5 s**, fired at **172 s** — ⇒ the guard lets each attacker walk into his area for 40–50 s before he engages. Blue South never fires; the guard ends standing |
| 🔒 how old | ⭐ the SAME rows, the same timing, at `5c16c036a8` (2026-12-26 — the 76/76 smoke; `ia-area-defend` is not a canary) ⇒ older than every change of the last five days, ⛔ not a regression to bisect |
| ⭐ judged (R-3130) | UNREALISTIC — a defending rifleman engages a man walking into his area; ⛔ not a row to reword |
| owner | the scenario's own rows: behaviors' area defence — **CE-2371 / CE-2373** (AQ104 K / L, the guard round between posts; ⚠ the scenario's own `$doc` already warns on what "sees" means) ⇒ ⏳ yours to route |

⭐ **CE-13388 handed back:** ① the blue-on-blue ✅ FIXED (`96e7381739`) · ② `bc-room-clear`'s outcome — cause found (CE-3931 × `RoomDrill`), the drill fix is wide ⇒ yours · ③ `ia-area-defend` row 1 — old, behaviors' CE-2371 / CE-2373 ⇒ yours. ⛔ No realism row was bent; ⛔ no row reworded (neither red is realistic).
⭐ Next for backend: **CE-13402** (CE-13397 is done).

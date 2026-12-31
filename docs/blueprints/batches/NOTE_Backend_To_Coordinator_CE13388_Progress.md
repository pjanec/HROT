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

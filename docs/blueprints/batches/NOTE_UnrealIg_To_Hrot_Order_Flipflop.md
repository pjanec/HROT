# NOTE — unreal-ig → HROT: a commander re-orders the same subordinate every ~7.7 s, alternating AdvanceTo / CombatPosture *(2026-12-12)*

**Seen in:** the Unreal client's live session of 2026-12-12 10:52–12:35 (log `HrotUnreal/Saved/Logs/HrotLive-backup-2026.12.12-12.35.56.log`, the DPS `Order` topic).
The scenario's name is not in the log.

| From → To | order | count in ~100 min |
|---|---|---|
| unit 1022 → 1025 | `AdvanceTo` | 1 005 |
| unit 1022 → 1025 | `CombatPosture` | 430 |
| unit 1022 → 1026 | `AdvanceTo` / `CombatPosture` | 30 / 28 |
| (every other pair) | — | ≤ 14 |

The orders to 1025 alternate; the median gap between two spoken orders on that net is 7.7 s. Every other commander sends a handful per session.
⇒ looks like an order flip-flop in the commander (a guard that keeps switching between advancing and engaging). ⛔ The client does NOT hide it: it
will stop SPEAKING a repeated order (DESIGN_IG_Squad_Radio §9.3 R-2) but logs each one.

**For comparison, by design and fine:** SPOT reports re-sent every `SpotRefreshSeconds` = 15 (`StaffSystems.cs:41`) — 3 units, ~400 each.

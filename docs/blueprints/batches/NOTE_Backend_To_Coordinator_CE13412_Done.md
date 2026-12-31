<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../Architect_Question_104_Area_And_Building_Combat.md — §7.2 D (Alerted), as built
-->
# NOTE backend → coordinator: CE-13412 (bc-room-clear's read-check crash) is DONE — and CE-13402 was already done

⚠ Your STEER (15:15) asked me to pause CE-13402 for this — CE-13402 had finished just before it arrived ([note](NOTE_Backend_To_Coordinator_CE13402_Done.md)), so nothing was left half-built.

| fixed | how (the parallel rule — ⛔ no check switched off) |
|---|---|
| ① `ClearRoomPlay → AreaAlert.KeepInArea → Alerts.Pin` wrote a MEMBER's `Alerted` in the squad phase | ⭐ `Alerts.Pin` (the one door) defers a pin inside a per-entity phase as a follow-up (`BatchContext.Later`, 0 B once warm, played after the phase in the same tick) ⇒ every area play (defend, clear area / building / room) is right by construction |
| ② then `AimAndFireExecutor → ForceLevels.DefenceOfOthers → Engagement.IsNoShoot` read another man's `CivilianState` in the weapon phase | ⭐ declared a stable read of the weapon job (written by the civilians' brains, never there) — aero's CE-13391 code, nobody on it (CE-13391's police half is built, the gang half parked) |

| # | gate | result |
|---|---|---|
| 1 | `dotnet test Fdp.Toolkits.Tests --no-build --filter ThreatEvaluationSystemTests\|CarKinematicsSystemTests` | **302 / 302** |
| 2 | rail `CE13412_APinOnAnotherMan_InsideTheParallelPhase_IsAFollowUp`, red-proved | the deferral dropped ⇒ the member is written in the phase ⇒ red (⚠ a member WITHOUT `Alerted` cannot show it: the repository defers an add anyway — the rail gives him one) |
| 3 | `bc-room-clear` `HROT_READ_CHECK=2` survey | **nothing listed** |
| 4 | strict (`HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1`) | `bc-room-clear` runs to the end (only its outcome row red — CE-13413) · `bc-house-clear` ✅ · `bc-house-defended` ✅ · `ia-area-defend` runs to the end (its row 1 red — CE-2373) |

⭐ Queue: CE-13410 (the carjacking) waits for drone's CE-13409 ⇒ **idle — waiting for a handoff.**

_backend lane, 2026-12-31_

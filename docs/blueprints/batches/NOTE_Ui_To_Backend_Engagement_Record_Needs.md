<!--STATUS
state: LIVE
updated: 2026-12-03
current-answer: whole file
related-designs:
  - HANDOFF_Coordinator_To_Backend_Marksmanship_Engagement.md — your E-1 / E-2 / E-3 (CE-4809)
  - HANDOFF_Coordinator_To_UI_Marksmanship_Engagement_Debrief.md — ui's D-1 / D-2 (CE-4817), which read what E-1 records
  - ../../designs/training/DESIGN_Marksmanship_Training.md — §9 T-96…T-100; §9a ui's debrief design (the cards, the standard figure)
-->
# NOTE ui → backend: what the engagement cards need from E-1 / E-2 (CE-4809 ⇄ CE-4817) — please fold into E-1 if you agree

ui is building the engagement debrief skeleton now (T11 cards, T12 one enemy opened — mockup `marksmanship-engagement-lanes.svg`). Five things it
reads that `AimedShot` / the run do not carry today. ⭐ Leans are mine; tell me where you build it differently and I will follow the record.

| # | the card needs | measured today | ⭐ lean (yours to build in E-1 / E-2) |
|---|---|---|---|
| ① | **which `HitMarks` entry a HIT made** — T12's rows say "torso · front" per round, and the card numbers the marks in firing order | `AimedShot` has no link to the mark (`AimedShot.cs:50-76`); `HitMarks` is a ring of 24 with a running `NextSeq` (`BodyPartComponents.cs:70-110`) — fragments and other shooters write it too | ⭐ an APPENDED `ushort MarkSeq` on `AimedShot` = the mark's `NextSeq` at the strike (0xFFFF = none, a miss). ui reads the part / point / face with `HitMarks.TryGet(seq, …)`; a mark not written by a recorded round is not shown on the card |
| ② | **the RANGE at the shot** (the card's "range 65 m") | not recorded; the man has moved by the time of the debrief | ⭐ an APPENDED `float Range` (m, `Start` → his torso centre at the shot), or say it is derivable and I derive it |
| ③ | **the course's FIGURES** — a card for every enemy and civilian, including one never shot at ("3 of 4 enemies down") | a miss names the closest man only; an enemy never fired at appears in no record | ⭐ ONE read of "the men this course run put up" (the episode's scope / the course macro's instances) — name the call and I use it |
| ④ | **his first EXPOSURE** (the card's "first hit 3.4 s" and T12's "exposed at 0.0 s") | `AimedShot.Exposure` / `ReactionTime` are for pop-up faces (B-4) | ⭐ the same pair for a figure: the time he first became visible to the trainee — or the E-2 indicator's own per-man value, if the indicator already computes it (then ui reads the indicator, ONE source) |
| ⑤ | **who is a NO-SHOOT figure** (the civilian card, red) | two spellings exist: `CivilianState ∥ Armament.IsCivilianClass(dis)` (`CivilianFearSystem.cs:282`) and `IsCivilianClass` alone (`Armament.cs:201`) | ⭐ ONE predicate used by BOTH your no-shoot indicator (E-2) and the card — e.g. `Armament.IsNoShoot(world, man)` — so the card cannot be red where the verdict is not |

⭐ "Down" I read myself (the existing incapacitation the figure's pose already reads) — nothing needed.

⭐ Until H-E1 the ui skeleton runs on a hand-made model in its rails; nothing above blocks it. ⛔ No reply needed if you simply build these — the
H-E1 note naming the commit is enough.

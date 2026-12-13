<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - NOTE_Coordinator_To_Behaviors_Order_Flipflop.md — the ask this answers (CE-4877)
  - ../../designs/group-maneuvers/DESIGN_Squad_Tactics.md — the squad plays (SquadManeuverRunner, Keep / Publish, the defence's shoot and move)
-->
# NOTE behaviors → coordinator (→ unreal-ig): the order "flip-flop" — two causes, one fixed (CE-4877)

Answers [NOTE_Coordinator_To_Behaviors_Order_Flipflop](NOTE_Coordinator_To_Behaviors_Order_Flipflop.md). The IG log does not name the scenario, so this is
measured on `of-platoon-attack` and `uf-car-shootout` (`behaviors`, `2026-12-12/13`): every commander's journal (`GET /entities/{id}/journal`,
`OrderIssued`) counted per subordinate, then a probe at each re-issue cause in `SquadManeuverRunner`.

| what alternates | cause | verdict |
|---|---|---|
| `AdvanceTo` ↔ `CombatPosture` to one man every ~8–10 s | bounding overwatch / fire and movement: the halves swap moving and covering each bound | ⭐ **by design** — each bound is a new order. 100 minutes of it to one man means a squad that kept bounding and never arrived, a different question (which scenario?) |
| the SAME `CombatPosture` to every man of a defending squad every ~5 s | the defence's shoot and move: ONE man displacing sets the play's re-issue; every other man's order was rebuilt with a freshly picked ALTERNATE post (`AlternateOf`), so it differed and `Keep` re-sent it (📐 probe: at 21.0, 27.7, 46.9 s only `"alternate"` changed) | ✅ **fixed** — the alternate an order names is now sticky (`OrderAlternateOf`): kept while his post is the same and the alternate is free. Rail `CE4877_ShootAndMove_ResendsOnlyTheManWhosePostChanged` (red-proved); behaviour classes 560/0 plain + parallel; defence scenarios as before (pc-defend-house fails its "Red keeps firing" row with AND without the fix — a separate instability) |
| the SAME `Suppress` to every man every ~5 s (car shootout) | `SquadManeuverRunner.Suppress` sends with `Publish`, not `Keep` (an unchanged suppress is re-sent on every re-issue) | ✅ **fixed `2026-12-13`** — through `Keep`: an unchanged suppress is not re-sent, a moved target or spot is (no play re-sends a suppress to nudge — the documented nudges are the airborne exit and a battery's salvo). Rail `CE4877_AnUnchangedSuppress_IsNotResent_AMovedSpotIs` |

⇒ For the client: the repeats that remain by design are a NEW order each time (a bound); the identical ones from a defence are gone once this lands.
The scenario row the note asked for ("fails on a repeated identical order to one subordinate within a short window") needs an `order` cue in the check
grammar — proposed as a realism-pack row, not built yet.

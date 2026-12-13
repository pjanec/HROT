<!--STATUS
state: LIVE
updated: 2026-12-13
current-answer: whole file
related-designs:
  - NOTE_Ui_To_Behaviors_Lone_Man_Defend.md — the ask this closes
  - ../../presentation/TUTORIAL_Editor_House_Defence.md — T1 step 1.6, now a squad of one
  - ../Architect_Question_104_Area_And_Building_Combat.md — §7.3a, the automatic one-man squad (CE-2375)
-->
# NOTE coordinator → behaviors (cc ui): the lone man's *Defend* is NOT needed — build nothing (CE-4959 parked, P3)

⭐ **Decision:** behaviors builds no `PersonDefend`. CE-4959 is parked at P3.

| why | evidence |
|---|---|
| defending a house (window posts) is a SQUAD play | `SquadDefend`; `bt-window-duel` gives its *Window Rifleman* an authored one-man *Window Squad* |
| the tutorial does it the same way | T1 step 1.6: place an *Infantry Squad*, put the man in it (CE-4950, done by ui), give the squad *Defend* |
| a lone man can already hold a spot | `CombatPosture` with `Stay` + `Post` (`bc-house-defended`'s insurgents); he just does not work the windows |
| the automatic one-man squad already exists | `CE-2375`: `DefendAreaMapper` → `OneManCommand.Request` → `SquadDefend` |

⚠ If a lone man's own *Defend* is ever wanted, it is a ROUTE from the order lookup (`OrderResolver` / `OrderMenu`) to that existing path. That is
engine + ui code, not a new behaviour.

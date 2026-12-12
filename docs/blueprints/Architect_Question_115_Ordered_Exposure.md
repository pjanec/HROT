<!--STATUS
state: LIVE
updated: 2026-12-12
current-answer: §0 (RULED — A–E approved as recommended; built, CE-2494) · §3 the answers
stale-below: none
known-rot: none
known-conflict: none
related-designs:
  - docs/blueprints/Architect_Question_89_Suppress_And_Close.md — OWNS CombatTemperament { RiskAcceptance, Obedience }, TemperamentOf.Willing and CombatPosture's `assault` flag (D); this question only asks whether that flag also lifts CE-2494's "must go down"
  - docs/DESIGN_Temperament_And_Stress.md — OWNS Nerve, Resolve, stress and the trained standard; the character-side exception (a brave or reckless man) is its RiskAcceptance
  - docs/designs/group-maneuvers/DESIGN_Open_Field_Suite.md — OWNS rulings R-2147 ③ / R-2148 ④ (a rush ends down, a man in the open suppresses prone, a squad in contact lies down) that CE-2494 builds
-->

# Architect Question 115 — when may an ORDER put a man in the open? *(behaviors, `2026-12-11`)*

## 0. ⭐ RULED — R-2154 *(user `2026-12-12`: "approved")*

All five recommended answers of §3 stand. ⭐ Built the same day (CE-2494): `PostureNodes.MustGoDown(world, self, assault)` — the task's
`assault` flag (`CombatPosture` → `SuppressParams.Assault`), counted only as an ORDER (`OrderedAssault`), lets a man whose `Obedience` ≥ 0.6
fire from the stance that reaches (D-15) in the open; ⛔ never a wounded man (the shared `Injury.StateOf` ≠ Ok); ⛔ never while holding (the
posture's Hold, `HoldWatch`, passes no assault). Rail: `TacticsTreesTests.CE2494_InTheOpen_TheOrdinarySoldierSuppressesProne_ABraveOneMayCrouch`.

🔒 User, `2026-12-11`: *"how do we know when the assault should be deliberately trading safety for better line of fire? that makes sense in
some cases but it would need to be a very specific exception as i would like to treat people as precious resource. It could be also a
desperate/brave/foolish behavior in some situation."* — then: *"go ahead with both"* (build CE-2494 with the temperament gate; write this up).

## 1. INVENTORY *(codebase-memory CLI `search_graph` name_pattern `.*(Urgency|Risk|Temperament|Aggression|Boldness|Desperat).*` label Class — 9;
grep `AcceptExposure|AcceptRisk|RiskOrder` — none; grep `TemperamentOf.Willing` — 2 callers; coverage could not be checked — CLI only)*

| what | exists | where |
|---|---|---|
| a man's own bravery / obedience | ✅ `CombatTemperament { RiskAcceptance, Obedience, Nerve, Resolve }` | `Behavior/Components/CombatTemperament.cs` |
| "willing to be exposed" | ✅ `TemperamentOf.Willing(view, unit, orderedAssault)` — Obedience when ordered, else RiskAcceptance, ≥ 0.6 | same file |
| an ORDER that is an assault | ✅ `CombatPosture`'s `assault` flag → `WillingToCloseParams.Assault`; `PostureNodes.OrderedAssault` (not from his own SOP / a reaction) | AQ89 D; `PostureNodes.cs` |
| ⭐ the rule it would lift | ✅ `PostureNodes.MustGoDown` (CE-2494, built `2026-12-11`) — threatened, outdoors, no cover at hand, not willing **on his own bravery** | `PostureNodes.cs` |
| an order-level "accept exposure" | ⛔ searched, none | — |

```mermaid
classDiagram
  class TemperamentOf {
    <<existing>>
    +Willing(view, unit, orderedAssault) bool
  }
  class PostureNodes {
    <<existing>>
    +MustGoDown(world, self) bool
    +SuppressStance(world, self, threat) StanceId
    +Hold(self, world) NodeStatus
    ~OrderedAssault(world, self, assault) bool
  }
  class CombatPostureParams {
    <<existing>>
    +assault : bool
  }
  PostureNodes ..> TemperamentOf : Willing(orderedAssault false) today
  PostureNodes ..> CombatPostureParams : B would read assault here
```
*What the picture shows: the order flag and the willingness rule both exist; `MustGoDown` reads willingness with `orderedAssault` fixed to
false — the one edge this question is about.*

## 2. The default (built, CE-2494)

A man is DOWN when threatened, outdoors and without cover at hand — at the end of a rush, while suppressing, while holding — unless he is
willing **by his own character** (`RiskAcceptance` ≥ 0.6: brave or reckless). The ordinary soldier (0.5) goes down. Doctrine: *"I'm up, he
sees me, I'm down."*

## 3. Questions — with recommended answers *(✅ all approved, R-2154)*

| | question | ⭐ recommended | why · blast radius |
|---|---|---|---|
| **A** | Where may the permission come from? | **Only an order from above** — the AQ89 `assault` flag on the task, counted only when a superior / operator / scenario assigned it (`OrderedAssault`), never his own SOP or a reaction | the exposure is then always someone's decision, traceable in the journal; ⛔ no situational guess. Blast radius: none until an order carries the flag |
| **B** | Does the same `assault` flag lift "must go down", or a new flag? | **The same flag** — `MustGoDown` reads `Willing(orderedAssault: OrderedAssault(...))` | one meaning of "assault" (ruling 9: one implementation per concept); an assault that may close to throw is an assault that may stand to fire. ⚠ Would change: any scenario already ordering `assault: true` gets men up in the open — measure those scenarios first |
| **C** | Who obeys? | **His `Obedience` ≥ 0.6** (the existing threshold) — a trained soldier (0.8) does; a reluctant conscript may not | reuses AQ89 E; no new number |
| **D** | What exactly does it permit? | **Firing from the stance that reaches (D-15) and ending a rush where it ends** — ⛔ never skipping cover that is at hand, never a man who is hit (a wounded man still holds prone, CE-3090) | the smallest exposure that buys the line of fire; the rest of the protection stays |
| **E** | Bounded how? | **For as long as the ordered task runs**; the commander ends it by a new order | a phase inside a task (e.g. "the last 50 m") needs a phase model the orders do not carry today — ⏳ later if a scenario needs it |

⭐ What would change these leans: a measured scenario where an ordered assault with men down cannot win at all (then D would widen), or a
user ruling that exposure must be per phase (then E).

## 4. Design docs checked

- AQ89 (Suppress and Close) — **applies**: it owns the flag and the willingness rule; this only widens one reader.
- Temperament and Stress — **applies**: the character side (brave / reckless / panicked) is already its `RiskAcceptance` and break; nothing new.
- Open Field Suite §9.1 — **applies**: R-2147 / R-2148 are the default this exception lifts.

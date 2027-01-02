<!--STATUS
state: LIVE
build-state: BUILDING — pack + cues built (§6 1–2); the pilot and the sweep next
updated: 2027-01-02 (§4a the WALKING pack W1–W4 — terrain, CE-13468) · 2026-12-12 (first version — behaviors; R-2157)
current-answer: §1 decision · §3 the pack · §4 the new cues · §4a the walking pack · §5 diagrams · §6 build order and pilot
stale-below: nothing
known-rot: none
known-conflict: none
related-designs:
  - DESIGN_Urban_Fight_Suite.md — OWNS the realism rubric (never / timeline / outcome / review, §1); this pack makes its layer-1 "never" rows COMMON to every combat scenario instead of copied per scenario
  - DESIGN_Open_Field_Suite.md — the open-ground twin; its L1 rows move into the pack
  - ../../DESIGN_Scenario_Regression.md — OWNS the check grammar and its one parser (ScenarioChecks.Parse); this pack adds the `realism` key and three cues there (§3 grammar rows point here)
  - ../motion-models/DESIGN_Motion_Domains.md — §5o OWNS the civilian gait the walking pack (§4a) judges (CE-13468)
  - DESIGN_Squad_Tactics.md — §7.6.1 the rush / hold-on-arrival behaviour (CE-2537, CE-2538) the new cues judge
-->

# DESIGN — the combat realism pack: one set of "no soldier does that" checks for every combat scenario

🔒 **User, `2026-12-12`:** *"shouldnt we, instead of endless hunting the goldens, analyze each scenario using these combat behaviors and check if they dont show the
undesired behaviors?"* — then *"yes"* to the plan below ([R-2157](../../blueprints/RULINGS.md)).

## 1. Decision

| | |
|---|---|
| ⭐ **a shared pack of realism rows, switched on per scenario by one key** (`"realism": "combat"`), merged by the ONE checks parser — so editor, cluster and live tiers judge it alike by construction | the hand-copied L1 rows of 9 scenarios move into it |
| ⭐ **two new cues (three checks)** for what the user saw in `uf-car-shootout` and the grammar cannot say: stance flicker · heading flicker · a slow move while exposed | §4 |
| ⭐ **goldens are not hunted during a behaviour batch** — only feature scenarios carry one (Scenario Regression §5), re-captured ONCE when the batch ends | 📐 108 of 131 `checks.json` already say `golden: false` |
| ⭐ **then every combat scenario is reviewed with the pack on**; each red is a fix or a tracker row, and a flaw seen by eye that the pack cannot say becomes a new pack row | the rubric's L4 → L1 loop (Urban Fight Suite §1) |

Rejected: **hunting goldens** — they say *something changed*, never *it is wrong*, and every behaviour change moves them all · **review by eye only** — nothing
stays as regression (R-4277) · **rows copied into each scenario** — 9 copies today, drifting (ruling 9: one implementation per concept) · **a pack FILE read
from disk** — the cluster tier reads checks from the source tree, a test host may not have it; an embedded resource is on every host by construction.

## 2. INVENTORY *(2026-12-12)*

| query | result |
|---|---|
| `search_graph name_pattern .*(Verif\|Cue\|Expect\|Rubric).* label Class` | 33: `ScenarioChecks` (+ `CheckCue`, `Expectation`), `ScenarioVerification` (`ConditionBook`), `EditorVerifyWorld`, `ClusterVerifyWorld`, `LiveVerifyDriver`, `CommandLineVerify`, `FreshVerifyJobs`, the cue helpers (`EpisodeCue`, `FaceCue`, `GizmoCue`, `RuleCue`, `TrainingCue`); ⛔ no pack / rubric class |
| grep `ScenarioChecks.Parse(` (production) | ONE parser — every tier passes through it |
| grep `"L1 ` in `scenarios/**/checks.json` | 9 scenarios (5 open-field, 3 urban-fight, `platoon-attack`) |
| per-unit cues in `ConditionBook` | `still`, `exposed`, `cover`, `heading`, `perceives` — the pattern the new cues follow (`UnitsNamed` · `InTheFight` · `Lasted(c, id, …)` · `Quantified`) |
| side selector | `SideRef` — `who: "side:Friend"` / `"side:Hostile"` (CE-2524): a pack row needs no scenario's names |
| measured artefact | `StanceStatus.CurrentStance` reads Standing / Transitioning in the headless editor (CE-2537 recordings) ⇒ stance flicker reads the brain's **`StanceIntent.TargetStance`**, the order that actually flips |

## 3. The pack

| row (each written twice: Friend judged against Hostile, and back) | cue | window |
|---|---|---|
| P1 nobody upright in the open in an enemy's sight 10 s (no cover within 2 m) | `exposed` upright, m 2.5 (CE-2459's measured car width), for 10 | after first contact |
| P2 no round hits his own side | `shot` hit | whole run |
| P3 ⭐ no man changes stance 4 times in 10 s | `flicker` what stance | after first contact |
| P4 ⭐ no man swings his heading back and forth (4 reversals over 45° in 6 s) | `flicker` what heading | after first contact |
| P5 ⭐ no man moves slower than 1.5 m/s for 3 s while an enemy sees him upright | `slow` | after first contact |

- **Each side's rows start once the OTHER side has fired** — pack anchors `R Friend fires` / `R Hostile fires` (`shot` by `side:<Force>`; the shot cue now reads a side selector, as `UnitsNamed` does).
- ⛔ **The ditch war (`still` 60 s, all) stays a scenario row**: it must end when the enemy is beaten, an anchor only the scenario can name (as-built `2026-12-12`; the first draft had it as P6).
- **Every row reads only men in the fight** (`fighting: true`); a downed man is not idle (rubric §1).
- **A scenario can waive a row with a reason:** `"realismOff": {"P5": "a deliberate slow stalk"}`. ⛔ A waiver with no reason is a load problem.
- **A pack row keeps its name prefix** (`R P3 …`), and a broken row names the man who broke it (CE-2458), as the scenario's own rows do.

## 4. The new cues (Scenario Regression grammar)

| cue | holds for a unit when | reads | ⚠ |
|---|---|---|---|
| `flicker` `what: stance` | his `StanceIntent.TargetStance` changed ≥ `count` times within the last `within` s | the sampled component (every tier) | going prone at a post is ONE change, never a flicker |
| `flicker` `what: heading` | his yaw reversed direction ≥ `count` times within `within` s, each swing > `deg` | `SimTransform` rotation | a turn to a new threat is one swing |
| `slow` | he moved (≥ 0.3 m over the last 1 s) but slower than `speed`, upright, while a live enemy in the fight SEES him (`SightNow.Sees`, as `exposed`), for `for` s | position + the exposed sight test | editor tier only, as `exposed` |

### 4a. The WALKING pack — "nobody walks like that" *(terrain, `2027-01-02`, CE-13468; build-state: BUILT)*

`"realism": "walking", "walkers": "<who>"` merges four `never` rows, from 1 s on, over the walkers (`realismOff` waives one with a reason). They are `flicker` cues with a gait `what`, judged per live walker each sample (0.25 s) in the editor tier (`ScenarioVerification.GaitBreaks`; only `VehicleClass.Pedestrian`, not down, not aboard):

| row | `what` | holds when | default |
|---|---|---|---|
| W1 | `backward` | moving at `speed` or more, more than `deg` off his heading, for `for` s | 0.3 m/s · 120° · 1 s |
| W2 | `creep` | moving above 0.01 m/s but under `speed`, for `for` s | 0.3 m/s · 2 s |
| W3 | `snap` | walking (≥ `speed`), his heading changed more than `deg` within `over` s | 0.3 m/s · 90° · 0.5 s |
| W4 | `spin` | standing (< `speed`), his heading turned faster than `deg` per second since the last sample | 0.3 m/s · 180°/s |

📐 First run (before any fix, `ab6fc7363b`): all four red in `lc-showcase-city-life` and `lc-showcase-crowd-panic` — the gait's causes and fixes are [Motion_Domains §5o](../motion-models/DESIGN_Motion_Domains.md).

## 5. Diagrams

```mermaid
classDiagram
  class ScenarioChecks {
    <<existing>>
    +Parse(json, scenario, problems)$ ScenarioChecks
    +Expect
    +Anchors
  }
  class RealismPack {
    <<new>>
    +Rows(kind)$ JsonArray
    +Merge(json, problems)$
  }
  class ConditionBook {
    <<existing, gains two cues>>
    -FlickerHolds(cue) bool
    -SlowHolds(cue) bool
    -ExposedHolds(cue) bool
    -StillHolds(cue) bool
  }
  class SideRef { <<existing>> }
  ScenarioChecks ..> RealismPack : realism key merges
  ConditionBook --> ScenarioChecks
  ConditionBook ..> SideRef : who names a side
```
*What the picture shows that prose hid:* the pack has no evaluator of its own — it is rows, merged at the ONE parser, judged by the existing `ConditionBook`.

```mermaid
sequenceDiagram
  participant T as any tier (editor, cluster, live)
  participant P as ScenarioChecks.Parse
  participant R as RealismPack
  participant B as ConditionBook
  T->>P: checks.json
  P->>R: realism = combat?
  R-->>P: rows P1–P5 × both sides (minus waivers)
  P-->>T: ScenarioChecks
  loop every sample (0.25 s)
    T->>B: Sample()
    B->>B: flicker / slow / exposed / still per unit
  end
  B-->>T: verdicts, broken by <name>
```

```mermaid
graph TD
  E[EditorVerifyWorld - verify run] --> P[ScenarioChecks.Parse]
  C[ClusterVerifyWorld - cluster tier] --> P
  L[LiveVerifyDriver - brain node] --> P
  P --> R[RealismPack - embedded resource in Hrot.Editor]
  P --> B[ConditionBook]
```
*What the picture shows:* every tier reaches the pack through the same parser; none can lack it.

## 6. Build order and pilot

1. ✅ `RealismPack` + the `realism` / `realismOff` keys (built `2026-12-12`). ⏳ Move the 9 scenarios' L1 rows into it (their own copies deleted) once the pilot has tuned the thresholds.
2. ✅ `flicker` and `slow` cues (built `2026-12-12`), each with a rail (a stance flipping 4× in 10 s holds; once does not; a 1 m/s exposed walk holds; a 2.5 m/s rush does not).
3. **Pilot on `uf-car-shootout`**: tune the thresholds so the defects measured there (27 stance changes in 90 s before CE-2537, 0.75 m/s blind-fire walks before CE-2538) break P3 / P5 on the old build and not on the fixed one.
4. Switch the pack on for the 58 combat scenarios, run the set, triage every red into a fix or a tracker row.

### 6.1 Pilot — `uf-car-shootout`, `2026-12-12` (build `511b857b51`, after CE-2537 / CE-2538)

| row | first broken | by |
|---|---|---|
| P3 stance flicker | 5.75 s Red · 7.5 s Blue | Red Squad Rifleman 4 · Blue Squad Grenadier 2 |
| P4 heading flicker | 11.75 s Blue · 13.75 s Red | Grenadier 5 of each side |
| P5 slow while seen | 133 s Red · 201 s Blue | Red Squad Leader · Blue Squad Rifleman 1 |
| P1 upright in the open 10 s | 18.5 s Blue | Blue Squad Rifleman 4 |

⭐ The rows break on exactly what the user saw by eye ("crouch and immediately stand up … turn left and right like crazy … going slow like hell"), while every
older scenario row passes ⇒ the pack measures what the old rows could not. Each break is a tracker row (CE-2540 … CE-2542).

## 7. Claims

| claim | code | design |
|---|---|---|
| one parser for every tier | ✅ grep: `ScenarioChecks.Parse` is the only production parse | ✅ Scenario Regression §3 |
| side selectors work for any cue that reads `UnitsNamed` | ✅ `ScenarioVerification.UnitsNamed` handles `SideRef` first | ✅ CE-2524 |
| `shot` accepts `by: side:…` | ✅ as built: `ConditionBook.Is` resolves a side selector through `UnitsNamed` (it matched by name only before) — rail `CE2539_RealismPack_AddsTheSharedRows_ForBothSides` | ✅ this design |
| the stance flips are visible as `StanceIntent` in the sampled components | ⛔ assumed for the cluster tier (the editor reads the live world) | ⛔ not searched |

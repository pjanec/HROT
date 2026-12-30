<!--STATUS
state: LIVE
updated: 2026-12-15 (§10 HIT SHOCK — approved and BUILT, behaviors, CE-2571) · 2026-11-25 (§9 REVIVE — approved and BUILT, ui, CE-11061) · 2026-10-13
build-state: BUILT (I-a) — I1–I6 approved 2026-10-13 (R-2011); behaviors lane; CE-2155; I-b wounded SPEED built 2026-10-14 (ui, CE-1082: WoundedSpeedFactor 0.6, DESIGN_Map_3D_Mode §6m); wounded AIM still open
current-answer: ⭐ §10 HIT SHOCK (built — §10.7 as built) · §9 REVIVE (built — §9.3 as built) · §8 I-a as built · §8a CE-2318 (a man down is no target, and lies) · §3 classes · §4 sequence · §5 modules · §6 decisions (leans) · §7 slices
stale-below: nothing
known-rot: ⛔ 2026-10-20 (live, user) — a man down is still moved and turned by collision avoidance — CE-2321 (backend). ⛔ SUPERSEDED: "§6 I4 'units stop shooting him' does NOT hold" — fixed 2026-10-20 by CE-2318, §8a.
known-conflict: none
related-designs:
  - designs/urban-incident/DESIGN_Urban_Incident_Response.md — the medic who treats: builds §6 I3's "stabilised" flag
  - UX/DESIGN_Edit_Framework.md — OWNS Edits.Submit and its kinds; §9 adds the Revive kind in the F3 shape
  - UX/DESIGN_Details_Forms.md — OWNS the Unit form; §9 adds the Strength row's trailing Revive action
  - DESIGN_Man_Downed_Event.md — OWNS the ONE event raised when a HIT moves a man out of the fight (CE-3364): the downing, with who fired, read by kills / assists / team kills
  - OVERVIEW_Rules_And_Demos.md — the INDEX of the rules and demos built across the behaviour designs (rule → what implements it → demo); this design OWNS the rows that cite it
  - Combat/Effects.cs's EffectState (CV-6, DESIGN_Civilians_And_Crowd_Control.md §7.3) — OWNS the stored knockdown §10 writes through HitEffect.Impact
  - designs/hit-location/DESIGN_Body_Parts_And_Hit_Location.md — OWNS hit location (§10 adds two shock-seconds fields to its BodyZoneDto): limb wounds derived from PartDamage like the states here from Health (HL-7), filling this file's open wounded AIM
  - docs/DESIGN_Map_3D_Mode.md §6m — DRAWS the wounded limp and the incapacitated figure, and builds slice I-b (WoundedSpeedFactor 0.6)
  - OVERVIEW_Behaviour_Building_Blocks.md — §8a OWNS the one-table summary of what a behaviour can rely on from these states
  - DESIGN_Operations_Behaviour_Catalogue.md — §10.1 D1 OWNS the RULING (R-263): four human states + bleed-out, the vehicle damage states; this file is the human half's build design
  - DESIGN_Entity_Interactions.md — §7.4.8 OWNS the person carrier (CE-2152), the first consumer: only an incapacitated soldier may be carried (R-2009 C3)
  - designs/packs-1/DESIGN.md — §2.B OWNS the opt-in MobilityKill and "death always stops" (CE-3092), which the incapacitated row extends
  - DESIGN_Decision_Layer.md — §3.3f OWNS CE-3090's "wounded" (a HealthFraction curve today), which this state can later replace
  - DESIGN_Visual_Effects.md — §7 OWNS how the dead LOOK (reads CombatLife.IsDestroyed); an incapacitated figure is a later presentation item
  - designs/group-maneuvers/DESIGN_Squad_Tactics.md — L4 OWNS casualty care (buddy aid, moving the casualty), which waits for these states
  - docs/DESIGN_Civilians_And_Crowd_Control.md — CV-6 adds a STORED EffectState (stunned, irritated, knocked down) — the full-health stun case rule I1 names.
-->

# Injury states — ok · wounded · incapacitated · dead *(R-263 D1; CE-2155)*

🔒 *User, 2026-10-11 (catalogue §10.1 D1): "humans: the four injury states + bleed-out, as leaned"* — the lean being *"wounded = slower,
worse aim; incapacitated = no move/fire, needs aid"*.

## 1. Why now

The person carrier (CE-2152, approved C3) may carry only an INCAPACITATED soldier, and that state does not exist. Squad tactics' casualty
care (L4) and the medic and panic entries (MED-1/2/3, IND-5, CIV-3) wait on it too.

## 2. INVENTORY *(graph CLI `search_graph` `.*Injur.*` (9, blast radius only) · `.*Incapacit.*` (0) · `.*Casualt.*` (0) · `.*Wound.*` (21, none a state) · `.*CombatLife.*` (1) · `.*HealthState.*` (IG's retired one), + grep for `Current <= 0`, 2026-10-13)*

| what exists | where | what it means here |
|---|---|---|
| `Health { Current, Max }`, replicated in the Brain group | `Combat/Components/Health.cs:18-21`; CE-523 | the one input; a state derived from it needs NO new wire |
| `CombatLife.IsAlive / IsDestroyed / ApplyHitCapabilities` — "the ONE rule" for death and hit effects | `Combat/CombatLife.cs:22-62` | the home for the state test and the incapacitated capability strip |
| both damage paths call `ApplyHitCapabilities` | `DamageSystem.cs:83`, `HealthApplicationSystem.cs:105` | one call site per path already exists |
| opt-in `MobilityKill { BelowFraction }` strips `CanMove` below a fraction | packs-1 §2.B, CE-3092 | the precedent for a per-type health threshold |
| "dead" read raw (`Current <= 0`) outside `CombatLife` | `ThreatDanger.IsDead:33`, `AliveFilterTest.cs:33`, `AreaEffectSystem.cs:105`, `Possession.cs:224` | four readers decide "still a target / threat" — each needs a call on incapacitated (I4) |
| "wounded" = a `HealthFraction` curve in the posture decision | `CombatPostureDecision.cs:42-65` (CE-3090) | works today; NOT replaced by this design |
| infantry top speed scaled per frame by stance | `CarKinematicsSystem.UpdateVehicle:146-150` | where a wounded speed factor would multiply (a later slice) |
| healing | ⛔ none (grep `Current +=` on `Health`: 0) | nothing restores health, so states move in one direction only |

## 3. Classes

```mermaid
classDiagram
  class InjuryDefDto {
    NEW TkbDescriptor Gen.Injury
    +WoundedBelow : float = 0.6
    +IncapacitatedBelow : float = 0.3
    +BleedOutSeconds : float = 120
  }
  class InjuryThresholds { NEW component, type data, stamped at spawn +WoundedBelow +IncapacitatedBelow +BleedRate }
  class InjuryTkbTranslator { NEW in TkbTranslatorSet.Base }
  class InjuryState { NEW enum Ok Wounded Incapacitated Dead }
  class Injury {
    NEW static rules
    +StateOf(view, e) InjuryState
    +IsIncapacitated(view, e) bool
    +IsInTheFight(view, e) bool
  }
  class BleedOutSystem { NEW: Health owner drains Health while incapacitated }
  class Health { existing Current Max }
  class CombatLife { existing: ApplyHitCapabilities strips CanMove and CanShoot when incapacitated }
  class ThreatDanger { existing IsDead reads Injury.IsInTheFight }
  InjuryTkbTranslator ..> InjuryDefDto : reads
  InjuryTkbTranslator ..> InjuryThresholds : stamps
  Injury ..> Health : reads
  Injury ..> InjuryThresholds : reads
  Injury --> InjuryState
  BleedOutSystem ..> Injury
  BleedOutSystem ..> Health : writes
  CombatLife ..> Injury
  ThreatDanger ..> Injury
```

*What the picture shows that prose hid: the state is a FUNCTION of replicated `Health` and type data — no stored state, no new topic — so
every node agrees on it by construction, and the only writer added is the bleed-out drain on the node that already owns `Health`.*

## 4. Sequence — a hit that incapacitates, then bleed-out

```mermaid
sequenceDiagram
  participant D as DamageSystem / HealthApplicationSystem (Health owner)
  participant C as CombatLife.ApplyHitCapabilities
  participant I as Injury.StateOf
  participant B as BleedOutSystem (Health owner)
  participant R as any node
  D->>D: Health.Current -= damage
  D->>C: apply
  C->>I: state?
  I-->>C: Incapacitated (Current < Max x IncapacitatedBelow)
  C->>C: strip CanMove and CanShoot
  loop each frame while Incapacitated
    B->>B: Health.Current -= BleedRate x dt
  end
  B->>C: at 0: Dead (strip already done)
  R->>I: StateOf from the replicated Health
```

## 5. Modules

```mermaid
graph TD
  TS[TkbTranslatorSet.Base - every node's spawn] --> IT[InjuryTkbTranslator NEW]
  HA[CoreInfrastructureCapabilities.HealthApplication - every live node] --> HAS[HealthApplicationSystem]
  HA --> BO[BleedOutSystem NEW]
  K[kernel each frame] --> HAS
  K --> BO
  HAS --> CL[CombatLife]
  BO --> CL
  CL --> INJ[Injury rules NEW]
```

*What the picture shows that prose hid: the drain rides the cross-role `HealthApplication` capability built in CE-2144 (R-2008), so every
node that applies damage also bleeds — and only the `Health` owner writes, by the same authority gate.*

## 6. Decisions *(✅ I1–I6 approved 2026-10-13, R-2011)*

🔒 *User, 2026-10-13: "I1-I6 approved, C5-C10 approved, go ahead with CE-2155"*

| # | question | ⭐ lean | blast radius | what would change it |
|---|---|---|---|---|
| **I1** | where the state lives | ⭐ DERIVED from `Health` + per-type thresholds (no stored state, no wire) | one rules class; all nodes agree for free | a state that cannot be read off health (e.g. stunned at full health) |
| **I2** | thresholds | ⭐ per type via a NEW `Gen.Injury` descriptor; a type without it has no wounded/incapacitated band (today's behaviour: ok until dead) | soldier templates opt in; vehicles never declare it | wanting it on every human without data — then default it in `BehaviorTkbTranslator` |
| **I3** | bleed-out | ⭐ the `Health` owner drains linearly from `IncapacitatedBelow` to 0 over `BleedOutSeconds`; reaching 0 is ordinary death | `BleedOutSystem` in `HealthApplication` | stabilisation by a medic (MED-2) — a later "stabilised" flag stops the drain |
| **I4** | is an incapacitated soldier a threat / target | ⭐ NOT a threat (`ThreatDanger.IsDead` → `!Injury.IsInTheFight`), and the alive-filter skips him, so units stop shooting him; area effects and possession still see him alive | 2 readers changed, 2 kept | a doctrine of "make sure" fire on the downed |
| **I5** | wounded effects (slower, worse aim) | ⭐ NOT in the first slice — CE-3090's `HealthFraction` curve already shapes behaviour; a speed/aim factor is slice I-b | none now | a scenario that needs wounded soldiers visibly slower |
| **I6** | incapacitated capabilities | ⭐ strip `CanMove` and `CanShoot` in `ApplyHitCapabilities` (the one rule), regardless of `MobilityKill` | one branch in `CombatLife` | — |

Rejected (one line each): **a stored, replicated `InjuryState` component** — a second producer of what `Health` already says, which could
disagree with it (R-132) · **per-body-part wounds** — ruled out in D1 (cost, little behaviour gain) · **thresholds as global constants** —
a civilian and a soldier would bleed alike; D1 lists civilians as casualties too.

## 7. Slices

| slice | what | rails |
|---|---|---|
| **I-a** (`CE-2155`, ✅ BUILT 2026-10-13 — §8) | `Gen.Injury` + translator + `InjuryThresholds`; `Injury` rules; `ApplyHitCapabilities` strips at incapacitated; `BleedOutSystem`; I4's two readers; soldier templates declare it | a hit below the band strips move and fire but leaves him alive · bleed-out reaches 0 in `BleedOutSeconds` on the owner only · a replica reads the same state · an incapacitated contact has danger 0 · no `Gen.Injury` ⇒ unchanged behaviour |
| **I-b** | wounded speed / aim factors (I5) | ⭐ SPEED built `2026-10-14` (ui, CE-1082): `Gen.Injury.WoundedSpeedFactor` (0.6, user-approved) → `InjuryThresholds` → `Injury.SpeedFactor`, multiplied in `CarKinematicsSystem` beside stance and carry (it scales the TOP speed). AIM still open. 📄 DESIGN_Map_3D_Mode.md §6m |

## 8. I-a as built *(`2026-10-13`, behaviors, `CE-2155`)*

As §3–§5. `InjuryDefDto` (`Gen.Injury`) → `InjuryTkbTranslator` (in `TkbTranslatorSet.Base` and the two FDP example lists) →
`InjuryThresholds` (component 370, always rewritten from the type; a band that cannot be read throws at spawn) · `Injury.StateOf /
IsIncapacitated / IsInTheFight` (`Combat/Injury.cs`) · `CombatLife.ApplyHitCapabilities` strips move and fire at incapacitated (I6) ·
`BleedOutSystem` in the `HealthApplication` capability, behind `HealthApplicationSystem`, same authority gate (I3) · declared on BDC
`Infantry_Rifleman` (`NedTkbBuilder.WithInjury`) and the four UrbanCombat soldier types.

| deviation / finding | why |
|---|---|
| ① `ThreatDanger.IsDead` **renamed** `IsOutOfTheFight` (Roslyn, 5 sites) and given I4's meaning | its three callers — `HaveLiveTarget`, `ThreatInSight` and the squad's own-strength sum — all meant "out of the fight"; with `ThreatDanger.Of` and the EQS `AliveFilterTest` that makes **4 readers changed**. Kept: `AreaEffectSystem` (a blast still hits a man down) and `Possession` (an operator still holds a downed unit). The design said "2 changed, 2 kept"; the count was of files, not readers |
| ② bleed applied in **1-second steps**, not per frame | `Health` is published on change (`EntityDamageEgressTranslator`), so a per-frame drain would send one sample per frame per casualty |
| ③ ⭐ **found and fixed: `Embarkation.Leave` gave move and fire back to any ALIVE passenger** | an incapacitated casualty set down would have stood up armed. It now restores only to someone in the fight. Not in the §2 inventory — found by listing every writer that GRANTS capabilities (one: this) |
| ④ `InjuryThresholds.BleedPerSecond` (a health fraction a second) instead of `BleedOutSeconds` | the drain reads it every step; the translator does the division once |
| ⑤ the FDP UrbanCombat example's own catalogue (`DemoTkbSetup`) does **not** declare `Gen.Injury` | a self-contained FDP demo with its own validator; absence = ok until dead, so it is unchanged |
| ⑥ ⭐ **the band is 0.3, not the lean's 0.25** *(user, 2026-10-13: "go with 0.3")* | at 0.25 a 100-HP soldier under 25-damage rifle fire went 75 → 50 → 25 → 0 and was never down; at 0.3 the third hit puts him down. Measured blast radius: 14 scenarios hold banded soldiers (all `bt-*` / `ua-*`, 100 HP); hill-attack and the convoy do not; 50-HP and 25-HP soldiers are unchanged. ⛔ SUPERSEDED: "left for the user" |
| ⑦ 📐 **measured live, `CE-3094` `ua-universal-soldier` (2026-10-13): two hostiles land three rounds inside a second, 100 → 25 HP** | on CGF (the Health owner, which runs his brain) `StateOf` = Incapacitated, `CanMove`/`CanShoot` stripped, the cover node's moves fail and he stays where he fell (24.75 HP after one bleed step) until a later round kills him. ⭐ **The strip is on the Health owner only, exactly like death**: SimHost's copy keeps `CanMove`/`CanShoot` and stops because the owner's `LocomotionDispatcherSystem` sends the stop (`NavigationIntent` None, `CE-3091`); a replica reads the state through `StateOf`. The scenario rail's CE-3092 check ("a wounded man keeps moving") now measures the WOUNDED window only (asserted when he stays wounded ≥ 3 s). ⚠ A live "does not move while down" check was tried and dropped: with the strip removed it stayed green, so it proved nothing — the strip's proof is the unit rail `InjuryTests` |

Rails — `InjuryTests` (8):
- the state read off health and the band
- a hit below the band strips move and fire but leaves him alive
- no `Gen.Injury` ⇒ ok until dead
- bleed-out on the owner only, in steps, wounded do not bleed
- a replica reads the same state
- an incapacitated contact has danger 0 and is filtered as a target
- a casualty set down stays down
- an unreadable band is refused at spawn

Plus `LiveSimulationPlanRails` pins `BleedOutSystem` second on every live node, and the two editor sequence rails gained it.

## 8a. CE-2318 — a man down is no target, and he lies *(`2026-10-20`, behaviors)*

🔒 *User, live, 2026-10-20: "AI soldiers keep firing at an enemy who is already laying wounded on the ground … and they keep firing above
it (like if aiming at still standing figure)."* I4 said units stop shooting him; I-a changed the threat SCORE but not the TARGET tests.

| what | as built |
|---|---|
| ① the target test | every reader that asks *"is this enemy still a target / a threat"* now asks `Injury.IsInTheFight`, not `CombatLife.IsAlive` (Health > 0) — **21 sites**: `EqsTacticsNodes.Engageable` (the kept current and the ranking's top — the live case: nothing scored above 0, so the downed current was KEPT), `AimAndFireExecutor` / `TrackTargetExecutor` end, `PostureNodes` hunting + `UntilTargetDown`, `SquadAssignment`, the squad runner's live pool and `SuppressAndManeuver`'s outcome, `NothingToFight`, `DangerAreaSensorSystem`, `TacticalGait.Threatened`, the air / IED / spotter / hold-the-line / eject / vehicle-cover pickers, the hill-attack target, the escalation ladder's warning |
| kept on health (they ask about HEALTH, the unit's own men or friends) | `CasualtyCare` (he died), `EmbarkedStateSystem` (passengers die with the vehicle), `HiddenTargetThrow.FriendlyInBurst` (⭐ a downed FRIEND in the burst still stops the throw — the tracker row had listed it as a target test), own-subordinate rosters (`SupportCommand`, the hill-attack tanks, `UnitCentroidSystem`), self (`PushThrough.CanMove`), `CrowdSystem`'s security presence, the presentation (ui), `BlueprintWorldLibrary.IsAliveInCombat` (a named node: alive is what it says) |
| ② the stance | `LogicalStance.Of` answers **Prone for a man down** (incapacitated or dead), whatever his brain last ordered — so the aim point (`AimPoint.Middle`), sight's body points, the round's body band and the hit model follow the lying body his hit boxes already take (`PersonBody.PoseOf` → `Downed`). One rule: Building Interiors §3f *"one profile for being seen, being shot and being hit"* |
| rails | `InjuryTests.CE2318_AManDown_LiesProne_SoTheAimPointIsTheLyingBody` · `AimAndFireExecutorTests.CE2318_AimAndFire_ReportsSuccess_WhenTheTargetIsDown` · `TacticsTreesTests.CE2318_AnIncapacitatedEnemy_IsNoLongerTheThreat_NorAThreatToMoveFrom` — each red-proofed by putting the old test back |
| what would change it | a doctrine of *"make sure"* fire on the downed (I4's own condition) — then a play asks for it explicitly; an operator's own shot is not gated (`AimAndFire`'s operator path returns before the test) |


## 9. REVIVE — one action that puts a man back in the fight *(`2026-11-25`, ui, `CE-11061`; RV-1…RV-5 approved by the user `2026-11-25`; BUILT — §9.3)*

🔒 User, `2026-11-25`: *"I do not want any hacks like that health edit from low to high automatically changes other fields; what would help is the
'revive' icon or something that tells the entity to do whatever needed to make it operational again."* ⇒ **R-11021**: typing a number in Strength sets
ONLY `Health.Current` (`FormAttributeInstaller.cs:19`, unchanged); putting a man back in the fight is its OWN action, one body, run by his owner.
📐 Why a number alone is not enough (measured): death strips `CanMove` / `CanShoot` (`CombatLife.ApplyHitCapabilities`) and nothing gives them back on a
Health raise — only a LOWERED part damage does (`FormAttributes.cs:241`); a value under the incapacitation line bleeds back to 0 (`BleedOutSystem`); his
task was dropped at death (`BrainTickSystem.RetireTheDead`, `:488`).

**INVENTORY** *(graph CLI `search_graph`, `2026-11-25`)*: `.*Reviv.*` (3 — doc sections only, none a feature) · `.*Resurrect.*` (1, a doc heading) · `.*Restore.*Capabilit.*` (1 — `CombatLife.RestoreHitCapabilities`, reused) · `.*Heal.*` (docs only); + grep `reviv|alive again|RestoreHitCapabilities` — the one give-back is the part-damage path (`FormAttributes.cs:241`); `HealthStateSinceSystem.cs:39` already clears the kill kind when Health rises. ⇒ nothing to extend but `CombatLife`; coverage could not be checked (CLI).

**Mockup:** [`UX/revive-visual.svg`](UX/revive-visual.svg) (`scripts/gen-revive-mockup.py`) — scope: the Strength row's trailing button only.

```mermaid
classDiagram
    class CombatLife {
        <<static, EXISTS Fdp.Toolkits/Combat>>
        +ApplyHitCapabilities(repo, e, health)
        +RestoreHitCapabilities(repo, e, health)
        +Revive(repo, e) string? NEW
    }
    class Edits {
        <<static, EXISTS>>
        +Submit(repo, op) EditTicket
    }
    class EditOp {
        <<record, EXISTS>>
        +Revive(target, label)$ EditOp NEW
    }
    class ComponentEdits {
        <<static, EXISTS — the F3 shape>>
        +PatchKey "$component"
    }
    class ReviveEdits {
        <<static, NEW Fdp.Toolkits/Replication/Edits>>
        +PatchKey "$revive"
        +Patch() string
    }
    class UpdateEntityAttributeRequestSystem {
        <<EXISTS Hrot.Network.NED — the owner's intercept, :255>>
    }
    class FormField {
        <<EXISTS Fdp.Presentation/Forms>>
        +Action FieldAction? NEW trailing button
    }
    class HrotForms_Unit {
        <<EXISTS — the Strength row>>
    }
    Edits ..> CombatLife : owner here ⇒ Revive
    Edits ..> ReviveEdits : owner elsewhere ⇒ ask with the patch
    UpdateEntityAttributeRequestSystem ..> ReviveEdits : intercepts PatchKey
    UpdateEntityAttributeRequestSystem ..> CombatLife : Revive on the owner
    HrotForms_Unit --> FormField : Strength row carries the Revive action
    FormField ..> Edits : Submit(EditOp.Revive)
    ComponentEdits <.. ReviveEdits : same shape (precedent)
```
*What the picture shows that prose hid:* ONE body (`CombatLife.Revive`) and TWO ways to reach it — here, or at the owner through the request system's
intercept, exactly the F3 component add / remove shape (`Edits.cs` `ComponentEdit`, `UpdateEntityAttributeRequestSystem.cs:255`). ⛔ No new wire type.

```mermaid
sequenceDiagram
    actor U as user (Details, Unit form)
    participant A as UI world A (threaded copy)
    participant Q as sim job queue (CE-11060)
    participant S as sim world S (this node)
    participant O as the man's owner node (when not S)
    U->>A: click Revive (Strength row)
    A->>A: Edits.Submit(EditOp.Revive) — gate (Review refuses), journal Pending
    A->>Q: post the route (threaded node)
    Q->>S: route on the sim thread, same request id
    alt S owns his Health (the editor's one node)
        S->>S: CombatLife.Revive — Health = Max, wounds / stun / bleed / own fire cleared, CanMove / CanShoot per his type
        S-->>A: outcome Applied (job reply)
    else owned elsewhere (a CGF brain)
        S->>O: UpdateEntityAttributeCommand {"$revive":true} + request id
        O->>O: intercept ⇒ CombatLife.Revive
        O-->>S: EditOutcome Applied (wire) ⇒ S's bus ⇒ A's log (MirrorFromBus)
    end
    Note over S,O: next frames — HealthStateSince stamps "alive since", the brain is idle (his task was dropped at death) and takes orders again
```

```mermaid
graph TD
    UF["Unit form (HrotForms.Unit) — Editor, CGF, SimHost stations"] -->|click| SUB["Edits.Submit"]
    SUB -->|threaded| JQ["SimJobQueue — drained by StagedPresentation.Step every wall frame, paused or not"]
    SUB -->|serial / headless| RT["route on this world"]
    JQ --> RT
    RT -->|owner here| REV["CombatLife.Revive"]
    RT -->|owner elsewhere| REQ["UpdateEntityAttributeRequestSystem (NED pack) on the owner"]
    REQ --> REV
    REV -.->|next frame| HSS["HealthStateSinceSystem (HealthApplication)"]
    REV -.->|next frame| BTS["BrainTickSystem — task already dropped; idle"]
```
*Caption:* who runs what each frame — the request intercept lives in the NED pack, so a networkless world (the editor's one node, a test) revives on the
first branch and never needs it.

### 9.1 Decisions — leans for approval

| # | decision | ⭐ lean | rejected (one line each) |
|---|---|---|---|
| RV-1 | what Revive restores | **Health = Max; his own wounds (`PartDamage`), stun / knock-down (`EffectState`), bleeding (`BleedOut`) and his own fire (`FireState` on HIM) cleared; `CanMove` / `CanShoot` given back by `RestoreHitCapabilities` (his type's grants, seat, carry rules kept)** | keep the current number and only un-strip — a dead man at 0 cannot be "operational"; a chosen health — the Strength field already sets any number after |
| RV-2 | when it is offered | **while he is not Ok: wounded, incapacitated or dead** (one button, tooltip names what it does) — and on every entity with `Health` + `ActorCapabilityState` (men; a vehicle has none ⇒ not offered here) | only when dead — an incapacitated man bleeding out is the commonest case |
| RV-3 | the brain | **nothing extra: he stands up idle** (his task was dropped at death, `RetireTheDead`) and takes the next order / his doctrine's choice. ⚠ To measure in the build: whether his `UnitIntent` (R-3119) re-issues by itself; if not, a follow-up row | re-issue his last task — it may be long stale; reset the whole brain — loses his memory and knowledge for no gain |
| RV-4 | how it reaches the owner | **an edit kind `Revive` through `Edits.Submit`** — owner here ⇒ `CombatLife.Revive`; else the `$revive` patch the request system intercepts (the F3 `$component` precedent) — outcome back under the request id | a new DDS command topic — a wire type for one verb; an action ATTRIBUTE (`Health.Revive`) — a verb in the value vocabulary |
| RV-5 | the record | **one edit like any other** (journal, undo step in Edit mode, refused in Review); the `ManDowned` / kill already counted stays counted | un-count the kill — rewriting history the debrief already reported |

### 9.2 Acceptance (rails, in the feature suites)
- `InjuryTests` — a dead man revived: Health = Max, `CanMove | CanShoot` back, no `BleedOut` / `EffectState` / `PartDamage`; an incapacitated one too; a
  man aboard keeps what his seat strips.
- `TheAppliersBelongToTheWorldTests` (threaded, CE-11060) — `EditOp.Revive` on A revives on S, outcome Applied on A.
- `UpdateEntityAttributeRequestSystem` suite — the `$revive` patch on the owner revives and answers Applied; on a non-owner it is not applied.
- `TheUnitFormDrawsTests` — the button is drawn for a dead / wounded man and not for a healthy one; a click submits one `Revive` op; fidelity frame vs the mockup.
- Scenario (R-4277): a squad member killed, revived from the form while paused, unpaused ⇒ he stands and moves under his squad's next order.

### 9.3 As built *(`2026-11-25`, ui, CE-11061)* — matches §9's diagrams, plus two additions

| piece | where | note |
|---|---|---|
| the ONE body | `CombatLife.Revive` (`Fdp.Toolkits/Combat/CombatLife.cs`) | RV-1 as leaned; every value SET with its final value |
| the kind | `EditKind.Revive`, `EditOp.Revive`, `Edits.Revive` route; `ReviveEdits.Patch` = `{"$revive":true}` | RV-4; on a threaded node it runs on the sim thread (CE-11060) |
| the owner's intercept | `UpdateEntityAttributeRequestSystem`, beside `$component` | gated on `HealthOwnership.AppliesHere` (the Brain group's claim), not the entity's primary owner |
| the button | `FormField.Action` + `FieldAction` (`Fdp.Presentation/Forms`), drawn by `FormView` after the control; the Strength row's `HrotForms.Revive`, offered by `HrotForms.ReviveOffered` (RV-2) | a generic row action — any form row can carry one; 0 B per steady frame |
| ➕ the route | `POST /entities/{networkId}/revive` (`DebugApiService.ReviveEntity`, route doc `revive_entity`) | ➕ not in the design: the scenario's action and an agent need it; the same `Edits.Submit` |
| ➕ the scenario action | `checks.json` `do`: `"revive": "<who>"` (`ScenarioChecks`, `IVerifyWorld.Revive` — editor service, cluster route) | ➕ not in the design: R-4277's scenario needs a revive the way a user does it |

Rails: `InjuryTests.CE11061_*` (3) · `EditOutcomeOwnerTests.CE11061_ReviveOnANonOwner…` · `TheAppliersBelongToTheWorldTests.CE11061_ReviveOnAThreadedNode…` ·
`TheUnitFormDrawsTests.CE11061_TheStrengthRow…` (frame, `unit-form-revive.png` matches the mockup). Scenario: `ua-revive`.

## 10. HIT SHOCK — a man hit by a round goes down for a while *(`2026-12-15`, behaviors, `CE-2571`; build-state: BUILT — HS-1…HS-8 approved by the user `2026-12-15` ("HS approved, go ahead and build it", R-2173); §10.7 as built)*

🔒 *User, 2026-12-15: "Now when we hit a character, a soldier, he mostly doesn't change his behavior … I guess he must get shocked at least for
a while, probably depending where to what body part he is hit … The modern soldier, they use bulletproof vests, but this is still just
something that saves their life but doesn't remove the energy of impact, which might have stunning effect. If the soldier doesn't have a
bulletproof vest … the incapacitation is probably much bigger."* → *"yes write up the hit shock design"*.

**The proven solution, and why it fits.** Wound-ballistics and after-action literature agree: a rifle round has no knock-back worth the
name; what drops a man is the physiological and psychological response. Most men hit go down at once (reflex or deliberate) for seconds;
only a brain / upper-spine hit switches a man off instantly; an unarmoured torso hit is a wound that takes him out over minutes (blood loss —
here the existing wounded → incapacitated → bleed-out chain); a limb hit drops him (leg) or costs him his weapon hand (arm); a round a plate
or a helmet STOPS is no wound but a blunt blow — winded, often down, back in the fight in seconds to half a minute. ⇒ ⭐ **a short KNOCKDOWN
on every person hit, its length by the zone and by whether the armour took the round**, then the wound's own lasting effect (I-b, HL-7).
⛔ Not adopted: a knock-back impulse (not real), a random "shock roll" that ignores the zone (the zone and the armour are the data we have).

### 10.1 INVENTORY *(codebase-memory CLI `search_graph` `.*(EffectState|Stun|Knock|FlashBang|HitApplication|ApplyHit).*` (146, paged; the
production hits below), `.*(Injur|Wound|Armou?r|BodyPart|HitLocation).*` Class (9); `scripts/find.sh "Effects.Apply|IsKnockedDown|IsStunned"`;
grep of `HitEffect.` producers; `2026-12-15` — coverage not checkable through the CLI)*

| what exists | where | what it means here |
|---|---|---|
| ⭐ `EffectState` — STORED `StunnedUntil` / `KnockedDownUntil` / … (unmanaged, Brain group beside `Health`, replicated `dtEffectState`, recorded) | `Combat/Effects.cs:46-58` | ⭐ the knockdown's home — no new component (CV-6's "stunned at full health" case, rule I1) |
| `Effects.Apply` — the ONE writer rule (extends, never shortens) | `Effects.cs:64-78` | reused as is |
| ⭐ `HitEffect.Impact` — *"a LETHAL blow that also knocks the man down"* (no non-lethal floor) | `Effects.cs`, CE-1967 (a vehicle striking a man) | ⭐ the effect a bullet's shock rides — one kind, no new wire value |
| `DamageCalculationSystem` — the round's zone (`evt.BodyPart`), the face entered, that zone's armour, the penetration, the multiplier | `Combat/Systems/DamageCalculationSystem.cs:73-125` | ⭐ where the shock is DECIDED: every input is already in hand; today it publishes `Kinetic`, no effect |
| `HealthApplicationSystem` stores a non-Kinetic effect on the Health owner | `HealthApplicationSystem.cs:155-160` | unchanged — it already stores Impact's knockdown |
| `BodyZones` — per-class zones with per-face armour and multiplier (HL-4, HL-12), the Torso inheriting the platform's armour | `Physics/BodyParts/BodyZones.cs:145-170, 369-370` | ⭐ where the shock SECONDS live (per class, overridable per type) — and who wears a plate is already data |
| `ArmorModel.PenetrationChance` | `Combat/ArmorModel.cs:129` | "the armour took it" = the chance below one half |
| the fire gate reads only `IsStunned` | `AimAndFireExecutor.cs:774`, `FireAtPointExecutor.cs:309` | ⛔ a KNOCKED-DOWN man still fires today — the gap HS-5 closes |
| the move gate reads only `IsStunned` (pedestrians, animals) | `CarKinematicsSystem.cs:531` | ⛔ a knocked-down man still walks — same gap |
| the 3-D figure lies while knocked down | `Hrot.Look/People/Carriage.cs:96` | ✅ the look is already there |
| the hit is already a sense (`SensorChange.Hit`) and stress +0.25 | `RecentSenses`, `StressSystem` | ✅ the brain's reaction after he is up again needs nothing new |
| the wound's LASTING effect: leg ⇒ `WoundedSpeedFactor` (built, I-b); arm ⇒ aim (HL-7, open) | §7 I-b, hit-location HL-7 | the second half of the user's ask — HS-8 |

### 10.2 Classes

```mermaid
classDiagram
    class DamageCalculationSystem {
        <<existing, Muscle>>
        +Execute()
    }
    class HitShock {
        <<NEW, static rule>>
        +Of(zone, armourTook, damage, healthMax) float
    }
    class BodyZone {
        <<existing, data>>
        +Armour[5]
        +Multiplier
        +ShockSeconds NEW
        +ShockStoppedSeconds NEW
    }
    class DamageAssessedEvent {
        <<existing>>
        +Effect HitEffect
        +EffectSeconds
    }
    class HealthApplicationSystem {
        <<existing, Health owner>>
    }
    class EffectState {
        <<existing, unmanaged, replicated>>
        +KnockedDownUntil
        +StunnedUntil
    }
    class Effects {
        <<existing>>
        +Apply()
        +IsDown() NEW
    }
    class AimAndFireExecutor {
        <<existing>>
        fire gate: IsDown
    }
    class CarKinematicsSystem {
        <<existing>>
        move gate: IsDown
    }
    DamageCalculationSystem ..> HitShock : decides the seconds
    HitShock ..> BodyZone : reads
    DamageCalculationSystem --> DamageAssessedEvent : Effect = Impact
    DamageAssessedEvent --> HealthApplicationSystem
    HealthApplicationSystem --> EffectState : Effects.Apply
    AimAndFireExecutor ..> Effects : IsDown
    CarKinematicsSystem ..> Effects : IsDown
```
*What the picture shows that prose could not: ONE new rule class and two new data fields; everything else is an existing box, and the
knockdown travels the same road a vehicle's impact already does.*

### 10.3 Sequence — a regular's plate stops a rifle round

```mermaid
sequenceDiagram
    participant M as Muscle: DamageCalculationSystem
    participant H as HitShock
    participant O as Health owner: HealthApplicationSystem
    participant E as EffectState
    participant G as fire / move gates
    participant B as his brain
    M->>M: zone Torso, face Front, plate 14 mm vs the round's 8 mm
    M->>H: Of(Torso, armourTook=true, damage≈0)
    H-->>M: ShockStoppedSeconds (5 s)
    M->>O: DamageAssessedEvent(Effect=Impact, EffectSeconds=5, damage≈0)
    O->>E: KnockedDownUntil = now + 5 s
    G->>E: IsDown? yes — no round, no step, drawn lying
    B->>B: Hit sense, stress +0.25 (as today)
    Note over G,B: 5 s later: up again — his posture node picks his stance, the hit's fear keeps him low if fire goes on
```
*What it shows: the man's own brain is never paused — the gates hold his body while he is down, exactly as a stun does, so no behaviour
needs to know about hit shock.*

### 10.4 Modules — who runs it, every frame

```mermaid
graph TD
    CGF[Combat module - Muscle] --> DC[DamageCalculationSystem - per detonation]
    DC --> HS[HitShock.Of - NEW rule]
    HO[Health owner - Brain group] --> HA[HealthApplicationSystem - per DamageAssessedEvent]
    HA --> ES[EffectState - replicated, recorded]
    WD[Weapon dispatcher - every frame] --> FG[AimAndFire / FireAtPoint gate]
    KIN[CarKinematicsSystem - every frame] --> MG[move gate]
    LOOK[Hrot.Look Carriage - every frame] --> LIE[drawn lying]
    FG -.reads.-> ES
    MG -.reads.-> ES
    LIE -.reads.-> ES
```
*What it shows: every reader already runs every frame on every host that draws or simulates the man; the one new decision sits in the
system that already owns the hit — no host can lack it (shared by construction).*

### 10.5 Decisions — leans for the user

| # | question | ⭐ lean | rejected — one line each |
|---|---|---|---|
| **HS-1** | which effect | ⭐ `HitEffect.Impact` (lethal + knockdown), already stored and floored correctly | a new `Shock` kind: a second wire value for the same state · `Blunt`: its non-lethal floor would make bullets unable to kill |
| **HS-2** | where decided | ⭐ `DamageCalculationSystem`, beside the zone and armour it already resolves | the Health owner: it no longer knows the face and the penetration |
| **HS-3** | "the armour took it" | ⭐ the zone's armour on the face entered > 0 and `PenetrationChance` < 0.5 | a separate stop roll: the model already says how likely the round got through |
| **HS-4** | how long | ⭐ per ZONE, as data on `BodyZoneDto` (class profile, overridable per type — HL-12): `ShockSeconds` (round through) and `ShockStoppedSeconds` (armour took it). Starter: Head — 0 / 3 s (through ⇒ ×4 damage: usually dead or incapacitated anyway; helmet ⇒ dazed) · Torso — 8 s / 5 s · Arm — 2 s / 2 s · Leg — 4 s / 3 s | constants in code (a militia and a soldier would react alike — the armour data already tells them apart) |
| **HS-5** | what "down" stops | ⭐ ONE predicate `Effects.IsDown` = stunned OR knocked down, read by the two fire gates and the move gate | a separate check per behaviour: N copies of one rule |
| **HS-6** | variation | ⭐ deterministic ±30 % from the hit's own seed (shooter, round ordinal — the sequence the spread already uses), so replays repeat | a random roll: breaks deterministic replay |
| **HS-7** | after he is up | ⭐ nothing new: the Hit sense and +0.25 stress already drive cover, return fire or breaking; the knockdown leaves him PRONE and his posture node decides from there | a scripted "get up and run to cover": that is the posture's job |
| **HS-8** | the lasting wound | ⭐ unchanged now — leg speed is built (I-b); the ARM aim penalty (HL-7) is its own row, filed with this one | folding it in: a second feature in one slice |

⚠ What would change the leans: a scenario where a trained soldier must NOT drop when hit (an assault under fire) ⇒ a proficiency factor on
the seconds; the user wanting militia to differ beyond their (missing) armour ⇒ a temperament factor.

### 10.6 Slices, rails and scenarios *(R-4277 — the feature is DONE when its scenarios pass)*

| slice | what | rails |
|---|---|---|
| **HS-a** | `BodyZoneDto` fields + resolver; `HitShock.Of`; `DamageCalculationSystem` publishes Impact + seconds for a person part; `Effects.IsDown` at the three gates | `HitShockTests`: a plate-stopped torso round ⇒ knocked down 5 s ± 30 %, health unchanged · an unarmoured torso round ⇒ 8 s and the damage · a leg ⇒ 4 s · a vehicle part ⇒ no shock · a second hit extends, never shortens · down ⇒ no round fired, no step · deterministic: the same hit, the same seconds. Run under `HROT_PARALLEL_SIM=1 HROT_READ_CHECK=1` |

| scenario (new, `checks.json` + `golden`) | what happens · how to judge it |
|---|---|
| `hs-plate-knockdown` | a Regular with a plate on open ground is hit in the torso by a lone rifleman · ⭐ he is down (knocked down) within 0.1 s of the hit, fires NO round for the next 3 s, fires again within 15 s, health ≥ 90 % |
| `hs-militia-torso` | the same shot at a militiaman (no vest) · ⭐ down within 0.1 s, no round for 5 s, his health below the wounded line, and he moves slower afterwards |
| `hs-leg-hit` | a leg hit · ⭐ down, then moves at most `WoundedSpeedFactor` × his speed |

### 10.7 As built *(`2026-12-15`, behaviors, `CE-2571`)* — matches §10.2–§10.4

| piece | where | note |
|---|---|---|
| the rule | `Fdp.Toolkits/Combat/HitShock.cs` — `Seconds`, `ArmourTook` (`PenetrationChance` < 0.5), `SeedOf` / `Unit` (an integer hash, no `Random`) | HS-3, HS-6 |
| the data | `BodyZoneDto.ShockSeconds` / `ShockStoppedSeconds` → `ResolvedZone`; the engine's person zones and `bodies.json`'s two Person profiles carry HS-4's starters; a type overrides per zone (HL-12) | HS-4 |
| the decision | `DamageCalculationSystem`: a Kinetic round with a penetration on a PERSON part ⇒ `HitEffect.Impact` + the seconds | HS-1, HS-2 |
| the gate | `Effects.IsDown` (stunned OR knocked down) in `AimAndFireExecutor`, `FireAtPointExecutor`, `CarKinematicsSystem`; ➕ the three readers that spelled it out by hand (`CrowdSystem`, `BatonChargeBehavior`, `HoldTheLineBehavior`) and `RestlessSystem` now call it | HS-5 — one rule. ➕ `CE-3810` (`2026-12-23`): the mover's stuck watchdog (`NavigationExecutionSystem`) calls it too — a man down keeps his move and goes on when he gets up (📌 two walks to cover failed `FailedBlocked` while he lay) |
| ➕ he LIES | `LogicalStance.Of` ⇒ Prone while knocked down (eye, aim, hit boxes and the mover follow the lying body the figure already draws) | ➕ not in the design: the logical stance must agree with the drawn one (the CE-2318 rule for a man down) |

Rails: `BodyPartDamageTests.CE2571_ARoundOnAPerson_KnocksHimDown_ByTheZone_AndByWhetherTheArmourTookIt` (red-proved: the shock dropped from
the damage step ⇒ red) · `HealthApplicationSystemTests.CE3219_ABluntHit_…` extended (IsDown, Prone while down). ⚠ Data note: the Soldier
profile's vest is 5 mm and a rifle round's penetration is 5 mm ⇒ a 5.56 round is near the "armour took it" line; a real rifle PLATE needs its
own number per type (a tuning item, not a code one). ⏳ The three §10.6 scenarios are still to be written.


### 10.8 As built — a BLAST throws the men near it down *(`2026-12-30`, backend, `CE-3930`; unreal-ig's [note](blueprints/batches/NOTE_UnrealIg_To_Backend_Blast_Knockdown.md); 🔒 user: *"a blast pushes the men near it down for a few seconds, through the same `HitEffect.Push`"*)*

```mermaid
sequenceDiagram
  participant D as DetonationNotification
  participant A as AreaEffectSystem.Assess
  participant H as Health owner (Effects.Apply)
  D->>A: a LETHAL burst (kinetic, explosive)
  Note over A: every person within the knockdown ring, before the damage reach
  A->>H: DamageAssessed Push, seconds = max(5.0, KnockdownSeconds x (1 - d / ring))
  A->>H: DamageAssessed Stun, seconds = knockdown + 2.6 (unsteady)
  H->>H: KnockedDownUntil, StunnedUntil (the ONE rule)
```
*What the picture shows that prose hid: the blast adds NO new state and no new writer — two ordinary effects from the one place a burst assesses a person, read by the
existing gate (`Effects.IsDown`) and drawn by the IG from `KnockedDownUntil` (the fall, then "Getting Up — shocked" landing on its 5.0 s mark).*

| ⭐ rule, as built | where |
|---|---|
| ⭐ the ring: `WarheadDto.KnockdownRadiusM`, 0 ⇒ 2 × `BlastInjuryRadiusM` (the burst's near-miss ring, CE-4584); a person only, not hidden in a hull | `AreaEffectSystem.Knockdown` |
| ⭐ the seconds: `WarheadDto.KnockdownSeconds` (0 ⇒ 9 s) falling off with distance, ⛔ never under `ShockRiseSeconds` 5.0 — the knockdown INCLUDES the rise (the IG's ask G) | same |
| ⭐ then UNSTEADY: the existing stun for `UnsteadySeconds` 2.6 past the knockdown (no aimed fire, no move) | same |
| ⛔ a non-lethal warhead keeps its own effect (a stun burst stuns, gas irritates); pure geometry, no draw ⇒ a replay repeats it | same |

⭐ **And the ROUND hit shock — DECIDED, 🔒 user `2026-12-30`: *"yes, floor head torso leg, keep arm"*** (`CE-3931`). A zone shock of **3 s or more THROWS him
down** (`HitShock.ThrowsDownFromSeconds`: head, torso, leg in the starters) ⇒ never under the 5.0 s rise, then the same 2.6 s unsteady stun; a shorter one (the
arm's 2 s) stays a **stagger** with its own seconds and no stun (the IG's ask H). HS-4's numbers themselves are unchanged — the floor is a rule over them.
⛔ SUPERSEDED: *"not changed, put to the user"*.

## ⛔ HISTORY
*(nothing superseded in §10 yet)*

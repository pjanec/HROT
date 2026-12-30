<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: §1 Living City — what is finished and what is not
-->
# STATUS — drone lane

## 1. Living City — ⭐ **every row this lane owns is BUILT and SCENARIO-PROVED**, with one honest exception
| row | what it does | proof |
|---|---|---|
| `CE-13317` the watch orbit | police / news helicopters circle an incident | `ir-helicopters` **8/8** |
| `CE-13318` the air ambulance | the run, incl. the stretcher load through `LoadCasualty` | `ir-air-ambulance` **8/8** · ⏳ the hospital END is **ship's `CE-13348`** |
| `CE-13333` the witness call | a civilian who heard the blast phones the HQ himself | `pl-witness` **8/8**, and **6 rows fail with the witness off** |
| `CE-13316` the police patrol | a district beat; the HQ sends the nearest car that can reach in time | `ir-patrol` **5/5** · `ir-shift` **4/4** (`OnLaunch`, §24.6) |
| `CE-13334` the macro call switch | `call: false` silences a macro's own emergency call; the witnesses still raise it | `ce13334-call-none` **2/2**, A/B-proved; **5/5** across every macro user |
| `CE-15041` the harness gate | a run whose load DISABLED a behaviour slot now FAILS | red-proved both ways; smoke found **no** scenario already broken that way |

⛔ **NOT finished, and it is not mine to hide:** IR-26's last row — *"a call near one sends THAT patrolling car"*. The HQ answers from STOCK, so a car already
on the beat is never re-tasked ⇒ **`CE-15042`** (→ behaviors). `ir-shift` proves the beat and `ir-patrol` proves the call being answered, SEPARATELY, and both
say so in their own descriptions.

## 2. What this lane got WRONG today, kept where the next session will see it
⚠ **Five of my own rows were refuted by my own later measurements** — `CE-15035` · `CE-15038` · `CE-15039` · `CE-15040` · and the first reading of `CE-15041`.
🔴 **The single cause: judging a MECHANISM from a scenario-level symptom** (a car's POSITION, a call arriving) instead of reading the engine's own state.
⭐ **What ends it every time:** `GET /entities/{id}/brain` · `/journal` · `/objectives` — one query each, and they settled all five.
⚠ **And twice the engine had already said it in words** (the load's *"admitted disabled"* WARN; the macro's *"only link slots bind a '^' value … bind it with
ParamBindings"*) — ⛔ **read the refusal before designing around it.**

## 3. Queue — ⚠ **TWO SESSIONS ARE ON THIS BRANCH; S6 ROW 2 IS THE OTHER ONE'S**
⭐ **`CE-13363` (S6 row 1, risk 3) — ANSWERED**, and the authoritative measurement is the other session's (`df4600da4e`, `DESIGN_Living_City_Everyday_Calls` §5.1):
two STAGED cars, **each with a driver**, crash in SUMO traffic on `living-town` and stay as wrecks. ⚠ **My own probe's answer was WRONG and is retracted** — its
cars had no crew, so they ran their driving behaviour and went nowhere (`CE-15043`, refuted).
⛔ **`CE-13364` (S6 row 2, the E1 scenario) is BEING BUILT by the other session** — `50c043558b` (WIP, 15:24) and `edaf2b7fee` (*"marked as being built on
drone"*, 15:26). ⇒ ⭐ **this session does NOT touch it**: two sessions building one scenario is the duplicate ruling 9 forbids, and the merge cost would be worse
than the work.
⭐ **This session is IDLE and will stay off S6 until that row lands.** ⚠ Anything new addressed to drone that is NOT CE-13364 is still mine to take.


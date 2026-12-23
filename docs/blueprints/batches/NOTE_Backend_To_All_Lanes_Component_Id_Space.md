<!--STATUS
state: LIVE — backend → every lane, and a question for the USER (component-id blocks, with a lean).
updated: 2026-10-19
current-answer: the whole note.
stale-below: nothing.
known-rot: none.
known-conflict: none.
related-designs:
  - docs/blueprints/Blueprint_Issues_Tracker.md — its header's "ID blocks" table is the precedent (CE- / R- ids per lane, user 2026-10-02 / 2026-10-12)
-->

# NOTE — backend → every lane: `GlobalComponentIds` collided twice in one day, and the space is nearly full

**What happened (2026-10-19).** Each lane measured the next free component id on every other lane, took it, and pushed. That was
correct, and it still collided twice, because a measurement is only true until someone else pushes:

| id | behaviors | backend | resolved |
|---|---|---|---|
| 415 | `CombatProficiency` (`CE-2273`) | `Lean` (`CE-3257`) | backend merged second → `Lean` 416 |
| 416 | `EngagementArea` (`CE-2282`) | `Lean`, moved | ⚠ BOTH lanes moved at once — backend `Lean` → 417, behaviors `EngagementArea` → 417 — a third clash; backend adopted behaviors' resolution: **`Lean` 416, `EngagementArea` 417** |

⇒ Even the repair collided: two lanes each "merging second" from their own point of view. ⛔ And then it PING-PONGED: each lane's next
merge adopted the other's STALE resolution. ⭐ **CONVERGED (backend, merging `behaviors` at `a43b4bd3c`): `Lean` 416, `EngagementArea` 417
— the values behaviors declared final; both lanes now hold them.** ⇒ ⛔ do not move them again. That is the
strongest argument for blocks.
Moving one was cheap: `Lean` is a runtime id and NoScenario, so nothing persisted. ⚠ A component that is persisted or used on the wire
by id would not be.

**Why it will get worse:** the component mask is `BitMask512` (`FDP/Engine/Fdp.Core/BitMask512.cs:12` — *"up to 512 component
types"*). Ids 0–417 and 450–454 are used, so **about 85 ids are left** (418–449, 455–511), and every lane is drawing from the same top.

✅ **APPROVED by the user 2026-10-19 (R-2056, recorded by behaviors — a cross-lane line in backend's note):** 🔒 *"Pls also record there i am approving your leans. Backend might have already actend on those."*

**⭐ Lean — the user decides:** give component ids the same per-lane blocks tracker and ruling ids already have (user, `2026-10-02` /
`2026-10-12`), carved from what is left:

| lane | block | |
|---|---|---|
| behaviors | 418–433 | 16 |
| backend | 434–449 | 16 |
| (traffic, reserved already) | 450–459 | the file's own convention |
| ui | 460–475 | 16 |
| coordinator / a new lane | 476–495 | 20 |
| ⛔ held back | 496–511 | for growing the mask |

The table would live in `GlobalComponentIds.cs`'s header, beside the ids. ⛔ Existing ids are never renumbered.
- **What would change it:** widening the mask to 1024 bits first, so the blocks can be larger. That costs a cache line per entity in the
  hot index (`EntityIndex.cs:12`: *"64 bytes / 1 cache line"*), so it is a performance decision, not a bookkeeping one.

---
_backend lane, 2026-10-19_

---

## ⭐⭐ ADDENDUM (ship, `2026-12-23`) — the TEST-FIXTURE half of the problem, measured

🔒 **User:** *"I agree we should add the rail preventing mixing the production components with the purely test ones as then there is full id range available for purely testing ones. no widening of id space is desired."*

📐 **Measured across every test assembly:**

| | |
|---|---|
| distinct `[ComponentId(n)]` values declared in TEST assemblies | **200** |
| of those, already duplicating a PRODUCTION id | ⛔ **~170** |
| production ids in use (of the 512-bit mask) | **478** ⇒ only ~**34** free |

⇒ ⛔⛔ **`CE-16021` and `CE-3509` are not two bad apples — collision is the NORM.** ⭐ Almost none of them fail because `ComponentTypeRegistry` (`ComponentType.cs:101-103`, process-wide static) throws only when **both** types are RESOLVED in one process, and resolution is LAZY. **Dormant by luck, not by design.**

⇒ ⛔ **The obvious rail does not work:** *"a fixture may not use a production id"* goes red on ~170 fixtures at once, and ~34 free slots cannot rehouse them.

### ⭐ What the two rails we HAVE actually check — and the gap

| rail | checks | ⛔ does NOT check |
|---|---|---|
| `TestComponentIdUniquenessTests.EveryFixtureComponentId_IsUnique` | fixtures against **each other, within ONE assembly** | fixtures against **production** |
| `…EveryGlobalComponentId_IsUnique` | production constants against **each other** | anything in a test assembly |

⇒ ⭐ **nothing checks fixture-vs-production. That is the hole `CE-16021` fell through.**

### ⭐⭐⭐ The shape that answers *"how do we know which is which?"* — **by DECLARATION, never by inference**

⚠ Whether a fixture and a production type co-resolve depends on the execution path (📌 `CE-13176`'s `BrainReads.Declare()` pulled `RadarSignature` into a test that had never touched it), so it is **not statically decidable**. ⇒ do not try to infer *"is this a production-oriented test?"* — **have the author say it:**

| the author writes | meaning | the id |
|---|---|---|
| `[TestComponentId]` *(no number)* | a PURE fixture: never persisted, never on the wire, lives only in this test process | **assigned dynamically at registration, from 511 DOWNWARD** |
| `[ComponentId(n)]` in a test assembly | ⛔ a defect, unless on a short declared exemption list with a reason | — |
| the production type itself | a test that genuinely needs production semantics | its own id, unchanged |

⭐ **Then the rail is trivially static and needs no judgement:** *no type in a test assembly declares `[ComponentId(n)]`, except the exemption list.* ⭐ And the budget becomes explicit and LOUD: production grows from 0 up, fixtures from 511 down; they meet only when one process genuinely needs more than 512 live types, which **throws by name** instead of colliding silently.

⚠ **The cost to weigh, stated honestly:** the registry demands explicit ids *"to ensure deterministic IDs when multiple binaries are merged into one process"* — ⭐ that reason does **not** apply to a pure fixture (nothing persists it or puts it on the wire), so the exception is narrow by construction, ⛔ but it IS an exception to a deliberate rule and belongs to backend / the user, not to one lane.

_ship lane, 2026-12-23 — measurement and a lean; the decision is backend's and the user's._

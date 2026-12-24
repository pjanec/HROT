<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 (newest first)
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — §3: a row needing a decision is SKIPPED here, never guessed
  - ../../designs/naval/DESIGN_Shipboard_Aviation.md — §10 the runway EQS on a moving deck; the rows below are its slice B
  - ../../designs/air-attack/DESIGN_Airfields_And_Runways.md — §13 / R-4431 OWNS the runway as a terrain feature and its EQS
-->
# DECISIONS — aero lane (newest first)

## 1. `CE-14014` / `CE-14015` — a runway EQS answer cannot say WHICH runway it is, and `EqsResult` is full. Overload a field, widen the struct, or fix it on the asker's side?  — ✅ **DECIDED `2026-12-24` (user): *"Leave as built"*** (option A)

**Status: SKIPPED — needs a decision (PROTOCOL §3). Measured `2026-12-24`. ⚠ AMENDED the same day — see "What later measurement changed" below: CE-14014 turned out to be LATENT, so this decision is now really about CE-14015 alone.**

### The defects (both real, both pre-existing in the terrain code — a deck merely exposes them)

| | measured |
|---|---|
| **CE-14014** | `RunwayUsableTest.IsEndOf` identifies a runway by **exact float equality** on a world position (`p == EqsRunway.Flat(r.A)`). It matches nothing the moment the threshold is computed twice from a pose — silently, so a **CLOSED runway reads as usable** |
| **CE-14015** | `ParkingSpotsGenerator` finds the named runway by **distance from a context point** (`TerrainRunway.MatchDistance`, metres). The brain asks `FindRunways`, keeps a threshold, then asks `FindParkingSpots` with it — a sailing deck has moved **16 m** in a 2 s gap at 8 m/s. ⚠ It can also match the WRONG runway today when two thresholds are within `MatchDistance` |

### 🔴 Why the fix I wrote into the design is WRONG

Shipboard Aviation §10.4 says *"`EqsRunway.Result` sets `EntityId = 0` … that field is free, and it is exactly where the carrier's id goes."*
📐 **Measured, it is not free:** `AliveFilterTest.cs:29` does `new Entity((ulong)candidate.EntityId)` and `FactionFilterTest.cs:32` the same.
**0 is the documented "positional candidate, not an entity" value** (`EqsResult`'s own comment) and the runway templates depend on it. A non-zero
ordinal there would make any template that composes those filters resolve a bogus entity. ⇒ **do not put a runway id in `EntityId`.**

📐 **And there is no spare field.** `EqsResult` is pinned at **32 bytes** and its last two padding bytes are already spent:
`Stance` (CE-3135) and `Kind` (CE-3158) took one each, and `SignatureToken` (CE-3283) took *"the struct's LAST two padding bytes, so it stays
32 bytes (**the layout rails pin it**)"*.

### The three options

| # | option | cost | risk |
|---|---|---|---|
| **A** | ⭐ **Tolerant match + fix CE-14015 on the ASKER's side.** `IsEndOf` compares within `TerrainRunway.MatchDistance` instead of exact equality; the brain re-asks both queries **in one solve**, or keeps the frame id in its own blackboard rather than in the answer | ⭐ **smallest** — no struct change, no wire change, no new field | ⚠ two askers with thresholds closer than `MatchDistance` still confuse; the asker must be disciplined about re-asking |
| **B** | **Overload `SignatureToken` for runway templates only** (a runway answer never carries an acoustic signature) — a runway ordinal, 0 = none | small, uses an existing field, and CE-3283 is the precedent for exactly this trick | ⛔ a NAMED field meaning two things by template — the kind of thing that reads as right and rots. Needs a ruling, not a quiet reuse |
| **C** | **Widen `EqsResult` past 32 bytes** with a proper `byte Runway` | honest and readable | ⛔ it is an `[InlineArray(16)]` in a hot per-brain cognitive buffer, **and the layout rails pin the size** — a performance decision (R-2084), not bookkeeping |

### ⭐ Lean: **A**, and B/C only if A is measured insufficient

A fixes CE-14014 outright (the exact-equality bug is indefensible on its own merits, carrier or no carrier) and costs nothing. CE-14015 is
genuinely an **asker** problem: a world-position handle to a thing that moves is wrong however it is carried, and the answer-side id only hides it
for one solve. ⛔ I will not take B silently — overloading a named field is precisely the sort of thing this ledger exists to stop.

**What would change the lean:** if slice B's framed runway turns out to need the frame identity in the ANSWER for something other than re-asking
(the editor's warnings, a cross-node read), then C — not B, because by then the field would be load-bearing and deserves its own name.

**Not blocked by this:** `CE-14016` (the usable test blind on a deck) and `CE-14017` (`SpotClearTest.Steep` measuring the seabed under a deck) are
independent and are being built.

---

## ⚠ What later measurement changed *(`2026-12-24`, after the framed runway was built)*

📐 **CE-14014 is LATENT, not live.** `RunwayEndsGenerator` emits `table[i].A` and `RunwayUsableTest` now reads `table[k].A` — **the same posed
object in the same solve**, so the exact-equality match holds by construction; `FramePoses` refills only when a stamp moved, which does not happen
between a generator and its filters. ⇒ the "fragile" framing in Shipboard Aviation §10.3 ① overstated it (now corrected there, §22.2).

⇒ 🔒 **This decision is now about CE-14015 alone** — a world-position handle to a thing that MOVES, held **across** solves. ⭐ That strengthens the
lean for **A**: the fix belongs on the asker's side, and no answer-side id would cure a handle held across a tick anyway. ⛔ It also removes most of
the argument for **B** and **C**, since the cost they were buying (a reliable in-answer identity) now has only one claimant.

---

## ⭐⭐ `2026-12-24` — a FEATURE now depends on this decision

📐 **CE-14011 (wind over deck) is half-blocked by it.** `Airfields.IntoWind`'s four call sites split: the motion node has the `TerrainRunway` and
could read `r.Frame`, but **the brain** (`ReturnToBaseBehavior.cs:234`, `AirfieldUse.cs:152`) has only the thresholds **from an EQS answer** — and an
answer does not say which frame a threshold belongs to. ⛔ The brain NAMES the end through the claim, so the motion node's half alone would change
nothing for a carrier.

⇒ 🔒 **This is no longer only about correctness in the abstract: a carrier cannot launch into her own deck wind until an EQS answer can say whose
deck a threshold is.** ⭐ The lean is unchanged (**A** — the asker's side), and A covers it: the brain can re-ask in one solve, or hold the frame id
in its own blackboard, since it is the brain that keeps the handle across ticks in the first place.


## ✅ DECIDED `2026-12-24` — §1, by the user

> 🔒 **User, verbatim:** *"Leave as built"*

⇒ **Option A stands: a saved `HomeRunway` may name a ship, and nothing special is done about it.** ⭐ What that means in practice, measured:

| | |
|---|---|
| ⭐ an aircraft **born on her deck** keeps her as its home | ⇒ it launches from her and **returns to her unprompted** once its move completes — proven end to end by `nv-carrier-jet-round-trip` |
| ⭐ the home is **re-anchored every tick** against her live pose (`AirfieldUse.RunwayOf` → `Airfields.ReAnchor`, written back by `CE-14025`) | ⇒ the saved value is a HINT, never a stale truth; it found her across a full 7 km sortie |
| ⭐ nothing is added to make a ship's home "special" | ⛔ no new component, no save-time rewrite, no class check — the frame machinery already carries it |

⇒ ⭐ **`CE-14011` (wind over deck) is UNBLOCKED.**

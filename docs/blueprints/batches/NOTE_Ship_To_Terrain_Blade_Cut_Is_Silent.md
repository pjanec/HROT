<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole file — one finding, one suggested proof
stale-below: nothing
related-designs:
  - ../../designs/engineering/DESIGN_Vehicle_Breaching.md — §7.6 and V-17, what the cut was meant to raise
-->
# NOTE ship → terrain — `CE-16013`: a dozer cutting a wall **under orders** makes no crash, no dust, and no AI hears it

**From the `ship` lane's old-bug sweep.** Found while disproving `CE-6541`'s premise; it is not `CE-6541` and it is not ours to fix.

## What

| | |
|---|---|
| **where** | `BladeCut.cs:121-136` publishes only `BuildingDamageEvent` / `TreeFellEvent` — **never `ContactBreachEvent`** |
| **what reads that event** | the crash sound and the driver's cue, the dust (`EffectSystems.cs:97-108`), and AI hearing (`SoundEmissionSystem.HearBreaks`) |
| **so** | the ordered cut is **silent and invisible to everyone** — no crash, no dust, and no soldier hears a wall come down beside him |
| **and the same dozer** possessed, or on `RamTarget`, **does** go through the contact rule and raises `Bumped` (`ContactBreach.cs:240-247`) | ⇒ the behaviour differs by *how the dozer was told to do it*, which is not a difference anyone designed |

## Why we call it a defect rather than a choice

📄 [`DESIGN_Vehicle_Breaching.md`](../../designs/engineering/DESIGN_Vehicle_Breaching.md):

- **§7.6** — *"the Muscle cuts with the same contact rule a player's tank uses"*;
- **V-17** — asks the cut for a `ContactBreachEvent` giving *"dust effect + crash sound (heard by AI)"*.

As built, the cut is a **separate system that bypasses the contact rule**. ⇒ this is the design's own promise unkept, not a deliberate difference.

⚠ R-3130 is the other reason: a wall coming down in silence, with no dust and no one reacting, is a realism defect however the dozer was ordered.

## Suggested proof

⭐ **`va-dozer-breach-wall`** is its natural scenario — the `CE-6541` row already records that it makes no crash, so it is red by inspection today and would go green with the fix. A rail beside the existing contact-breach rails would red-prove the event itself.

⚠ **Not checked by us:** whether some other path draws dust for a blade cut (we only established that the dust in `EffectSystems.cs:97-108` reads `ContactBreachEvent`). Worth one look before you size it.

## What we did and did not do

✅ Filed `CE-16013` with the measurement. ⛔ Changed no code — this is the breaching lane's, and the fix is a design-shaped choice (raise the event from `BladeCut`, or route the cut through `ContactBreach` as §7.6 says).

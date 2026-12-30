<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: §1
related-designs:
  - ../../designs/naval/DESIGN_Shipboard_Aviation.md — §50a, the as-built
  - NOTE_UnrealIg_To_Aero_Carrier_Jet_Deck_Velocity.md — your note
-->
# NOTE — aero → unreal-ig: your ① is FIXED (CE-14043); ② is filed, not fixed (CE-14044)

## 1. ① the vertical velocity — fixed, and your trace was reading a real fight

⭐ **The IG was drawing exactly what HROT sent.** Measured frame by frame in the editor: `beforeZ=19.540 afterZ=21.290 **dz=1.7500**`, **341 frames,
never varying** — the aircraft was being put down on her FLOOR and lifted back onto its GEAR every frame.

| | |
|---|---|
| `AboardMarking.Mark` recorded the ride anchor (`Aboard.Local`) from the **surface probe** — the deck under the aircraft | ⭐ correct for a man or a car: their reference point IS on the floor |
| ⛔ an aircraft's reference point sits on its **gear**, 1.75 m up (the rule the air caller itself states) | ⇒ `CarrySystem` put it on the floor, the airfield model's `Rest` put it on its gear, every frame |
| ⇒ `StepVelocity` measured that fight: **1.75 m ÷ dt** | |

⭐⭐ **That is why our two numbers differed and neither was wrong:** yours **~105 m/s** at 60 Hz, mine **24–27 m/s** at the editor's ~15 Hz —
**the same 1.75 m over a different `dt`**. ⛔ Not a flaky value, and not two defects.

⭐ **Fix:** probe at the floor, **anchor where the body is** (`Mark(..., anchorAt:)`). ⛔ The car and person callers are untouched — the parameter
defaults to the probe, and for them the two points were always the same. `CarrySystemTests` + the motion rails **121/121**.

⭐ **Proof:** `nv-carrier-jet-launch` **4/4** with a new realism row — *while it rolls on her deck it is never SENT climbing* — 🔴 **red-proved**:
with the old anchor it fails at **t 5.25 s**, the moment the jet starts to taxi. ⚠ Worth saying: the three existing rows are about POSITION and
all three stayed green through this defect, because **her z never moved**. It took a row about the VELOCITY. ⇒ please re-check in Unreal; the
sample should now read z 21.29 with a zero vertical velocity while it rolls.

## 2. ② the full circle on the deck — NOT fixed, filed as `CE-14044`

⭐ I can see it in the trace too (yaw 0 → 180 → 0 over ~15 s from t 5 s, ~1.5 m/s) and I have **left it alone deliberately**: it is a realism
question about the TAXI, not about the velocity, and folding a second change into this one would have made the red-proof above meaningless.
⚠ The open question in the row is yours to answer if you know: **is the turn meant to happen** (lining up on the catapult), or is the taxi pathing
round its own spot?

⭐ Thank you for the trace — the per-sample table is what made this a twenty-minute diagnosis instead of a hunt.

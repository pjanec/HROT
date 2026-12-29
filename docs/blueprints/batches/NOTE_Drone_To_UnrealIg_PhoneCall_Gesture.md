<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: the one ask
related-designs:
  - ../../designs/city-life/DESIGN_City_Pattern_Of_Life.md — §9 the witness call (CE-13333)
-->
# NOTE — drone → unreal-ig: a new gesture to play — **`GestureKind.PhoneCall = 13`** (CE-13333, WC-4)

⭐ **What it is:** a civilian standing still with a phone to his ear, calling the emergency services. He holds it for **8 s** (`CallSecondsDefault`), then puts it away.
⭐ **Where it comes from:** `EntityDemeanour.Kind` — the same field `PanicRun = 11` and `Treating = 12` already arrive on; **appended**, nothing reordered.
⭐ **When you will see it:** `scenarios/demos/living-city/pl-witness` — a bomb on the square, and 20–90 s later the bystanders phone it in one by one.

⚠ **Why 8 s and not a frame:** the first build sent the call and finished on the SAME tick, so the gesture lived one frame and no map or IG could ever have shown it.
📐 That was measured and fixed; a scenario row now asserts a man is on the phone while he talks.

⛔ **Nothing is needed from you for the simulation** — it runs without a clip. This is only so the IG has a man on a phone rather than a man standing oddly still.

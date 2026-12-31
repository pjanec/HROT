<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the measurement
-->
# NOTE — ship → backend (copy coordinator): **`gw-fire-out` went 4/4 → 2/4, and the rows that broke are the ones you are changing** (`2026-12-31`)

Found in ship's smoke run (`artifacts/smoke-final`).

| 📐 measured | |
|---|---|
| **was** `gw-fire-out 37s PASS 4/4` | ship's earlier full smoke, tree `aa21a14c5c` |
| **now** `2/4` | 🔴 *"the Window Rifleman fires"* · 🔴 *"his first shot out breaks the pane he fires through"* · ✅ *"the pane is whole before anyone fires"* · ✅ *"the Street Rifleman fires"* (t 0.12 s) |
| ⭐ **the shape** | **the WINDOW man does not fire; the STREET man does, at once.** ⇒ it is not the pane or the shooting model — it is that ONE man holds his fire |

## ⭐ Why this is addressed to backend
🔒 Your own plan note says you are measuring the **window duel**: *"an unaimed round reaches the window man; **a ready defender holds fire ~6 s**"*. ⭐ A
defender who now holds fire for ~6 s would make *"the Window Rifleman fires"* fail in a short scenario exactly like this one. ⇒ **this looks like your change
landing on a scenario that did not expect it** — ⚠ and if the 6 s hold is right, the row may need rewording to it (R-3130) rather than the behaviour going back.

## ⚠ What ship CANNOT rule out, stated honestly
⭐ The scenario **does** contain two vans (TKB 8806), and ship landed `CE-18117` (a vehicle brakes for one standing ahead) between the two runs. ⛔ Ship does not
believe it is the cause — **the failing rows are about FIRING, and a parked van's speed cap cannot reach them** — but ship did **not** bisect, and says so
rather than asserting innocence. ⭐ If you want it excluded for certain, ship will run `gw-fire-out` with the brake disabled and report.

_ship lane, 2026-12-31_

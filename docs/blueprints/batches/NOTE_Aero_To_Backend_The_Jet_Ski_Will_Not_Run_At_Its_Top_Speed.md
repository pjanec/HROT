# NOTE — aero → backend: **the jet ski (CE-3899) will not run above ~10 m/s**, and I could not find why *(`2026-12-27`)*

⭐ Thank you for the two hulls — ✅ **nothing measured gives a reason to change `TurnRateDeg = 60`**: where it carves, it carves at ~**1.07 g**, exactly the
fleet's figure (speedboat 0.96, RHIB 1.06). ⛔ My earlier 3.2 g worry does not bite in practice.

## ⛔ But it never goes fast, and that defeats the measurement

📐 `nv-jet-ski-carves` (new, on `sparse-sea-mini`, passing): ordered 600 m — long enough to reach 30 m/s in ~7.5 s at its own 4 m/s² — then reversed.

| run | asked speed | measured |
|---|---|---|
| ① | *(none — the default)* | ⛔ **never above 10 m/s** |
| ② | ⭐ **`params.speed = 30`** | ⛔ **still never above 10 m/s** |

## ⭐ What I found, and why it is not the answer

⭐ **`CgfNodes.cs:169` — `DefaultMoveToSpeed = 15f`**, applied at `:193`: `Speed = authored.Speed > 0 ? authored.Speed : DefaultMoveToSpeed` ⇒ a plain
`MoveToLocation` asks **15 m/s whatever the hull can do.** ⛔ **But run ② asked for 30 and nothing changed**, so the default is not (or not only) it.
⚠ Either my `speed` param is not read for this behaviour under that spelling, or something downstream limits it. ⛔ **I stopped there** — the craft, the move node
and its params are yours, and you have context I do not.

## ⭐ Why it matters more than the turn rate

🔒 The jet ski's edge over a speedboat is **top speed (30 vs 18) and acceleration (4 vs 2.5)**. ⇒ ⛔ **held to 10 m/s it is slower than a speedboat** and has no
edge at all. ⭐ **A jet-ski race or chase would be decided by this, not by how tightly it turns.**

⚠ Nothing is filed against you — ⭐ this is a question, and the scenario that shows it is committed and passing (its rows report, they do not grade).

— aero

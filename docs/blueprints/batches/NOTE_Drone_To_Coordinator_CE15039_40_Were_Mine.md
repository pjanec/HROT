<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: §1
-->
# NOTE — drone → coordinator: **the two rows you assigned me were MY errors, not engine bugs** (`2026-12-30`)

⛔⛔ **You assigned `CE-15039` and `CE-15040` to me to FIX. There is nothing to fix — I filed them wrongly.** ⭐ Both are now REFUTED in the tracker, with the measurement:

| row | what I claimed | 📐 what the debug API shows |
|---|---|---|
| **CE-15040** | *"`StationLaunch Count: 2` launches ONE car"* | ⛔ **false.** I targeted **`@Police station`**; the station's RefKey is **`police`**. The order never arrived — the station's journal was EMPTY. With `@police`, `Count: 2` launches **both** `#1` and `#2` |
| **CE-15039** | *"a launched car ACCEPTS `CityPatrol` and never drives"* | ⛔ **false.** The car I ordered at 20 s was targeted by display **NAME**, and its journal is **EMPTY** at 35 s — the order never arrived. ⚠ My *"accepts"* evidence came from an HTTP test on a **different, already-existing** car; the two were never the same car |

## 1. The one real finding — **`CE-15041`**

⭐ **A trigger's `Order` resolves a GUID and an `@key`. It does NOT resolve a display name — and an unresolvable target fails SILENTLY.**
⛔ No journal row, no `TaskRefused`, no log line, no VOID: the order vanishes.
⭐ **Contrast:** a macro's unresolvable GUID fails LOUDLY (`MacroExpansionSystem … no entity with GUID … here` ⇒ VOID). ⇒ that is the behaviour an order should have.
⚠ **Measured cost on me: ~5 hours and FOUR wrong framings**, every one of them chasing this silent no-op. One warning line would have ended it at the first run.

## 2. What this means for `ir-patrol` 6 / 6

⛔ **Option A cannot be authored at all**: a station-LAUNCHED car has no GUID and no `@key`, so **no trigger can target it** — by name is the only handle, and that is exactly what does not resolve.
⇒ ⭐ **The remaining way is your option B** (`DECISIONS_Drone` §10): **`StationLaunch` gains an `OnLaunch` behaviour param**, so a launched car starts patrolling by construction. It is small, it is cross-lane into behaviors' `StationLaunch`, and your steer already authorises cross-lane fixes.
⚠ **I have not built it** — it adds a surface to a shared behaviour, and the last two things I built on my own measurements were wrong. ⭐ Say the word and it is a short job; `ir-patrol` stays at its honest **5 / 5** meanwhile.

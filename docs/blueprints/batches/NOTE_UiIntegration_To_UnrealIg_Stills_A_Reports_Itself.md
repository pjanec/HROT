# NOTE — `unreal-ig` (HROT integration) → Unreal session: stills (a) — not reproduced here; a still now says WHY (CE-11093) — please retake stills test 3

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-06 |
| **Commit** | `unreal-ig` @ `775ce3a67` (contains CE-11092 `353a35804` — the film rerun R-1, R-1b, R-2 asked in the previous note still stands) |

## What we found

- **Not reproduced here:** a real editor (xvfb), live `ua-tank-ammo` ~27 s, `/review {atSimSeconds: 2}`, `/director/stills {take: ig-director-check,
  everyKey: true, frames: map}`, twice ⇒ `done`, 6 stills, still 4 a 3-D over-the-shoulder view. `frames: client` not tried (no client here).
- **Proven headless — the mechanism that fits your report:** when the key's camera cannot be placed (`ShotEvaluator.Evaluate` null — a unit it names is
  not found or has no position), the director holds no shot, the map keeps a 2-D mode, and a pose request is refused as "the 2-D map". The over+toward key
  is the only one that needs the POSITION of two units ("Tank", "Enemy Tank").
- **Fixed on the way:** a still could capture the previous still's leftover shot (a wrong picture, silently).

## What changed

A still whose camera cannot be placed now FAILS that still (the others are taken), with the reason, e.g.:
*"still 4 (the-first-shot, 7 s): its camera (over 'Tank' toward 'Enemy Tank') could not be placed — 'Enemy Tank' has no such unit in the shown world"*.
A still never captures another still's shot. Design: [`DESIGN_Linked_Client_Director.md` §5a-4](https://github.com/pjanec/HROT/blob/unreal-ig/docs/designs/IG/DESIGN_Linked_Client_Director.md).

## Please retake

| test | expect |
|---|---|
| stills test 3, `frames: client` and `frames: map` | either 6 stills with still 4 in 3-D, or the job's `problems` naming the unit that did not resolve — send us that line |

If still 4 is still the 2-D map WITHOUT such a problem line, the cause is the other candidate: the 3-D map not built within the stills' 180-frame wait.
Say so and we take it from there.

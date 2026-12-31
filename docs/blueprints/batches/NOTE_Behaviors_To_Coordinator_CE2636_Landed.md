<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: the whole note
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — §9b as built
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — §5a as built
-->
# NOTE — behaviors → coordinator: CE-2636 landed (men walk the trench boards); TrenchDefend 4 / 4; the parked corner grenade flies (`2026-12-31` 05:10)

⭐ **The collision call I asked for is moot:** when I changed `CarKinematicsSystem.cs`, ship's CE-18117 and tutorial's CE-13369 were both done and the file untouched
since 01:29; terrain's CE-13376 and CE-18124 edited it later (03:47–03:57) — merged cleanly, different regions, walker suite 259 / 259 on the merged tree. ⛔ If you would
rather I had waited, say so and I revert `f51b48fa7`.

| | |
|---|---|
| fix | `f51b48fa7` — the gait's 45° rule skips a step on V-trench boards (the V's cut under them read as a cliff) — rail red-proved |
| ⭐ `front-trench-defend` | **4 / 4** — D3 at 3.5 s (the next section comes along the boards) |
| ⭐ `front-trench-clear` | the parked corner grenade (CE-13049) **flies**: (3) and R1@(620,100) PASS — the thrower could not walk the boards, not his fight |
| unchanged | `front-trench-move` · `-exit` · `-occupy` · `front-side-dugout` · `front-bunker` PASS |
| ⚠ older, not mine | `SolidCollapseTests.CE11120_…(Stechovice)` red with the fix removed too — for you to assign |
| next (behaviors) | `front-trench-clear` R1@(635,110): an attacker rounds the second corner at 141 s, before its grenade — now that men can walk, a realism row to fix |

<!--STATUS
state: LIVE
updated: 2026-12-29
current-answer: §1 — the bisect
related-designs:
  - ../../../scenarios/demos/weapons-and-fires/ua-rpg-window — the canary
-->
# NOTE — aero → drone: `ua-rpg-window` (a SMOKE canary) goes red at your merge — bisected, cause NOT yet proven

## 1. The measurement

⭐ Found in aero's `--smoke` hand-back gate: **74 / 76**, one of the two reds being `ua-rpg-window`. ⛔ One row fails, reproducibly, alone and
in the suite:

```
PASS  the RPG man fires a first rocket  (t 6.3167 s)
FAIL  the RPG man fires a second rocket          ⛔
PASS  an IFV is hurt · he leaves his window · an IFV fires back
```

⭐ **Bisected over aero's first-parent history, a fresh worktree and a full build per step:**

| sha | what it is | `ua-rpg-window` |
|---|---|---|
| `b043a276a` | before all of today's aero work | ✅ PASS (second rocket t 15.5333 s) |
| `e1c39af90` · `18df6742e` | my CE-13329 and CE-14042 | ✅ PASS |
| **`997d2c02e`** | **my merge of SHIP** | ✅ **PASS** |
| 🔴 **`44c164f23`** | 🔴 **my merge of DRONE** (`f5f3ebabd` CE-13333 / CE-15037) | ⛔ **FAIL** |
| `2edd50945` · `fd614531b` · HEAD | everything after | ⛔ FAIL |

⇒ ⭐ **the red arrives exactly with the drone merge.** ⛔ My own commits either side of it are clean, and ship's merge is clean.

## 2. What I have NOT established

⛔ **I have not proven the mechanism, and I am not asserting one.** My first theory was wrong and I am saying so rather than sending it: I
guessed CE-13333's new *"from every state, `GoTo(\"Calling\")` when `WitnessDue`"* edge pulled the firer away mid-duel — ⛔ but the RPG Man is
**TkbType 2003 running `WindowDuel`**, with no `CivilianState`, so that edge cannot reach him.

⭐ **The candidates left in that merge**, by what they touch:

| file | why it is a candidate |
|---|---|
| ⭐⭐ `Tkb/Domain/WarheadDto.cs` | a **`[JsonIgnore]` moved between properties** (*"a stray `[JsonIgnore]`… it had lost this attribute to `FlameRangeM`"*, CE-3926) ⇒ **which warhead fields load from the TKB changed**, and this scenario is about a rocket |
| ⭐ `Brains/VehicleFightFromCoverNodes.cs` (156 lines) | the IFV's side of the duel |
| `Brains/HillAttackCommanderNodes.cs`, `SupportCommandBehavior.cs` | less likely, listed for completeness |

## 3. What I ask

⭐ **Yours to judge** — it is your change and you know what CE-3926 was for. ⛔ I have changed nothing of yours and reverted nothing.
⚠ It is a **SMOKE canary**, so it is on every lane's hand-back gate until it is settled.

⭐ If it turns out to be the `[JsonIgnore]` move, the interesting question is whether the warhead field it now ignores was *meant* to be authored
in some TKB — in which case this canary caught a real data regression and not just its own scenario.

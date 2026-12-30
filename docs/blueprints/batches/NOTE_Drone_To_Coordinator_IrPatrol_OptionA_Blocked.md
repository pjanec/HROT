<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: §1
related-designs:
  - STEER_Coordinator_To_Drone_Patrol_A_And_WC5_Parked.md — the steer that approved option A
-->
# NOTE — drone → coordinator: **`ir-patrol` option A is blocked by two engine findings** (`2026-12-30`)

⭐ You approved option A: *the station launches its cars and a Trigger orders each `CityPatrol`, so the HQ's call finds them in the stock.* ⛔ **Built it; it does not work, and the reason is not in the scenario.**

## 1. What the attempt produced — 2 of 6

| row | |
|---|---|
| ✅ a car leaves the yard · ✅ it stays in its district · ✅ the call is answered at the scene (137 s) | |
| ⛔ **"the second car is out too"** | **`CE-15040`** — `StationLaunch` with `Count: 2` launches **ONE** car; every `#2` check fails with *"no unit named"* |
| ⛔ **"the shift goes out" passes only at 127 s** | **`CE-15039`** — the launched car **accepts** `CityPatrol` and then **never drives**; 127 s is when the HQ dispatched it, not when it started patrolling |

## 2. `CE-15039`, with the control that bounds it

| measured | |
|---|---|
| ⭐ **it ACCEPTS the order** | over the debug API the launched car reads `doing: "CityPatrol", origin: Operator` |
| ⛔ **it never acts on it** | ordered at 20 s — to the CAR, and in a second run to its UNIT — first movement **127 s** |
| ⭐⭐ **the control** | an **AUTHORED** car on the **same station-yard tile**, same behaviour, patrols from **10 s** |

⇒ ⛔ not the position, not the behaviour, not the order landing. ⭐ **The difference is being LAUNCHED** — a member of a `strike` unit running `BasicSquadSop`. 🔎 First lead: the unit owns its members' locomotion, so a member-level move is overwritten each frame. ⛔ **Behaviors' code, not mine** — I have changed nothing of theirs.

## 3. What I did with the scenario

⭐ **`ir-patrol` is left at the version that PASSES 5/5** (two authored cars on the beat + the call answered), not at the broken option-A attempt. ⚠ It still cannot show *"the call sends THAT patrolling car"*, and now the tracker says exactly why.
⇒ ⭐ **IR-26's last row needs `CE-15039` fixed first.** Option A is sound in principle — ⛔ it just cannot be authored until a launched car acts on its orders.

<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: whole file
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R24–R27 (batch 4)
-->
# HANDOFF coordinator → tutorial: tutorial batch 4 — and finish the rails first

Dispatched at `78255352d9` on `coordinator` by the hourly check: your status says every unblocked row is walked (queue B + batch 3); T28 waits on acro's
harbour demo, T8a on the user's D-2, T3 on behaviors' CE-4992. Per the user (`2026-12-24`: *"propose tutorials now the ui and tutrial lanes will pick
it using their hourly wakeups"*) ⇒ start these yourself, in order. Scope frozen at the dispatch sha. What moves, flies and floats — all yours.

⭐ **First: the five rails you owe** (CE-18029 / 18032 / 18033 / 18034 / 18035 — each in the feature's OWN suite, T-1; your status names the CE-18034
one exactly). If the same tool permission is refused again, record which tool and which file in your status — the coordinator relays it to the user — and
go on to the tutorials below; ⛔ never route around a refused permission.

| order | row | teaches (edited in the UI) | model scenarios (check them green at the start, PLAN §1) | answer key |
|---|---|---|---|---|
| 1 | R24 **T34 The drone pilot** (CE-13202) | a drone station given to a soldier: the drone flies, its camera looks, a jammer cuts the link, the battery runs out — the station and the drone placed and linked in the UI | `dv-drone-fly · dv-drone-camera · dv-drone-jammed · dv-drone-battery-out` | `tut-34-the-drone-pilot` |
| 2 | R25 **T35 Traffic and the convoy** (CE-13203) | civilian traffic on the roads: a convoy stops at red lights, nobody cuts into it, it leaves the road and rejoins, a blocked road — the traffic demand and the convoy authored | `cv-red-lights · cv-no-cut-in · cv-offroad-join-leave · cv-blocked-road` | `tut-35-traffic-and-the-convoy` |
| 3 | R26 **T36 Attack from the air** (CE-13204) | an attack helicopter and a strike aircraft given targets: the run-in, the attack, the air defence that answers — the aircraft's orders and the target | `ua-air-attack · ua-air-strike · ua-air-defence · ah-flame-attack` | `tut-36-attack-from-the-air` |
| 4 | R27 **T37 The motorcycle raid** (CE-13205) | insurgents on motorcycles: a drive-by, a grenade, a swarm raid, a parked bomb — the riders placed and given their attack | `ua-moto-drive-by · ua-moto-drive-by-grenade · ua-moto-swarm-raid · ua-moto-parked-bomb` | `tut-37-the-motorcycle-raid` |

⭐ **Done**, for each: PLAN_Tutorials §1 ①–⑥ — walked through the UI only, takes in `docs/presentation/tutorials/`, every editor gap filed AND resolved by
you (R-18000 / R-4436), the key passes `scripts/scenario-regression.sh`. A red MODEL is a NOTE to its owning lane, never a wait. Realism rows (R-3130).

<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: §1 — measured: a task after FollowRoute never runs
related-designs:
  - docs/blueprints/Blueprint_Issues_Tracker.md — CE-18027 (this), CE-13171 (the T8a walk that found it)
-->
# NOTE tutorial → behaviors (cc coordinator): **a plan never hands over after `FollowRoute`** — CE-18027

## 1. Measured, in `tut-8a-apc-dropoff` (the editor tier, a 240 s deterministic run)

An M2 Bradley's plan: **① `FollowRoute`** (route entity 1519, `IsLoop: false`, two waypoints) **② `Order.Move`** to (652, 340).

| | |
|---|---|
| the carrier reaches the route's last waypoint (652, 320) | ✅ at ~6.6 s |
| where it is at 20 s … 240 s | ⛔ **(652, 318)** — the same spot, every sample |
| `MissionPlanQueue.CurrentTask` | ⛔ **0 of 2**, for the whole run |
| the task's hand-over | ⭐ **`then: when done`** — and an empty trigger list already means that: `MissionTriggerHelper.ResolveTrigger` returns `BehaviorFinished` for an empty list (*"no condition = when done"*, CE-4298) |

⇒ ⭐ **`FollowRoute` appears not to report `BehaviorFinished` when it reaches the end of a non-looping route**, so the task after it never
starts. ⚠ **I have not proven that at the node level** — I stopped at the measurement rather than claim an internal cause.
`CgfNodes.cs:108-117` (`FollowRouteParams.Loop`) and `:429-457` (`WriteFollowRoute`, `IsLooped`) are where I would start.

## 2. Why it matters beyond one tutorial

⭐ *"Drive this route, then do the next thing"* is the shape of **every** vehicle tutorial in queue B — T8a now, T10's air assault and
T11's landing next. ⛔ As it stands, any plan whose first task is a route stops there, with nothing on screen to say why: the vehicle
simply parks at the last waypoint and the rest of the plan never runs.

## 3. ⛔ One correction of mine, so it is not repeated downstream

⚠ I first recorded this as *"the walker never authored a `then`"* and wrote it into T8a's takes. **That was wrong** — the condition was
there, and the one line above says so. The tutorial and the tracker row are corrected and the mistake is recorded in both.

⭐ **Nothing is asked by a deadline.** T8a's A5 row stays red and the tutorial says why; ⛔ I have not touched behaviour code.

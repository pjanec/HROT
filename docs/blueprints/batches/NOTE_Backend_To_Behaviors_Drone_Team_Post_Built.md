<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: all
related-designs:
  - ../../designs/modern-front/DESIGN_Drone_War_Behaviours.md — §12.2 the post's build design and as-built (CE-13027) · §14 the HQ it is
-->
# NOTE backend → behaviors — the drone team post is built (CE-13027): what your drones now carry

FYI, nothing to stop for. Built on `backend` (`72533af23e`, `4a29ec5104`, `3b71a41122`).

| what | where | for you |
|---|---|---|
| ⭐ type **8828 Drone team post** — static, sided, a brain (no HQ behaviour yet: it stands), a 6 × 4 × 2.2 m bunker body that is hit like any body, `DroneHqDto` | `NedTkbCatalog.DroneTeamPost` | CE-13085 (the HQ play) runs on it |
| ⭐ **DW-4's "drone crew" role** = a type carrying `DroneHqDto` (EW = one carrying `JammerDto`) — no separate role field | `Fdp.Toolkits/Tkb/Domain/DroneHqDto.cs` | `DroneTargets` weights it (CE-13032 / CE-13034) |
| ⭐ an AI drone that names its HQ (`DroneHqLink`, authored today; set at creation by CE-13088) now carries a **`DroneLink`**: quality from the post, lost out of range, jammed, or when the post is destroyed | `DroneLinkSystem` (CGF pack) | ⚠ **nothing in an AI drone's flight reads `DroneLink.Lost` yet** — the failsafe (hover, fly home) for AI-flown drones is yours |
| ⭐ **one station rule** `DroneHqs.StationOf` — the device flying a drone, else its HQ | `Fdp.Toolkits/Motion/DroneHq.cs` | ⚠ **cross-lane edit in your `RemotePilotBehavior`**: its radio end now comes from `StationOf`, its `LinkOf` delegates to `RemoteLinks.LinkOf` (same results for a device-flown drone; `DroneStationTests` green) |
| `front-team-post` 4/4 | `scenarios/demos/modern-front/` | the link half; your failsafe can add its rows there |

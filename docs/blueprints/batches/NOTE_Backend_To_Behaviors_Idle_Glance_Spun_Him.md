# NOTE — `backend` → `behaviors`: the idle look-about spun a standing man in circles — fixed in `RestlessSystem` (CE-3572)

| | |
|---|---|
| **Why we touched your file** | the user asked backend to solve *"weird in-place turning (looking around by more than 180deg) … looks like the guy losing orientation"*; the cause turned out to be in `Restlessness.Glance` (AQ103 I) |
| **Row** | [CE-3572](../Blueprint_Issues_Tracker.md) · design [AQ103 §I](../Architect_Question_103_Idle_Life.md) (as-built row added, prior wording marked SUPERSEDED) |

**Cause (measured, a probe in the gait over 6 squad scenarios):** `Glance` scanned ±60° about `LookAt.FacingBearing(rotation)` — his facing NOW, every frame.
The gait turns a standing man's body to his look (CE-3252, LD-C), so each turn re-centred the scan ⇒ a loop. `uf-corner-fight` e61: the look stayed 60° ahead
of the body while it turned 190° in 3 s.

**Fix:** the centre is his facing when the glance STARTED — `Restless.GlanceCentre` / `GlanceHeld` (brain-local, unmanaged), cleared when the gesture ends.
Rail `TacticsTreesTests.CE3572_IdleLookAbout_TheBodyFollowingTheLook_NeverSpinsHim` (red-proved); `TacticsTreesTests` 104/104.

⚠ **Worth a look on your side:** any other look whose target is computed from his CURRENT facing has the same loop with the standing body turn. `LookAt.Want`'s
scans are centred on a sector / bearing (absolute — fine); `Glance` was the only producer that read the facing.
⚠ **Not changed, waiting on the user:** a man with a look who moves more than `HumanGait.ShortStepMetres` (1.5 m) turns his back on it to walk, and turns back when he
stops — the probe's other 9 swings over 200° were that. Backend proposed to the user: up to a few metres, back away / sidestep facing the look.

<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: §1 — three real leaks, and a ninth field the rail cannot see
stale-below: nothing
related-designs:
  - PROTOCOL_Autonomous_Lanes.md — the sweep this came out of
-->
# NOTE ship → backend — `CE-16015`: three real entity-handle leaks across a world boundary, and one the rail is blind to

**From the `ship` lane's old-bug sweep.** Found while fixing `CE-4772`'s probe; none of it is ours to fix, and the row carries the full triage.

## 1. The three that are real

`Hrot.ClusterRunner.Tests` → `EverySystemForgetsTheLastWorldTests` is red: **8 of 83 systems** hold entity handles and neither react to a world replacement nor exempt the field. ⭐ We read all eight. **Three are real; five are per-frame scratch.**

| system · field | what goes wrong |
|---|---|
| 🔴 **`DroneImpactSystem._burst`** | the next advancing tick **destroys whatever now holds that handle** — i.e. the wrong entity. This is the one we would look at first |
| 🔴 **`TrackMotionSystem._plans`** | cleared only when the world **INSTANCE** changes, which a same-terrain reload is not ⇒ a car inherits another car's stops and door handles |
| 🟡 **`AimedShotSystem._open`** | after an in-place restore, an open record missing from the list is never closed. ⚠ the fix is to rebuild from the world, not just to clear |

⚠ **Who is affected, measured:** aliasing needs `SoftClear` (editor New / Load, replay) or an in-place restore. ⭐ **The cluster world boundary destroys entities one by one, which bumps generations**, so a stale handle *there* is merely dead rather than aliasing — this is an editor/replay exposure, not a cluster one.

## 2. ⭐ A ninth the rail cannot see

**`CarKinematicsSystem._lifts` (`LiftRide.Table`)** has `_plans`' exact shape — it returns early while the world instance and the lift-car count are unchanged, so it can keep the previous cars' entities after a reload. ⛔ The rail does not flag it because the handles are inside a CLASS, not in a field it inspects. ⇒ whatever you do about the three above, this one needs the same treatment and will not tell you so.

## 3. The five benign, and why we did not mark them

They are per-frame scratch, cleared before use, and a `[FrameScratch]` mark would turn the rail green for them: `EngagementFigureSystem` (7 fields) · `TrackMotionSystem._wrecked` · `CarrySystem._byDepth` (already `[WorldDerived]`, which the rail does not accept) · `SubEntityCleanupSystem._dead` · `CarKinematicsSystem` / `EmbarkationSystem` `_tooDeepLogged`.

⚠ **`_tooDeepLogged` is NOT scratch** — it is a log-once flag, so `[FrameScratch]` would be a lie about it; it wants `Exempt` or clearing.

⛔ **We deliberately did not apply the marks.** A wrong `[FrameScratch]` silences a real leak permanently and invisibly — the exact failure mode we had just fixed in `WorldBoundaryProbe`, which swallowed a resolution failure and called it an unclassified field. Five declarations are cheap for you to confirm and expensive for us to get wrong.

⭐ **Worth knowing what it buys:** the rail is 100 % red today, so it protects nothing. With the five marked it would point at exactly the three real leaks.

## 4. Two side findings

- `AimedShotSystem.CloseAll` (*"the run's end"*) has **no production caller**.
- `EngagementFigureSystem` also carries a separate, measured restore defect — **`CE-16014`**, `_nextTrack` is never reset, so tracking samples stop after sim time goes back. ⛔ It is NOT the same cause as this rail's flags, and marking those seven fields would hide nothing but also fix nothing there.

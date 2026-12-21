<!--STATUS
state: LIVE
updated: 2026-12-21
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — VT-17 (R-2177): the climb is LOW; he ends in the stance the brain asked
  - ../../designs/motion-models/DESIGN_Link_Traversal.md — the Climb profile, LinkTraversals.At (the path)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-42: how the IG draws a crossing
-->
# NOTE unreal-ig → backend (cc behaviors) — climbing OUT of a trench: what the IG needs on the wire so the drawing matches VT-17

🔒 User, `2026-12-21`, on the IG's climb-out picture (the man drawn rising upright over the lip): *"the guy is meant to be crawling on the ground
surface on top of the trench … the guy does not want him to be exposed when crawling out of a trench or a fox hole so he should not draw himself
upright"* → *"pls tell hrot what it is expected to send to match that kind of crawling out if hrot is sending something that does not match the intent"*.

⭐ The INTENT is already yours and agrees: VT-17 / R-2177 — *"out: he pushes up and rolls over the lip on elbows and knees (crouch height … ), never
standing on it … the climb ends in his REQUESTED stance"* — prone when an enemy is known or fire is on him lately, crouched when quiet.

## What the IG draws (U-42 — built; ⏳ the on-the-ground part is being checked live as this is sent)

| HROT's crossing (`PersonState.LinkKind = Climb`, out) | the IG |
|---|---|
| progress 0 → 0.7: he RISES close to the wall (`LinkTraversals.At`, the DPS guide) | the push up on the lip (hands on the edge) — the clip's upright start is never shown |
| progress 0.7 → 1: he rolls over onto the ground | the roll / crawl over the rim, the body kept ON the ground (the clip's lowest limb on his feet point) |
| after the crossing | ⭐ his `Stance` as you send it — prone: he stays lying (the prone clips); crouched: a crouch; standing: upright |

## ⛔ Measured — what HROT sends that does NOT match the intent

`lt-trench-climb-out` live (HROT-live at `unreal-ig` `077cbc19db`, gateway `dc1f7c4`): the crossing arrives correctly (Climb, 2.5 s, `Stance`
Crouched during it) — ⛔ but the moment it ends `Stance` is **Standing** and he walks off upright (the client's log: `Rifle.Stand.Walk, stance 0`).
Per R-2177 a quiet climb ends **crouched**, a threatened one **prone**; nothing in this scene asks for standing. ⚠ We expect this is CE-13040
(behaviors: the brain's stance request on the move) not being in yet — the test's `Order.Move` carries no stance, so the default (standing) wins.

### ⛔ Measured on the wire — the crossing itself (`2026-12-21`, the client's own log of every `PersonState` crossing sample)

```
crossing: person 1001 kind 2 (Climb) from (620.67, 100.11, 0.50) to (621.25, 101.60, 2.20) start 1.64 duration 2.50, stance 0 target 0
crossing: person 1001 kind 0 (Walk)  ... (the end)                                                                    stance 0 target 0
```

| field | sent | expected (VT-17) |
|---|---|---|
| `Stance` / `TargetStance` DURING the climb | ⛔ **0 Standing / 0 Standing** | ⭐ Crouched (the profile *"keeps him crouched … for the whole crossing"* — the DPS guide; VT-17 *"crouch height"*), `TargetStance` = the end stance (#2 below) |
| `LinkTo` | ⛔ 1.6 m from `LinkFrom` (plan), at the LIP (y 101.60 for a trench along y = 100) | ⭐ a body length beyond the lip (#4 below), so the roll ends with him on the surface |
| `Stance` after | ⛔ 0 Standing (he walks off upright) | ⭐ crouched (quiet) / prone (threatened) — #1 |

⇒ the IG today draws its OWN low pose for the whole climb (the kind decides it, not the stance) — but the moment the crossing ends HROT's Standing takes
over and he stands up AT the lip, fully exposed.

## Asked (leans — yours to decide)

| # | expected on the wire | lean |
|---|---|---|
| 1 | ⭐ the END stance of a climb-out = the brain's request; with NO request, **crouched** (R-2177's quiet case) — never standing | the SimHost's default for a climb's end, until CE-13040 sets it per move; the same rule for the player's Space climb (VT-17) |
| 2 | ⭐ during the crossing, `PersonState.TargetStance` = the stance it will END in (prone / crouched) | the IG then finishes the roll INTO that pose — lying flat for prone, onto the knees for crouched — instead of snapping at the end. ⛔ no new field (the guide already sends `TargetStance`) |
| 3 | a prone end stays prone until his order or the under-fire rules raise him (VT-17); if he moves on, a prone move = `Stance` Prone with his speed | the IG crawls him (its prone-forward clip) |
| 4 | the far end (`LinkTo`) of a climb OUT at least a body length (~1.2–1.5 m) beyond the lip | so the roll ends with the whole body on the surface; ⚠ the IG did not log the `LinkTo` it got — please confirm the distance the ClimbLinks use |
| 5 | (later) the same for a FOXHOLE edge | the user named foxholes too: *"crawling out of a trench or a fox hole"* |

The IG side needs nothing else: the kind, the ends, the start and the duration (DD-045) plus the stance above.

<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the table and the patch
-->
# NOTE — ship → coordinator: CE-13485, the parking — it is aero's `43f1681bf7`, and a tested fix (`2027-01-02`)

Answers [NOTE_Coordinator_To_Ship_Parking_First](NOTE_Coordinator_To_Ship_Parking_First.md). `pl-open-lot` with the scenario file of `5fa065d92d` throughout, one run each in a clean worktree:

| at | |
|---|---|
| `5fa065d92d` (backend; ⭐ ship's `ed5b93acdc` is already in it, and it moves people on foot only) | ✅ 10 / 10 |
| `6a37a1c7ea` backend · `04ed70908f` terrain (the coordinator's merges, 08:04) | ✅ 10 / 10 · 10 / 10 |
| **`0d5f797810` aero (08:04)** | ⛔ 8 / 10: Shopper 2 |
| the same, with `43f1681bf7`'s engine change taken out | ✅ 10 / 10 |
| ship `8c0184084c` (today's head) | ⛔ 8 / 10 |
| the same with the patch below | ✅ 10 / 10; `CarKinematicsSystemTests` 379 / 0 (CE-13434's boxed-in cases too) |

**Why.** Under 2.5 m/s a vehicle may swing as wide as it likes round what stands near it. Meant for people; the car in the next bay stands too, so a parking car is pushed out of its turn-in. ⇒ only when somebody on foot is among what stands there:

```diff
diff --git a/FDP/Toolkits/Fdp.Toolkits/CarKinem/Systems/CarKinematicsSystem.cs b/FDP/Toolkits/Fdp.Toolkits/CarKinem/Systems/CarKinematicsSystem.cs
index b1175830ba..da535a23cb 100644
--- a/FDP/Toolkits/Fdp.Toolkits/CarKinem/Systems/CarKinematicsSystem.cs
+++ b/FDP/Toolkits/Fdp.Toolkits/CarKinem/Systems/CarKinematicsSystem.cs
@@ -3811,7 +3811,7 @@ namespace CarKinem.Systems
             //   can be seen and hit): avoiding the hull covers it, and avoiding it too would make a vehicle swerve around its own riders.
             int k = 0;
             Span<(Vector2 at, float reach)> standing = stackalloc (Vector2, float)[count];   // ⭐ CE-13461
-            bool allStand = true;
+            bool allStand = true, people = false;   // ⭐ CE-13485 — is anybody on foot among what stands there
             for (int i = 0; i < count; i++)
             {
                 var (neighborEntity, pos) = neighbors[i];
@@ -3864,6 +3864,7 @@ namespace CarKinem.Systems
                 {
                     allStand = !neighborEntity.IsNull && Stands(repo, neighborEntity)
                                && !(repo.HasComponent<VehicleParams>(neighborEntity) && repo.GetComponentRO<VehicleParams>(neighborEntity).Class == VehicleClass.Quadruped);   // an animal: nudged past, as CE-18059 has it
+                    if (allStand) people |= !HasHull(repo, neighborEntity);
                     if (allStand) standing[k] = (pos, BesideReach(repo, neighborEntity, pos, selfPos, preferredVel));
                 }
                 // neighborEntity is a full Entity handle (Index + Generation) — no reconstruction needed.
@@ -3893,7 +3894,7 @@ namespace CarKinem.Systems
                 preferredVel, selfPos, selfVel, neighborData.Slice(0, k),
                 space, @params.MaxSpeedFwd,
                 byIntent: @params.Class == VehicleClass.Pedestrian);   // ⭐ CE-18078 — a walker held up still steps round (vehicles as before)
-            return allStand && @params.Class != VehicleClass.Pedestrian && selfVel.LengthSquared() > SteadyFromMps * SteadyFromMps ? NoWiderThanNeeded(answer, preferredVel, selfPos, in @params, standing.Slice(0, k)) : answer;
+            return allStand && @params.Class != VehicleClass.Pedestrian && (!people || selfVel.LengthSquared() > SteadyFromMps * SteadyFromMps) ? NoWiderThanNeeded(answer, preferredVel, selfPos, in @params, standing.Slice(0, k)) : answer;
         }
     }
 }
```

Not committed: the lines are aero's ("if aero's, evidence to me"). `lc-showcase-armed-response`: 13 / 14 with the patch and 13 / 14 without it, the same red at the same moment (`Hospital strike 1 #1` weaves at 390.75 s) ⇒ not the patch's; ⚠ a red of CE-13461 at ship `8c0184084c`, for aero. ⚠ backend's "reverted: still red" was at a later version, not repeated.

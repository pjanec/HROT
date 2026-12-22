<!--STATUS
state: LIVE
updated: 2026-12-22
current-answer: CE-9011 (a junction node's place in an imported road graph) is OPEN; the box truck is decided
stale-below: nothing
related-designs:
  - NOTE_UnrealIg_To_Ship_Bus_And_Truck_Models.md — the measured models this question comes from
  - ../../designs/naval/DESIGN_Vehicles_With_Decks.md §3b — the box truck's layout (CE-3756)
-->
# DECISIONS — ship

## `CE-9011` (the SUMO-imported road graphs kink at every junction) — where should a junction's node SIT? · `2026-12-22` · ⏳ OPEN, needs a decision

**The row is STILL VALID and I have the exact mechanism**, but the fix is a format-level choice that is terrain's to make, so this lane skips it (PROTOCOL §3) rather than guess.

📐 Measured, `Hrot/Engine/Hrot.Terrain.Import/NetRoadNetwork.cs:71-74`: the chain of each SUMO edge is built as

```csharp
var chain = new List<(string Key, double X, double Y)> { ("j" + e.From, a.X, a.Y) };          // :71 — the junction's CENTRE
for (int i = 1; i < e.Shape.Count - 1; i++) chain.Add(( … , e.Shape[i].X, e.Shape[i].Y));     // :72 — lane 0's INTERIOR points only
chain.Add(("j" + e.To, b.X, b.Y));                                                            // :73 — the junction's CENTRE
```

where `a` / `b` come from the `<junction x= y=>` attributes (`:28-29`). ⇒ **lane 0's own two END points, `e.Shape[0]` and `e.Shape[^1]`, are discarded and replaced by the junction centre.** Lane 0 is offset from the road's centreline by half the carriageway, so every chain jumps sideways by that offset at each junction — the row's "node 332 at (300, 553.8), 12 m across the oncoming lanes of a road whose lane 0 is y 541.8". The convoy lane's lean was right.

**Why one node per junction exists at all:** it is what makes edges CONNECT (`Node(key…)` is keyed by `"j"+id`, so two edges meeting at a junction share one node), and `DESIGN_Terrain_Authoring.md` §18k snaps bridge ends to those road NODES.

| option | cost | what it gives |
|---|---|---|
| **A — a junction node per connecting lane end, joined inside the junction** (what SUMO itself models: internal links) | the graph grows a node and a short internal segment per connection; §18k's bridge snapping must pick ONE of a junction's nodes | geometrically right: a vehicle never leaves its lane |
| **B — keep one junction node, but put lane 0's end points into the chain** (centre → lane-0 end → interior → lane-0 end → centre) | 2 extra nodes per edge; the swerve becomes a short approach instead of a full-width jump | cheap, keeps §18k untouched; ⚠ still routes THROUGH the centre |
| **C — place the one junction node at the mean of its connected lane-0 ends** | smallest diff | ⛔ wrong for any junction whose arms are asymmetric; it only moves the error |

⭐ **My lean: A**, with B as the stop-gap if §18k's snapping turns out to be load-bearing — A is the only one that is right rather than less wrong, and the graph is a DRIVING graph, so its geometry should be lane geometry. ⚠ **What would flip it:** if `roadNetworks` consumers assume one node per junction anywhere beyond §18k (not measured — I did not sweep the CarKinem readers).

⛔ **Either way this lane cannot verify a fix here:** `city-battle-ground.roads.json` is a CHECKED-IN asset, and regenerating it needs SUMO's `netconvert`, which is not installed on this VM (`which netconvert` → nothing). The same blocks **`CE-9006`** (the hedge cutting `city-battle`'s road net), whose fix is in the asset.


## The box truck (1053) has no model in Unreal: what should it be? · `2026-12-22` · ✅ DECIDED (user): a real box truck with rear doors, and an open-bed lorry

🔒 User, `2026-12-22`, to unreal-ig: *"we need a box truck with rear doors and a lorry with open bed"* (`NOTE_UnrealIg_To_Ship_Truck_Info.md`). ✅ 1053 is fitted to the new model (CE-16006); the lorry waits for its model (CE-16007). What follows is the question as it stood.

📐 HROT's 1053 is an 8.0 × 2.5 × 3.4 m truck with a closed cargo box; Unreal draws it as an open **pickup** (5.55 m) or a **minivan**. A man in the box would stand in the air beside or inside another shape.

| option | cost | gives |
|---|---|---|
| **A — HROT follows the picture: 1053 becomes the pickup** (open bed, floor 0.79 m, low sides, a tailgate) | the type's size, ui's 3-D kit and the layout change; HROT loses its closed cargo truck | men in the bed as the picture shows them |
| **B — unreal-ig makes a box body on the pickup's chassis** | a model to make | the closed truck stays (a hiding place, a smuggler's truck) |
| **C — nothing now** | none | wrong picture whenever somebody uses the box |

⚠ **unreal-ig leans A** (its note §2), ship leans B. ⏳ The user asked for the full truck information first (`NOTE_Ship_To_UnrealIg_Truck_Info_Request.md`); the decision waits for the answer.

**Ship's lean: B** — HROT already has pickups; a closed cargo truck is the thing it would lose, and nothing uses the box yet, so it can wait for the model.
Until then no scenario puts men in it. (The bus is not affected: it is refitted to Unreal's numbers.)

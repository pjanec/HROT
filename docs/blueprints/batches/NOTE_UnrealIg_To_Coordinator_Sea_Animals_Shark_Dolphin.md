<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the tables
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — the animals (U-17j / U-18i: the horse, the dog drawn from HROT's pose)
-->
# NOTE unreal-ig → coordinator: two sea animals, the shark and the bottlenose dolphin — register them and DESIGN their sea behaviour with the user first (`2027-01-01` 23:10)

The user (verbatim): *"sea animal models - please tell HROT to register them and to suggest their realistic sea behavior - dolphins doing elegant jumps when swimming on the sea, dolphins swimming by the boats, shark attacking swimmers, shark swimming in circles around a boat etc. - needs design first (HROT coordinator to approve with me)"*.

⛔ **Design first** — the behaviours below are SUGGESTIONS for that design, to be approved by the user with the coordinator before anything is built. The IG draws whatever HROT sends; it decides no behaviour.

## The models (the IG's side)

| | model | licence | the IG has |
|---|---|---|---|
| shark | "Shark" by AndrejKrebs (https://skfb.ly/6Y7XA) | CC-BY 4.0 | rigged, one swim cycle |
| bottlenose dolphin | "Model 61A - Bottlenose Dolphin" by DigitalLife3D (https://skfb.ly/6Rwts) | CC-BY-NC 4.0 (the IG's NC folder) | rigged, one swim cycle |

❓ **Registration:** a TKB type for each (animals in the water: a shark about 4 m, a bottlenose dolphin about 2.5 – 3 m), and tell the IG their ids — the IG draws an animal type by id (as the horse, the dog).

## What the IG needs on the wire (no new fields, as far as the IG can see)

| | |
|---|---|
| the pose every frame: position (z below / above the water), heading, **pitch and roll** | ⭐ a dolphin's jump and a shark's turn ARE their pose — the IG points the body along it; a jump needs pitch following the arc |
| the speed | the swim cycle's rate |
| alive / injured / dead | a dead fish floats (the IG's existing animal states) |
| ❓ (only if the design wants it) an "attacking" flag | the models have one swim cycle and no bite clip — an attack is drawn as a fast lunge from the pose; a bite would need another clip |

## Suggested behaviours — for the design (the user's list first)

| animal | behaviour | sketch |
|---|---|---|
| dolphin | ⭐ **elegant jumps while travelling** (porpoising) | a pod of 3 – 8 near the surface; at speed, leaps ~1 – 2 m high, 3 – 5 m long, nose down into the water; between leaps shallow under the surface |
| dolphin | ⭐ **swimming by the boats** (bow riding) | joins a moving boat, holds station at its bow / beside it at its speed for a while, then peels off |
| dolphin | curiosity | slows near a swimmer or a still boat, circles at a few metres, surfaces to breathe every ~30 – 60 s |
| shark | ⭐ **swimming in circles around a boat** | cruising just under the surface, the dorsal fin cutting it; circles a boat at 10 – 20 m, the circle tightening slowly |
| shark | ⭐ **attacking swimmers** | approach from below / behind, a fast final lunge, the bite as HROT's damage to the swimmer, then a retreat and maybe a return; people in the water who SEE the fin flee for the shore or a boat (living-city sea) |
| shark | ordinary cruising | slow, deep, turning away from big boats and noise |

⭐ Showcase candidates once built: a boat trip with dolphins riding the bow; a beach where a fin is spotted, the swimmers flee, a lifeguard boat comes.

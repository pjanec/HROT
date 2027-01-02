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


## ⭐ More sea / beach life — the user (`2027-01-02`)

> 🔒 *"more sea/beach life … Fish (130) - many animated models this one would be nice for underwater if they can be separated to individual and then selected randomly (single HROT type for small fish, for crab, for octopus etc... unreal would pick randomly the shape) - pls tell hrot to add those to its sea life design, likely created randomly around the player"*

⛔ Still **design first**, approved by the user with the coordinator. ⭐ The ask: **ambient sea life spawned around the player** (by habitat and depth), a few HROT types by KIND — the IG picks the species (the shape) at random within the kind, the same one for an entity every time (by its id).

| the IG has (measured on the models) | licence |
|---|---|
| **"Fish (130)"** (https://skfb.ly/pRDRF, by \|_. ℳ∆₸♤C$) — 130 named species, rigid parts, ONE locomotion animation for all; the IG splits it per species, each its own swim | CC-BY 4.0 |
| **Killer whale** (https://skfb.ly/6SI7C, Trouvaille) — rigged, a swim cycle | CC-BY 4.0 |
| **Tortoise** (https://skfb.ly/o6JWL, Christian) — rigged: walking, looking (a LAND / beach animal) | CC-BY-NC 4.0 (the IG's NC folder) |
| **Tuna** (https://skfb.ly/ovCAZ, GoldenZtuff) — rigged, swim · **Carp** (https://skfb.ly/oWNQD, huykhoi2407) — rigged, swim · **Koi** (https://skfb.ly/oNCWq, 7PLUS) — a morph-baked swim | CC-BY 4.0 |

| ❓ suggested HROT kind (one type each) | the IG draws at random among | habitat, for the design |
|---|---|---|
| reef fish | clownfish, damsels, tangs, angelfish, butterflyfish, triggerfish, wrasse, parrotfish, puffers, boxfish, Moorish idol (~40) | shallow warm reef, in loose groups |
| schooling sea fish | sardine, anchovy, snapper, pomfret, hilsa, mahi-mahi, barracuda | open water, SCHOOLS; part when a swimmer / boat comes |
| big game fish | tuna (+ the tuna model), marlin, sailfish, swordfish, needlefish | open sea, fast, alone or in pairs |
| shark (ambient) | great white, blacktip reef, tiger, blue, zebra / leopard, whale shark | — ⭐ beside the designed shark (the attack, the circling) |
| ray | manta, stingray, eagle ray, cownose, electric ray | gliding near the bottom |
| eel | moray (3), ribbon eel, oarfish | in the reef / rocks |
| deep-sea fish | anglerfish (5) | only deep |
| seabed crawler | crabs (4), crayfish (3), prawns / shrimp (3), snails (3) | the bottom — ⭐ crabs on the BEACH too |
| cephalopod | squid (2), octopus (2) | the reef, the bottom |
| pond / river fish | koi (+ the koi model), goldfish, carp (+ the carp model), trout, salmon, bass, pike, perch, tetra, betta, guppy | fresh water: a park pond, a river |
| killer whale | the killer whale model | a pod at sea; breaching (as the dolphins' jumps) |
| tortoise | the tortoise model | on land / the beach, slow |

⭐ What the IG needs: as for the shark and the dolphin above — the pose (with pitch), the speed, alive / dead; and the TYPE ids once registered. ⚠ Ambient life can be many entities: an IG-side "seen only near the view" is natural, but whether they are sim entities at all (or an IG-only decoration seeded by HROT) is a question for the design.

## ⭐ UPDATE `2027-01-02` — the ambient sea life is now IG-ONLY (the user decided); HROT types are needed only for the animals that ACT

> 🔒 **User:** *"the fish130 - please break into individual animated models, please create randomly around the camera in the sea/beach - one hrot type for
> small fish, octopus, crab, tortoise etc, once placed and until camera flies it moves like a fish (unreal visual only, no hrot involved)"*.

⇒ **The kinds table above is WITHDRAWN as a request to HROT.** The IG now spawns the reef fish, schools, big game fish, rays, eels, deep fish, crabs
and octopus itself, around the camera, as decoration (like the soundscape's birds): never on the wire, never recorded, no HROT type, nothing for the sim
to do. Built as U-103 (`docs/designs/IG/DRAFT_Unreal_Image_Generator.md` §U-103; `HrotSeaLife.h/.cpp`).

| still for HROT (design first, with the user) | why |
|---|---|
| the shark and the dolphin above (their behaviours) | they ACT: they circle, attack, are fought off |
| the killer whale, the tortoise, the tuna, the carp, the koi (the rigged models) | ❓ the user named them; whether they act (a pod to watch, a tortoise on the beach path) or are ambient too is for the design — until then the IG keeps them unused |

⚠ One consequence for the design: an ambient fish is drawn only by the IG, so a sim unit can never see, shoot or catch it. If a scenario ever needs that, the
creature needs a HROT type.

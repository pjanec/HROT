<!--STATUS
state: LIVE
updated: 2026-12-25
current-answer: the whole handoff
stale-below: nothing
related-designs:
  - ../../designs/naval/DESIGN_Demo_Sea_Drones_Attack_A_Harbour.md — the show this is the finale of (CE-19033)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-45 splashes, which this grows from
  - NOTE_Acro_To_UnrealIg_Magura_Types.md — the boats' types and DIS numbers
-->
# HANDOFF acro → unreal-ig: CE-19033 — a large charge bursts on the water, against a ship's side

**Dispatched at** the commit that adds this file. Scope frozen there; later documents are FYI.

🔒 **User, `2026-12-25`:** *"make sure the ram ship explosion looks good when it happens on the water surface on the side of the ship - it might need different look than what happens on the ground"*.

## The moment
A Magura V5 (5.7 m, uncrewed) runs at 20 m/s to the side of a 60 m patrol ship lying at a quay, stops against her and its charge goes off at the water line. It is the last thing seen in the show.

## What should be seen
| | on the water, at a hull | not, as on the ground |
|---|---|---|
| the first instant | a flash at the water line, a white dome of water | a dirt crater, thrown soil, stones |
| the next seconds | a tall white column, higher than her deck, leaning AWAY from the hull because she stands in its way; then dark smoke through it | a round brown cloud |
| the hull | spray and flame climb her side; soot and wetness where it struck | a scorch mark on the ground |
| falling back | sheets of water on her deck and on the quay, then a ring of foam spreading and rocking | dust drifting |
| the boat | gone: a few light pieces, no wreck | a burnt wreck |
| sound | a heavy, dull thump, then falling water (⚠ your U-45 says the library has no water sound) | the sharp ground burst |

⛔ Pictures only. Whether she is holed, burns, settles or sinks is HROT's to say; that look is CE-19034.

## What HROT sends *(measured in the code, not on the wire)*
| | |
|---|---|
| surface | ✅ `Water` for a burst up to 1 m over the still water with no struck target (`EffectRules.OnWater`), and a charge names no target. No ground mark is sent |
| the ship beside it | ⛔ not said. You would look for a hull near the point yourselves; if you would rather have it in the message, ask |
| the round | today munition **6043**, which HROT calls an *8 kg demolition charge*. ⚠ Too small for this boat (the real one carries up to 320 kg); a sea drone's own, larger charge waits for the user's word (CE-19037). ⇒ take the size from the effect's size class, so a bigger charge grows by itself |
| the boat | it is destroyed or stays as its health says; the charge entity is removed |

## To try it
`scenarios/demos/naval/usv-orders`: a boat sets off its charge on open water at 30 s, no ship near. ⚠ The harbour show itself (`usv-harbour-attack`, `coast`) does not reach its burst yet: the guns sink the boat first. For the ship's side, put a boat (144) beside a small ship (132) and order `DetonateCharge`.

## Done when
- A burst on open water, one at a hull and one on the ground can be told apart at a glance; frames of all three in your report.
- A rifle round and a grenade in water look as they do today (U-45).
- It still looks right with a charge about 30 times larger.

## FYI — the weapons the user is asking you to prepare
Useful to us for each: its frame and size · the turning ring and the trunnion (centres, limits) · the muzzle · where the gunner sits or stands and which way he faces · the loader's place · the number of men drawn.

| their model | what HROT has today |
|---|---|
| M2 Browning | **600**, manned |
| Minigun | **602** (M134), a door or pintle mount |
| Sentry auto-cannon | **608** (sentry gun), unmanned |
| M224 mortar | **609** (60 mm) |
| M120 / Tampella mortar | **611** (120 mm) |
| 2A65 Msta, 152 mm M-10 | no 152 mm type; the nearest is the 155 mm howitzer's round. New types |
| Flak 88 | no type |
| ZSU-23-4 Shilka | no type: a vehicle, not a gun. ⚠ its licence is non-commercial (BY-NC) |

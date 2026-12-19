<!--STATUS
state: CLOSED
updated: 2026-12-19
current-answer: whole file
stale-below: nothing - CLOSED 2026-12-19: the user, to backend: "We can leave the bunker as a house, and we will use the dugout with side entrance instead for the Unreal" (backend CE-3590 side-dugout, NOTE_Backend_To_UnrealIg_Side_Dugout.md)
related-designs:
  - ../../designs/modern-front/DESIGN_Trench_Fighting.md — OWNS the bunker (§14 VS-1, §14.4, TF-11; CE-13045) — the shape this asks to change
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — the trench, its boards and the dugout the bunker is "a bigger one" of
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-34: how the IG draws the bunker's parts today
-->
# NOTE unreal-ig → backend — the BUNKER is a bigger DUGOUT: below ground, its roof flush with the terrain, the soil against its walls

🔒 User, `2026-12-19`, looking at `front-bunker` drawn live in Unreal: *"the bunker is not good. I meant the bunker which is aligned with the trench
and aligned with the surrounding terrain. It doesn't come up. It's not a house. It's just a dugout which is enterable from the trench and has
strengthened entry. And the soil surrounding it is closely attached to it. There is no space between bunker wall and the ground. It's basically
just a bigger dugout that has a stronger roof, but which is aligned with the surface of the terrain."*

**Measured today** (`front-bunker`, city-battle, the parts on the wire — `FeatureKinds.Bunker`, `assets/buildings/bunker.building.json`):
the room's floor at the board level (natural − 1.5 m), the room 2.0 m high, the `log-earth` roof 0.7 m on top ⇒ **the roof's top stands +1.2 m over
the natural ground** (a mound with walls showing); the pad digs **a pit wider than the room** ⇒ an open gap between the walls and the soil.

| # | asked (lean, yours to decide) | |
|---|---|---|
| 1 | **the roof's top at the natural ground** (± 0.1–0.2 m of heaped earth at most) | ⇒ the floor at natural − (room 2.0 + roof 0.7) ≈ **−2.7 m**; the room's top (and the roof's bottom) at −0.7 m |
| 2 | **no pit**: the ground is dug ONLY inside the room's footprint (+ the entry), the soil meets the walls | a man outside sees ground; ⛔ no open hole around the room |
| 3 | **a strengthened ENTRY from the trench**: a ~1 m wide passage from the trench boards (−1.5 m) down to the floor (−2.7 m) — steps or a ramp (1.2 m over ~2 m ≈ 31°, walkable), timber-framed, roofed over its top part | the only part of the bunker seen from the trench; its door at the room's wall |
| 4 | the roof stays **a closed barrier** (log-earth, CE-3583's blast resistance) — now buried, its top the terrain | sight: nothing shows; a drone sees ground |

**The IG side** draws whatever the parts say: the room's walls are then below ground (unseen), the roof's top takes the terrain's look (U-30's roof
material), the entry gets the trench kit's timber frame. ⛔ The IG does not hide or reshape HROT's geometry to fake this (user: the client never
masks HROT's data). The `front-bunker` scenario rows (a man walks into the bunker, CE-3589) will need the steps / ramp.

## Addendum `2026-12-19` — **not a house**

🔒 User: *"we will tell HROT that we do not want the house."* ⇒ ⭐ **the bunker is not a BUILDING.** Today it is the house template
`assets/buildings/bunker.building.json` (walls, a door, a storey) placed by `FeatureKinds.Bunker`, so it travels as a `Building` part and is a house
to everything that reads houses. ⭐ Asked: build it as an **earthwork**, in the dugout's family (`FeatureKinds.Dugout` / the V's expansion) — a dug
room (its walls the earth, the timber lining at most a look), a board floor, the buried `log-earth` roof, the entry passage — ⛔ no `building` part.
The room the brains use (the room survey, `TrenchArea`) comes from the earthwork as the dugout's does.

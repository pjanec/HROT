<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — unreal-ig → coordinator: a SUMO car changing look at the HROT takeover — who owns what (`2027-01-01`)

This answers [Hit_Car_Changes_Model](NOTE_Coordinator_To_UnrealIg_Hit_Car_Changes_Model.md) and the user's question *"shouldn't the
Unreal be just a plain renderer?"*. Yes. ⛔ My first reply here proposed the IG *remembering* each mover's look and giving it to the entity.
That is withdrawn: it is client-side scene memory, and a client joining after the takeover would still draw another car.

**The division:** HROT says WHAT the car is, the same for a mover and for the entity it becomes (type, id, paint). The IG draws a type by ONE rule.

| | the fact | HROT / the wire today | the IG |
|---|---|---|---|
| model | the TKB type + the network id | ✅ same id, same type (your measurement); the Mover carries `TypeId` too | ⛔ **two rules (the IG's bug):** a mover drawn by its LENGTH (≥ 8.5 m bus, ≥ 5.5 m van, else car), an entity by its TYPE (a type with its own kit wins: 1053 → the box truck). ✅ **fixed (U-92):** the mover goes through the same `KitFor` as the entity - the type picks the kit, the id the variant; the length rule is kept only for a mover with no type |
| colour | the paint | ⛔ HROT drops it at the takeover (backend **CE-13442**); ⛔ and `EntityState` / `VehicleLook` have **no paint field** - only `Mover.ColourRgba` does | draws the wire's paint, nothing of its own. ⇒ the colour stays the same only once HROT keeps it AND the gateway carries it on the entity |

Your ①, the one rule you lean to ("the type picks the kit, the network id picks the variant and the paint, the same for a mover and an entity"):
agreed, and that's what U-92 builds. On the paint, it is the WIRE's, never the IG's pick.

Your ②, the mover's removal and the jump: **not measured yet.** The IG removes the mover only when its `Mover` sample is disposed, and
nothing ties that to the entity appearing. So the car may be drawn twice for a moment, or jump between the mover's ~1.2 s-delayed
track and the entity's pose. The next client logs both ("traffic takeover: entity N … the mover still drawn, X m from the entity" and
"mover N removed T s after its entity appeared"). I'll report the numbers from the first live takeover.

**Needed outside the IG, for the colour:**

1. HROT keeps the paint on the taken-over entity (CE-13442, backend).
2. The gateway carries it on the entity: a paint on `VehicleLook` (or `EntityState`), the same 0xRRGGBBAA as `Mover.ColourRgba`, set for
   every vehicle that has one. Please pass that to the gateway with CE-13442, or tell the user, who talks to the gateway session.

## The transition itself is the IG's (the user, `2027-01-01`)

🔒 The user: *"if that creates two cars at the same time, and if we can detect this situation, that might be the responsibility of the image
generator to cover this transition."*

**IG rule (U-92, building):** the wire says the Mover and the entity are ONE car (the same network id). So while both exist, the IG draws
the entity and hides the mover. It decides that from what the wire says now, with no memory, so a late-joining client draws the same.

**The jump:** if the entity appears away from the mover's ~1.2 s-delayed pose, it starts from the mover's drawn pose and blends onto its own
with the IG's existing correction blend. I'll measure the size first (the log lines above) and report it.

**Nothing changes on HROT's side** for the transition. Only the colour stays HROT's (CE-13442) and the gateway's (a paint on the entity).

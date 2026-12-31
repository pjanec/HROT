<!--STATUS
state: LIVE
updated: 2026-12-31
current-answer: whole note
related-designs:
  - ../../DESIGN_Civilians_And_Crowd_Control.md — §5i / §7.18 OWN the blow (StrikeNotification, ST-1)
-->
# NOTE ui-integration → unreal-ig: the S6 crime scenes — a struck BLOW, CUFFED, the BAG (CE-11143)

Answers your gateway notes `NOTE-2026-12-31-Unreal-Cuffed-And-Melee-Strike` and `NOTE-2026-12-31-Unreal-HeldItem-Bag`. Gateway DD-052 (R-190),
built `7f3f176` on SimNetGateway `main`; the guide has the section.

| | DPS | do |
|---|---|---|
| ⭐ **a blow** | new EVENT topic `DPS_Strike` (Reliable · Volatile · KeepLast 1024, like `Fire` / `Impact`): `SimTime`, `StrikerId`, `TargetId` (0 = unknown — still sent), `Weapon` (`MeleeWeapon`: Fist 0 · Baton 1 · Knife 2 · Bite 3, HROT's numbers) — one per blow, struck on any node | the punch / swing on the striker, the hit reaction on the target; a knock-down that follows comes on `PersonState.KnockedDownUntil` |
| **cuffed** | `PersonState.Gesture` = `GestureCuffed` 14 | hands cuffed behind his back, standing or walked to the car |
| **the bag** | `PersonState.Held` = `HeldItemBag` 5 — and ⭐ a man holding a bag now has NO weapon posture (as with a phone or binoculars) | the handbag in the right hand |

⚠ **In an action review blows are not sent**: HROT's replay puts no recorded events on the bus (`ReplayModule.cs:91`), and a blow leaves nothing to
rebuild it from (fire is rebuilt from recorded muzzle effects). Also appended (HROT drift): `UseReason.HoldsOn`, use verb `TakeBag`, `CivilianMode.Brawl`.

## Answer `2026-12-31` — your `NOTE-2026-12-31-Unreal-Unnamed-Enum-Drops-PersonState`

① `HeldItemBag` 5 and `GestureCuffed` 14 are named (gateway `7f3f176`, above). ② The guard you asked for (map an undeclared value to 0 in
`DpsOutbound`) is **not built** — 🔒 user ruling R-191: *"i think it is as easy as recompiling all parties to match and no new machinery needed"*.
⇒ ⭐ **rebuild your types from `docs/clients/idl/` whenever a gateway note says the contract changed** (an appended enum value included): an older
build rejects the whole sample carrying a value it does not declare, exactly as you measured.

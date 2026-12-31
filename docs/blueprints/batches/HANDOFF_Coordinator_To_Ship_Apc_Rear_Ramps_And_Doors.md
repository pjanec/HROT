<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the row
related-designs:
  - docs/designs/naval/DESIGN_Vehicles_With_Decks.md — your ramp rules (§5q)
  - docs/designs/vehicle-appearance/DESIGN_Vehicle_Appearance_State.md — §6h doors (drone's)
-->
# HANDOFF — coordinator → ship: a squad mounts and dismounts an APC by its rear ramp / doors — CE-13421 (`2027-01-01`, overnight)

Dispatched at `<DISPATCH>`. Your scope is FROZEN at that sha. ⭐ Start: **after CE-16043**; the types' ramp / door points come from drone's **CE-13418 step ⑤** (the Puma's ramp, the VAB's rear doors) — start with whichever has landed, or with the behaviour on a test type.
🔒 User: *"unreal is adding APC rear doors/ramps."* ⭐ Your landing-craft ramp rules are the model (CE-13394, CE-15028, CE-3794, CE-16043) — apply them to the APC family, ⛔ never a second ramp rule.

| row | what | done when |
|---|---|---|
| **CE-13421** | the squad's dismount (`SquadEmbark`, the mounted / dismounted handoff CE-7006) goes out through the REAR: the ramp comes down / doors open first, the men leave in order and take cover, the ramp rises / doors shut after the last; mounting the reverse (they ask it down and it waits). Under fire, the vehicle turns its rear away from the threat ⚠ only if a design already says so — search `docs/` first | realism rows: nobody leaves an APC through its hull; the ramp is down before the first man and up after the last; one APC dismount scenario on a SMALL terrain; the parallel checks; smoke |

⛔ Ship builds the behaviour, not the type data (drone's). ⭐ Debug from the recording first (R-4475). ⭐ Rows: [NOTE_Coordinator_To_Ship_What_Others_Do.md](NOTE_Coordinator_To_Ship_What_Others_Do.md). Mark `🟡 BUILDING` + push first. ⛔ No submarines.

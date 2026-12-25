<!--STATUS
state: LIVE
updated: 2026-12-24
current-answer: whole file
related-designs:
  - DECISIONS_Tutorial.md — D-1, the tutorial lane's question, measurement and lean (read it first)
  - ../../DESIGN_Vehicles_With_Decks.md — boarding / passengers (check for the owning embark design; R-129 read-first)
-->
# HANDOFF coordinator → drone: CE-18022 — *Put aboard…* on a SQUAD puts its MEN aboard (D-1 option A, R-4440)

Dispatched at `5ddb2a600e` on `coordinator`. 🔒 User, `2026-12-24`: *"let's use ui and tutorial lanes, ship is busy, drone is idle"* → *"ok"* (to: approve A, drone
builds it). ⭐ You build it so the tutorial lane keeps walking T10 / T11; the tutorial lane re-runs T8a when you say so.

## The defect (measured by the tutorial lane — CE-18022 and `DECISIONS_Tutorial.md` D-1)
The editor's *Crew & cargo ▸ Seats ▸ Put aboard…* on **Infantry Squad 1** puts the SQUAD entity in the carrier's `PassengerBuffer` (and it saves);
at run time the nine men stay on the ground and walk to the objective (118.5 s on foot, the APC at the drop at 6.6 s) — the squad rides on paper only.
R-272 (`SquadManeuverRunner.cs` ~826): *"a unit never boards — its soldiers do"*.

## Do — option A
- *Put aboard…* on a UNIT embarks its **soldiers**: the form's `PutAboard` (`Hrot/Engine/Hrot.Presentation/Forms/HrotForms.cs` ~866, which already returns
  refusal reasons) fans out over the unit's members through the ONE embark seam (`Hrot/Engine/Hrot.Common/Orders/EmbarkOrders.cs:15` `Embark`) — ⛔ no second path.
- **Seats:** if the men do not all fit, refuse with a reason (*"9 men, 8 free seats"*) — never a silent partial embark (B as the fallback inside A).
- **Taking off:** the reverse (*take off*) on the unit takes its men off.
- Check behaviors' STATUS first — the embark seam and the squad's dismount are theirs (R-4436 exception for idle-lane help, R-4440); a row they started stays theirs.

## Done when
- Rails red-proved: a squad put aboard ⇒ its N men in the `PassengerBuffer`, the squad entity not; too few seats ⇒ the refusal, nothing embarked; take off ⇒ all off.
- `tut-8a-apc-dropoff` (the tutorial lane's key, 4/6 today) — run it: the squad rides and dismounts; and the existing embark scenarios stay green
  (`uc-convoy-hit`, `ua-air-assault`, `nv-speedboat-to-beach`).
- A NOTE to the tutorial lane: re-walk T8a's *Put aboard* take. As-built folded into the owning design. CE-18022 closed with the sha.

Ids: CE-18022 (moved to you); findings from your block (CE-15000…).

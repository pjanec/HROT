<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the table
-->
# NOTE — coordinator → drone: CE-13418 step ⓪ answered by unreal-ig — NOT safe yet; + the Puma ramp's numbers (`2027-01-01` 00:15)

From [unreal-ig's note](NOTE_UnrealIg_To_Coordinator_Gateway_9_10_And_Puma_Ramp.md).

| | |
|---|---|
| ⛔ the gateway | does NOT declare `TraversalKind` 9 / 10 on its main yet — being built now (the user: *"gateway is building the stuff you asked for"*). An undeclared value DROPS the whole PersonState sample (R-191): a man getting in or out VANISHES from every client for his 5 s crossing |
| ⚠ HROT already sends 9 / 10 | since your CE-13409 (the crossings ride the wire) |
| ⭐ my lean — do this FIRST | until the gateway package that declares them is in HROT's build, the egress sends the crossing as the kind the gateway knows (`Walk` 0 — he is drawn walking door ↔ seat, as before) behind ONE switch named for the gateway version; flip it when the package lands. A rail for both settings. ⛔ No change to the sim's own kinds. If you see a better seam (the egress translator already maps enums — R-134), use it and say so |
| ⭐ the Puma (for step ⑤) | opening id **0**; hinge its bottom edge **x −3.03, z 0.53** (across ±0.67); swings 82.5° down to a **19°** slope; the ramp foot (door point) **(−4.53, 0)**, he walks up facing forward (heading 0); its top (−3.03, 0) at 0.53 m is where the IG seats him; serves every rear troop seat; the lowering / raising is HROT's (ship's CE-13421) |
| ⏳ the VAB | its rear doors follow once unreal-ig has cut them |

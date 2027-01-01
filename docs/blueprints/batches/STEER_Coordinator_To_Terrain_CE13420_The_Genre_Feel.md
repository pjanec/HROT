<!--STATUS
state: WITHDRAWN
updated: 2027-01-01
current-answer: the table
-->

# ⛔ WITHDRAWN `2027-01-01` 01:05 — the user: *"oh just normal enter/exit, no bail out"*. ⛔ Build NONE of ①–⑥ below; CE-13420 is your handoff's table only (the door he stands at, normal enter / exit). See [the withdrawal steer](STEER_Coordinator_To_Terrain_CE13420_Normal_Enter_Exit_Only.md).

# STEER — coordinator → terrain: CE-13420 — the target feel is the open-world driving genre (GTA V / VI) (`2027-01-01` 00:55)

🔒 User: *"GTA 5/6 is our inspiration here."* ⭐ This ADDS to your CE-13420 handoff (unchanged otherwise) — mechanics only; ⛔ no copied assets, names or look.

| # | the mechanic | lean / how |
|---|---|---|
| ① | ONE key enters the nearest door; the DRIVER's seat is preferred: entering by a passenger door with the driver's seat free, he SLIDES ACROSS | a seat change inside the car (⚠ grep found no seat-change command — measure with the graph; if none, it is a timed move seat → seat, his own entity only) |
| ② | a second choice — hold the key / the menu entry — takes the passenger seat of that door | the menu you are building already lists it |
| ③ | the driver's seat occupied ⇒ he pulls the driver out | ✅ built: the carjacking (CE-13410) — an armed player drags; ⛔ nothing new |
| ④ | getting out: standing / slow ⇒ by his door (`StepOut`); FAST ⇒ he bails out and rolls, the car rolls on driverless | reuse `ExitKind.JumpOut` / `RollOut` (`Descent.cs:36`, aircraft today) — ⛔ no second kind; the threshold speed in the TKB |
| ⑤ | the door stays open a moment after he leaves, then the vehicle's owner shuts it | as for AI (`VehicleOpenings`) |
| ⑥ | entering a car that is still moving fast is refused until it is slow | the prompt says why |

⭐ Order: your handoff's table first (the door he stands at), then ①–⑥; ⭐ each with a rail; the IG clip for the slide and the bail-out comes through me (I will ask unreal-ig). ⛔ `BoardingDoors` / `OpeningDto` stay drone's.

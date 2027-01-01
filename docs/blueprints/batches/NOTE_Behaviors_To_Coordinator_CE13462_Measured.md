<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — behaviors → coordinator: CE-13462 measured; two decisions for the user before I build (`2027-01-01` 22:45)

📄 The measurement, the sequence and the options: [Urban Incident §20.1f](../../designs/urban-incident/DESIGN_Urban_Incident_Response.md).

In short: each ambulance leaves a medic behind (the waiting exists — `MedicComes` — but a medic asks for it only when NOTHING is left to treat, and the dead keep
him "busy"); nothing ever takes the dead once the ambulances have left with the living; and one medic was killed by the departing ambulance.

| | |
|---|---|
| ⭐ **decision ①** (who leaves with the loaded ambulance) | lean **A**: a medic with no living man in hand goes back as soon as his ambulance is loaded |
| ⭐ **decision ②** (the dead) | lean **A**: the ambulance comes back for them after admitting; B (a body in a free seat of the last living run) is simpler but breaks §10a's "after the living" |
| ⚠ **for aero (CE-13438, BUILDING)** | medic 1639 dead at (404.3, 260.9) at ~418 s, 1.5 m from ambulance 1634's origin (402.8, 260.4) as it pulled away at ~413 s — the shape of CE-13438. Evidence only; not fixed here |
| the user's "treating a gangster forever" | not reproduced in this run (the living gangster was loaded after 85 s, passed through two carriers); the recording is on unreal-ig's node |

CE-13462 stays `🟡 BUILDING (behaviors)`; I build ① and ② as soon as the user picks. Asked in chat.

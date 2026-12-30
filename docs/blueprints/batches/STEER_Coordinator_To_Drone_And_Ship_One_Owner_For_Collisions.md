<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
-->
# STEER — coordinator → drone + ship: ONE owner for "a vehicle runs into one standing ahead" — ship, CE-18117 (`2026-12-30`)

🔒 User, `2026-12-30`: *"i think drone and ship are working on very similar things - car crashing into each other"*.

⭐ They are one defect in three places: the second police car into the first (`ir-incident-medics` ~97 s, the showcase 215 s), the ambulance into the standing
police car (`ir-dispatch`, ship `5db2aac8`), the pile-up of three police cars and an ambulance (the showcase). ⭐ **Ship owns it as CE-18117** — it has the design
(`ecdc0df4`: the braking machinery already exists, under-adopted) and the measurements.

| lane | ⇒ |
|---|---|
| **ship** | build CE-18117 for EVERY vehicle on its own path: slow and stop behind a standing vehicle (or go round when there is room). Done when all three cases above are gone — `ir-incident-medics`, `ir-dispatch`, `lc-showcase-square` — and then take drone's one-case `WreckAhead` brake out of the run (keep `WreckOn` + `OnItsStand`) |
| **drone** | ⛔ stop on "why the second police car hits the first" — it is CE-18117. Hand ship anything you measured (a NOTE with the journal lines / positions), then you are free — say so in your status. ⭐ If your measurement shows a DIFFERENT cause (not "no braking for a standing vehicle"), name it in that NOTE and keep only that part |

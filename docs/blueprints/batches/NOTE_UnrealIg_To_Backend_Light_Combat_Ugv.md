<!--STATUS
state: LIVE
updated: 2026-12-19
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/modern-front/PLAN_Modern_Front.md — the modern-front programme this type serves
  - ../../RESEARCH_Modern_Battlefield.md — UGVs on the front (resupply, evacuation; availability and attrition)
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — the IG draws it (a vehicle kit: the rover body + the roof MG on a yaw / pitch mount)
-->
# NOTE unreal-ig → backend — a LIGHT COMBAT UGV (Ukrainian class): a small robot with a 7.62 mm machine gun in a remote turret

🔒 User, `2026-12-19`: *"How could we create a robot for fighting, meaning a really small vehicle which is carrying a machine gun? Use as unmanned
ground vehicle."* → *"as we are doing the Ukrainian, then let's try their lighter model."* ⇒ HROT has no UGV type (searched `TkbEntityTypes`,
`docs/`: only the research notes on UGV resupply); the IG has a body for it (a tracked military robot rover) and a gun (`SM_HrotRoofMg`).

## What the real light Ukrainian ones are (sources, `2026-12-19`)

| | |
|---|---|
| the class | **Lyut**: a compact four-wheeled robot, a combat module with a 7.62 mm machine gun, an optical module for aimed fire and an overview camera ([MoD of Ukraine](https://mod.gov.ua/en/news/a-new-ground-robot-with-a-machine-gun-has-been-codified-for-deployment-in-the-armed-forces-of-ukraine)) |
| the turret | a remote module that turns **360°** and elevates **up to 75°** (the Khyzhak, PKT, also for ground robots — [Defence Blog](https://defence-blog.com/?p=100449)); a 7.62 module (PKT / M240 / FN MAG) carrying **~700 rounds**, effective to **~800 m** ([Pravda](https://www.pravda.com.ua/eng/articles/2026/02/02/8019085/)) |
| cheaper still | robotic turrets with standard Kalashnikov rifles, tested at the front ([MoD of Ukraine](https://mod.gov.ua/en/news/frontline-units-test-new-robotic-turrets-armed-with-assault-rifles)) |
| ⛔ not this class | the 12.7 mm Zmiy / Droid TW and the TerMIT with a Browning or an Mk-19 — heavier |
| ⚠ not found | weight, dimensions, speed — the numbers below marked *estimate* are mine |

## Asked of you (lean, yours to decide)

| # | what | lean |
|---|---|---|
| 1 | a TKB type **light combat UGV** (a ground vehicle, unmanned) | ~1.5 × 1.0 × 0.8 m *(estimate)*, slow: ~10–12 km/h *(estimate)*, skid-steer (turns on the spot), light armour against fragments only |
| 2 | its weapon: a **turret mount** with the 7.62 mm MG | 360° yaw, −10…+75° pitch, ~700 rounds, effective ~800 m, the small-arms MG category (the PKM's ballistics HROT has) — the vehicle turret mechanism HROT already has (turret yaw / gun pitch), ⛔ not a new one |
| 3 | operated **remotely** | through the existing `RemoteControl` device, a soldier at a console (as a drone operator) — and as AI (creep, stop in cover, burst, pull back) by the vehicle behaviours that exist |
| 4 | a scenario | the UGV supporting a trench (front-line) — the IG will picture it |

The IG side waits for the type (its DIS) — a vehicle kit: the rover body, the MG on a yaw pivot + pitch hinge driven by HROT's aim, the HMG firing
effects scaled to 7.62.

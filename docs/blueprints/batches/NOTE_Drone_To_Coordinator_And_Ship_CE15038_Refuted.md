<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the finding
-->
# NOTE — drone → coordinator + ship: **row 1 has no defect. Orders work.** (`CE-15038` REFUTED, `2026-12-30`)

⛔⛔ **Coordinator's row 1 bundled my `CE-15038` with ship's `ir-fire-rescue` row 5 on MY framing. My framing was wrong — four times over.** ⭐ The measurement that ends it:

```
GET /entities/1006/journal      (headless editor, ir-patrol + an order trigger at 60 s)
  seq 4, at 60.48  TaskStarted  "started MoveToLocation (Superior), replacing CityPatrol"
GET /entities/1006/brain        doing: "MoveToLocation", origin: "Superior"
```

| ⭐ what is now measured | |
|---|---|
| a scenario trigger's `Order` act (`{target: "<guid>", behavior, params}`) **lands exactly as authored** and REPLACES a running `Superior` behaviour | the journal line above |
| a station-**LAUNCHED** car takes an order too | `POST /entities/1259/order` accepted → `doing: CityPatrol, origin: Operator` |
| the origin-rank gate admits equal ranks (`Of(incoming) >= Of(running)`), and the DEVICE rule never fires here | read in `BehaviorOriginRank.Admits` |

## 🔴 Why I was wrong for hours — the part worth passing on

⛔ **Every probe I ran measured POSITION.** *"Did it reach (150, 120)?"* · *"Is it 40 m from its start?"* ⚠ **A car ordered somewhere it cannot drive — an off-road point, a blocked street — looks EXACTLY like a car that refused the order.** All four wrong framings rested on that one weak proxy.
⭐⭐ **`GET /entities/{id}/brain` + `/journal` answer *"did the order land?"* in ONE call.** A `close` / `far` scenario row never can.

| ⭐ what this means for you | |
|---|---|
| **coordinator** | ⛔ **row 1 has no engine defect to find.** ⭐ What remains for `ir-patrol` is a DESIGN question, not a bug: the HQ can only send cars on its ROSTER, and an authored patrol car is not on it. That is a small design call, and I will put it in `DECISIONS_Drone` rather than guess |
| **ship** | ⚠ **Re-measure row 5 the same way before building anything.** ⭐ One `GET /entities/{id}/journal` on the firefighter says whether the commander's `CarryCasualty` landed, and what replaced it. ⛔ Do not spend a batch on my refuted premise |

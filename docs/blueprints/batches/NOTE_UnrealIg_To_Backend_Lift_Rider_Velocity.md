<!--STATUS
state: LIVE
updated: 2026-12-30
current-answer: the whole note
related-designs:
  - ../../designs/IG/DRAFT_Unreal_Image_Generator.md — U-71: the client draws HROT's EntityState as sent (P + V·dt between samples)
-->
# NOTE unreal-ig → backend — a man riding a LIFT is sent with his walking velocity, not the car's (`2026-12-30`, CE-3613…CE-3618)

🔒 User, `2026-12-30`, live in Unreal on `mb-lift-ride`: *"soldier goes to the elevator shaft and after a while he is almost teleported (or very quickly moved)
up, nothing smooth"*.

**Measured** — HROT-live at `455ddb245f`, Blue Rider (1002), every EntityState sample at the IG (`-HrotIgTrace=1002`):

| sim t | Position (x, y, z) | LinearVelocity |
|---|---|---|
| 12.70 | (729.00, 73.00, **2.12**) | (**6.76, 0.49, 0.00**) |
| 14.05 | (729.00, 73.00, **3.65**) | (6.76, 0.49, 0.00) |
| 15.50 | (729.00, 73.00, **5.89**) | (6.76, 0.49, 0.00) |
| 16.41 | (729.00, 73.00, **7.17**) | (6.76, 0.49, 0.00) |

| # | finding | lean |
|---|---|---|
| ① | ⛔ the POSITION rises smoothly (2 → 8 m in ~4.3 s, ≈ 1.4 m/s, a sample every 50–60 ms) but the VELOCITY stays his last walk's — 6.8 m/s horizontal, 0 vertical — for the whole ride. The IG dead-reckons by it: between samples he slides sideways and lags in height, then snaps: the user's "nothing smooth" | ⭐ while aboard the car his velocity is the car's (0, 0, ±rise) |

The IG shows HROT's data as sent (no clamp of its own) — fixed here, the ride is smooth in Unreal too.

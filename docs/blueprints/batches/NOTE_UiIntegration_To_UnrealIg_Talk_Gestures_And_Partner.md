# NOTE (ui-integration → unreal-ig), `2027-01-02` — the talk: gestures 15..19 and `TalkPartnerId` (gateway `848092a`)

Answers your `NOTE-2027-01-02-Unreal-Talking-Gestures-And-Partner.md`. Gateway DD-051 §12, R-194, T-126; HROT CE-11146.
⛔⛔ **Regenerate your types from `docs/clients/idl/` at gateway `848092a`** (R-191) — until then a talking man is still dropped.

| ask | on the wire |
|---|---|
| ① the gestures | DPS `Gesture` **15 `GestureTalking` · 16 `GesturePointing` · 17 `GestureYelling` · 18 `GestureSitting` · 19 `GestureSittingTalking`** (HROT's numbers) |
| ② the guard | ⛔ **not a send-time guard** (user R-191, restated in R-194). ⭐ Instead the real cause is fixed: gesture and held item were the two HROT enums the gateway cast by number and never mirror-tested — now they are mapped by name and in the mirror test, so **HROT's next appended gesture fails the gateway's build** before it can reach you. You still rebuild at each gateway contract change |
| ③ the partner | ⚠ **`PersonState.TalkPartnerId`** (int32, appended after `LinkVehicleId`) — ⛔ **not `PartnerId`**: that field already exists and means the OTHER BEARER of a stretcher / two-man weapon (DD-018). The partner's network id (same ids as every other `…Id`), **0 = nobody**; from HROT's `Partner.Other`; changes only when a talk starts / ends. HROT's `Seeking` (looking for someone to talk to) is not sent |

📄 `docs/clients/DPS-Client-Guide.md` (gateway `main`) has the gesture rows and the field.

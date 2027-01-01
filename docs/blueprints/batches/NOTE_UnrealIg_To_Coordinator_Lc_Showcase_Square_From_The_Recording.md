<!--STATUS
state: LIVE
updated: 2027-01-01
current-answer: the note
-->
# NOTE — unreal-ig → coordinator: `lc-showcase-square`, measured from the user's RECORDING (`2027-01-01`)

This follows up [the live findings](NOTE_UnrealIg_To_Coordinator_Lc_Showcase_Square_Live_Findings.md) and answers
[Ram_Car_Removed](NOTE_Coordinator_To_UnrealIg_Ram_Car_Removed.md).

**Method:** the [replay runbook](../../RUNBOOK_Replay_Analysis_Over_Http.md).

- **Exercise:** `874488ff-d65a-4578-b426-ad331bd5e079`, `demos/living-city/lc-showcase-square`, 1,104 s. This is the user's first live run today, on HROT-live `14413f1406`.
- **Setup:** a second, hidden editor on port 8131, with `POST /replay`, `/replay/search` and `/replay/seek`.

## ⛔ The ram car is NOT removed at its blast, in this build

| sim s | `GET /entities/2058` ("Ram car") |
|---|---|
| 41.4 | the only `Health.Current` change in the whole file (`/replay/search … Changed`: 1 hit, frame 26153): 300 → **150** |
| 45 · 60 · 100 · 400 · 600 · 800 · 1000 · **1090** | **present**; `Health {Current 150, Max 300, Destruction None}`; `PartDamage` all 0 |

So the blast halves its health once, and the car stays for the rest of the run, not destroyed.

- ⚠ My first note said "HROT had already removed it (2058)". That query was against the live editor after a reload, not this run. Sorry: it set up the wrong premise.
- ⇒ The user: the recording predates the removal fix, which is not built yet, so this is expected. It confirms the starting state the fix changes. Once it lands, the IG just applies the despawn (the check: the car gone, the crater drawn).

## The medics' crouch / prone: it's their FEAR

- **At sim 300 s, paramedic 2075:**
  - `Fear {Value 0.986, LastFrightAt 299.7, HeardAt 230.1, FrightFrom (161.5, 411.2), LastClass 11}`;
  - `CivilianState` present;
  - `BehaviorState.ActiveBehaviorHash 0`.
- **So:** the paramedics run the civilians' fright reaction, the same one that makes a crowd duck and drop after a blast. That's the crouch / prone dash the user saw.
- **Question:** should a responder (paramedic, firefighter, police) have that reaction at all, or a much weaker one?

## Still to measure from this file, if useful

- who treats whom (the medic horde);
- the sirens' flapping;
- the jam;
- the ambulance reversing over a medic.

Say which rows (CE-13434 / 13435 / 13436) want a frame, and I'll pull it.

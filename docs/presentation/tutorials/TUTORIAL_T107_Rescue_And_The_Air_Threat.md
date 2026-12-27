<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: §1 what it teaches · §2 the INVENTORY · §3 takes (to be walked)
related-designs:
  - docs/presentation/PLAN_Tutorials.md — §1 what done means · §2e R97 (this row, CE-13283)
  - docs/blueprints/batches/HANDOFF_Coordinator_To_Tutorial_Tutorials_Batch_11.md — batch 11 row 5 (dispatched at `c3f1a9ee94`)
  - docs/presentation/tutorials/TUTORIAL_T10_Air_Assault_And_The_Drop.md — the helicopter's Unload/Drop gestures this row reuses
-->
# T107 — Rescue and the air threat  *(batch 11 row 5, CE-13283)*

## 1 · ⭐ What it teaches — **everyone comes back, and the radar is a weapon that can be seen**

| | |
|---|---|
| ⭐⭐⭐ **the rescue is checked by COUNTING** | `ua-air-rescue` (9): down within 12 m of the LZ · holds on the ground · the squad dismounts *(the Medic is out)* · a man **picks the pilot up** *(aboard a carrier)* · ⭐⭐ **`4 crew + 5 men + pilot = 10 aboard`** · *Leader is back aboard* ⇒ ⛔ a lift-off that left anyone behind cannot pass |
| ⭐⭐⭐ **a SAM is a SEQUENCE the target can hear** | `sam-site` (8): cued → *the radar comes on* → **warned `SEARCHED`** → **warned `TRACKED` BEFORE the first launch** → *a salvo (2+)* → ⭐⭐ **the radar goes OFF after the launch** *(relocating, or destroyed)* ⇒ ⭐ shoot-and-scoot, and the warnings are ordered |
| ⭐⭐ **and it knows what NOT to shoot** | **`the FPV is never fired at (below the seeker's lock floor)`** ⇒ ⛔ a SAM that fired at everything would fail — ⭐ the restraint is the row |
| ⭐ **two fighters merge and one dies** | `ac-dogfight-1v1` |

## 2 · ⭐⭐ INVENTORY

⭐ **Graph:** `search_graph {"name_pattern":".*Sam.*Site.*|.*RadarWarn.*|.*SeekerLock.*|.*AirRescue.*","label":"Class"}` → **2**, both the
*receiving* half: **`RadarWarning`** (`FDP/Toolkits/Fdp.Toolkits/Perception/Radar/RadarComponents.cs`) and
**`RadarWarningReceiverSystem`** (`…/Perception/Systems/`).
⇒ ⭐⭐⭐ **the warnings the model asserts are a real receiver, not a scenario fiction** — ⭐ `SEARCHED` and `TRACKED` are states a target *holds*,
which is why their ORDER can be asserted against the launch.
⛔ **No `SamSite`, no `SeekerLock`, no `AirRescue` class** — ⇒ the site, the lock floor and the rescue are **composed from parts**, not types:
⚠ the seeker's lock floor is certainly **data** and this query cannot reach it *(the T26 lesson — backend corrected me there)*.

### ✅ Models — **3 of 3 · 25 rows · 0 failures**

| | |
|---|---|
| ✅ **`ua-air-rescue` 14/14** | the LZ, the dismount, the pickup, and **the count** *(10 aboard)* — nobody left behind |
| ✅ **`sam-site` 7/7** | ⭐ the whole ordered sequence — `SEARCHED` → `TRACKED` **before** the launch → salvo → radar **off** — ⭐⭐ **and the FPV never fired at** |
| ✅ **`ac-dogfight-1v1` 4/4** | close to 2 km (14 s) · a shot inside 120 s (16.35 s) · one shot down (231.5 s) · **the fight stays over the map** |

⇒ ⭐⭐ **Every lesson in §1 is carried by a green row** — ⭐ the strongest model set of batch 11.

## 3 · Takes — ⏳ to be walked

⭐ The helicopter half reuses **T10's `Unload` / `Hold` gestures** (T10 §3) — ⭐ a reader who did T10 already knows the controls; what is new here is
**the count**: the walk should show the aboard-tally before and after, because that is how the model judges it.

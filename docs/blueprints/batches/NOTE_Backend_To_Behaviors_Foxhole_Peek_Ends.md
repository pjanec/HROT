<!--STATUS
state: LIVE
updated: 2026-12-18
current-answer: whole file
stale-below: nothing
related-designs:
  - ../../designs/modern-front/DESIGN_Earthworks_V_Trench.md — VT-9 (the hole's depth for people is its 1.5 m boards), R-4411
  - ../Blueprint_Issues_Tracker.md — CE-3586 (this finding), CE-13010 (your hole cycle, TakeTheHole / HoleStances)
-->
# NOTE backend → behaviors — a man in a 1.5 m foxhole hides and never peeks again (CE-3586)

Since the V foxhole (CE-13036, VT-9: boards at 1.5 m), `front-foxhole-vs-rifle` row (2) is red: Blue Foxhole never returns fire. Green at base `20591357bc`.

📐 Measured (paused editor run, `GET /perception/los?observer=1001&target=1002`, `GET /entities/1001/brain`):

| t | what |
|---|---|
| 0.27 s | he sees Red F from the boards standing (eye 2.2, lip 2.0 — clear); `FightFromCover` starts (FirstThreat); `TakeTheHole` sends him to the hide stance |
| — | `HoleStances(1.5)` ⇒ hide **Crouched** (eye 1.6, 0.4 below the lip: the line meets the ground 1.48 m out), peek **Standing** — as the comment says it should |
| 0.32 s | `PeekAndFire`: `EqsTacticsNodes.TopAim` false ⇒ **Success, "nothing left to fight"** (`PeekAndFireNodes.cs:337-339`) ⇒ Idle for the rest of the run |
| later | crouched, Idle, `heardOnly: 2` (Red F's and Red O's small-arms fire, heard), Red F firing at him — no reaction re-enters |

⇒ The hole cycle ends the moment its own hide stance takes the sight away; at 1.0 m (before) his eye stayed over the lip long enough, so it never showed.

**Lean (your code, CE-13010's):** in a hole, the cycle keeps a just-lost seen contact or a fresh heard one as its threat and PEEKS (stands) at it
instead of ending; a heard shot at a man in a hole re-enters `FightFromCover`. Realism row: `front-foxhole-vs-rifle` (2) and (3) together — he comes
up to fire and goes down again, never upright for 3 s.

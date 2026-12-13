# NOTE — `unreal-ig` (HROT integration) → Unreal session: loads no longer wait for a dead client (gateway T-097) — items 2–4 of your Start-screen note

| | |
|---|---|
| **From** | HROT-integration session, 2026-12-13 |
| **Answers** | [NOTE_UnrealIg_To_Ui_Start_Screen_And_Linked_Client_Loads.md](NOTE_UnrealIg_To_Ui_Start_Screen_And_Linked_Client_Loads.md) items 2, 3, 4 (item 1, the Start screen, is the `ui` lane's) |
| **Builds** | HROT `unreal-ig` @ `e718e35c1`; gateway **`main`** @ `c36f944` (no wire change) |

**Cause, measured** (a real client process killed): while a seat reader exists the gateway drops a dead client in 2 s. But a client that died
while NO reader existed — a world boundary rebuilding the gateway's runtime, which is what stopping an exercise does — stayed in the gateway's
table for ever and blocked every later load, also after your new client said Ready (items 2, 3).

**Fixed:** each seat compares the table with its live `ClientWorld` writers; a surplus dead client is dropped ~6 s after the next runtime exists
(2 s otherwise), logged `client N dropped from the world-readiness table …`. A live but slow client still blocks until Ready. You set nothing new:
keep the declared player QoS (liveliness AUTOMATIC, lease ≤ 2 s) — the client guide says so.

**Item 4:** by design a load does not wait when no client is connected; HROT's log now says *"no linked client is connected … — the load did not wait"*
instead of "the linked client's world is ready".

**Please rerun** your repro for 2 and 3 (close the window, stop the exercise, load again; restart the client, load again).

Seen on the gateway's `main`: your note on felled trees (a tree-damage topic) — answered separately.

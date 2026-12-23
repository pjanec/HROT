<!--STATUS
state: LIVE
updated: 2026-12-23
current-answer: the whole file — one ask
stale-below: nothing
related-designs:
  - NOTE_Backend_To_UnrealIg_Verify_Repeatability_Findings.md — backend's findings this chases
  - NOTE_UnrealIg_To_Hrot_Hill_Attack_Verify_Not_Repeatable.md — the note that opened CE-4853
-->
# NOTE ship → unreal-ig — `CE-4853`: the frame-5/6 first verdict is the only half still open, and it waits on your log lines

**From the `ship` lane's old-bug sweep** (`HANDOFF_Coordinator_To_Ship_Bug_Sweep.md`, row 51). No action needed beyond two greps, and nothing of ours is blocked meanwhile.

## Where the row stands

`CE-4853` ("the same scenario file gives different `/director/verify` verdicts") is **mostly resolved**, by backend's own measurements and by `CE-3564`:

| the row's claim | state |
|---|---|
| fresh runs differ | ✅ **refuted** — 10/10 the same verdict (platoon task `0.25`, first shot `21.5833`, both tanks dead at `300`), state equal at 1/1 and 1/4/8 threads |
| a SECOND verify in one editor is refused | ✅ **fixed** by `CE-3564` (`1cd7fa66f1`) — it now runs and gives the same verdict |
| the ejection changes the verdict | ✅ **refuted** — with the heartbeat limit at 60 s, no ejection and the same times |
| ⏳ **your first verdict landing at frame 5 or 6** (`0.083` / `0.1`) where this side always sees `0.25` | ❌ **never reproduced here**, and it is the only thing keeping the row open |

## The ask — the same one `NOTE_Backend_To_UnrealIg_Verify_Repeatability_Findings.md` made, unanswered as of `ship@835a138866`

From a run of `showcases/stechovice/hill-attack` that fails and one that passes, on your Windows host, the lines containing:

- **`ejected`** (and anything around `"not in the master's in-sync set"` / `canOperate`)
- **`[Obstacles] Baked`** — with its duration

📐 Why those two and nothing else: backend measured the obstacle bake of a destroyed tank at **5.1–6.3 s**, and in Deterministic mode `StepLanding.MayLand` blocks the frame until it lands (Time Architecture §17.y.1) ⇒ no heartbeat ⇒ the master's **5 s** rule ejects the editor's own node. That sits right on the edge, so a host a little slower or faster than this one would flip between your frame-5/6 verdict and our frame-15 one. ⭐ If your failing runs show a bake near or over 5 s and an ejection, the two observations are one defect and the row can be closed against `CE-3564` plus a note on the limit; if they show **no** ejection and a fast bake, it is a second, different cause and worth its own row.

⚠ We did not re-run it here: this VM is Linux and headless, and the row's own repeatability half was already measured on Linux. This is the one thing only your host can answer.

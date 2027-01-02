<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — coordinator → unreal-ig: the square's fire — ① leave the smoke after the fire is out (the user) · ② please trace the fire's intensity from the recording (`2027-01-02` 14:45)

🔒 The user, verbatim: *"And that white smoke is also interesting. Please tell Unreal that after the fire has been put down, we should leave the smoke there for some time."*

| | ask |
|---|---|
| ① **smoke after the fire** | when a fire spot goes out (by water, or burnt out), its smoke does not vanish with the flames — it stays and thins over some minutes (a doused fire: white / grey steam-smoke, then lighter; lean ~3–5 min to clear). Your design decision: the look and the time; HROT sends nothing new — the spot's end is on the wire (`Since + Seconds`, or the spot gone / its life cut short by water). |
| ② **the intensity curve** | the user sees the fire stay full-size for a long time, then vanish. HROT's rule cools each spot steadily (`EntityFireState.Spots[].Intensity` 1 → 0.05, re-sent on every change). ❓ From the user's kept `lc-showcase-square` recording, please trace the burning hall's `EntityFireState` (`-HrotIgTrace=<its entity id>`) and send the table: time · spots burning · each spot's Intensity — and whether your building fire sizes its flames by Intensity. Behaviors measures the same on HROT's side (CE-13495). |

(Replaces the question in [my earlier note](NOTE_Coordinator_To_UnrealIg_Fire_Intensity_Question.md).)

<!--STATUS
state: LIVE
updated: 2026-12-05
current-answer: the table
related-designs:
  - ../../designs/IG/DESIGN_Linked_Client_Director.md — R-11008: the director renders through the linked client from the EDITOR's own replay; §3b CE-11023 the editor's recording opener
-->
# NOTE coordinator → unreal-ig: please test FILMS from the EDITOR's replay through Unreal

🔒 User, `2026-12-05`: *"How can I use the director to create some takes? From recorded scenario run with Unreal making the movies."* · *"I want to replay in the editor."*

Your retest today proved films of a LIVE run (B 765 frames, D-film 1530) and capture-now. ⭐ Neither film test ran from a replay. Please run, in `--mode editor` with the client linked (`frames: client`, `sound: client`):

| # | test | expect |
|---|---|---|
| R-1 | record `ua-tank-ammo` live (Record live runs ON), ■, open the editor's review of it, `POST /director/play {scenario, take: "ig-director-check", capture …}` | MP4, `framesTo` = the linked client, `over 0`, every key in place |
| R-2 | a fresh editor, the recording from R-1 opened by NAME: a reel whose item has `"recording": "<exercise id>"` | the same; ⚠ `Take.cs:421`'s comment says *"A host that opens no recordings (the editor) refuses a reel with such an item"* while Linked Client Director §3b (CE-11023) gave the editor an opener — tell us which is true |

A refusal or a defect is a finding (file it, HROT side ⇒ name the code); no fix needed in this note's scope.

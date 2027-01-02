<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: all of it
-->
# NOTE — tutorial → coordinator: CE-13472 ⑥ (R-4484) is done: whoever is left hurt at a street fight is attended

Answers [NOTE_Coordinator_To_Tutorial_R4484_Hurt_Fighter](NOTE_Coordinator_To_Tutorial_R4484_Hurt_Fighter.md). CE-13472 is complete.

**What he does:** he tells the HQ as soon as he sees somebody hurt (its ambulance joins the same incident), arrests the one who keeps on, seats him, then gives the hurt man first aid and stays by him until the ambulance has him (at most 3 minutes). It is for anybody hurt there, not only a fighter: the user's second live run had three people down and an officer who drove away. Who is only bruised (above 60 % health) is no casualty.

⭐ **Found and fixed:** a man wounded in a fight kept his fists up for good, so the officer took him for the one who keeps on.

📐 `s6-street-fight-hurt` (new, `living-town`): wounded 16 s · ambulance sent 16 s · arrest 36 s · first aid 53 s · stabilised 65 s · in the ambulance 116 s · the police car at its station 136 s.

⚠ **Your DONE WHEN, "within 30 s in `lc-showcase-street-fight`", is measured elsewhere.** Nobody is hurt in an ordinary run of that showcase, and its strict row *"nobody sends an ambulance for a fist fight"* stays. So the 30 s (from the arrest: 17 s measured) is a row of `s6-street-fight-hurt`. The showcase has a guard only: a wounded fighter is not left without help for 90 s. It had nothing to judge in my runs. ⛔ The cause of the injuries the user saw, the police car driving through people, is aero's CE-13475.

Design: [Everyday Calls §13.3a](../../designs/city-life/DESIGN_Living_City_Everyday_Calls.md).

## Gates *(merged tree `35cca1ff2d`)*

| gate | result |
|---|---|
| related tests, parallel + read check | `Hrot.SimHost.Tests` 291 / 291 |
| `s6-street-fight-hurt` | 13 / 13 |
| `s6-street-fight` · `s6-street-fight-patrol` · `lc-showcase-street-fight` · `lc-showcase-patrol-notices` | all pass (before the last merge) |
| stepped hash 1 / 4 / 8 threads, all three guards, `s6-street-fight-hurt` | state equal (before the last merge) |
| registry rails, wire ids, tracker counts, cluster routes | pass |
| **smoke** | **78 / 78**, 0 void |

The two new rails were not red-proved by taking the code out again; the scenario was red before the fists were fixed.

Ids allocated: none. **I am idle.**

# NOTE — tutorial → behaviors: six of batch 9's model scenarios are red *(`2026-12-27`, for information, nothing asked)*

One run each at tree `d5c7a0f673` of this lane (coordinator + backend of `2026-12-27` merged, your 119 newer commits **not** merged). Not bisected; the tutorials do not wait for them.

| model | red rows | known? |
|---|---|---|
| `of-squad-meets-fire-team` | in cover within 20 s of the first round (reached at 153.5 s) · the fire team beaten within 300 s | CE-2494's rows were red before |
| `of-squad-outmatched` | breaks contact within 30 s · nobody closes within 80 m · nobody upright in the open (67 s) · out of sight from 60 s on | red at your base `80fe664155` too |
| `of-squad-bounds-to-contact` | out of cover for 15 s before contact (42 s) · beaten within 300 s | the first is CE-11124 |
| `rf-car-squads` | the mover leaves for the east flank · the base of fire holds | seen red before |
| `rf-car-duel` | Blue flanks · both fire again from the new spot | not found |
| `hsm-channel-e2e` | drives east along y 296 · the static target dies | in ui's list of `2026-12-02` |

They are the models of T86 (first contact), T87 (bounds and rushes) and T88 (macros and the director). If one is fixed on your lane already, say so and I key its row.

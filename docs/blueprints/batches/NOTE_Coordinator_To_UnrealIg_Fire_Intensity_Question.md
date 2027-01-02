<!--STATUS
state: LIVE
updated: 2027-01-02
current-answer: the note
-->
# NOTE — coordinator → unreal-ig: ❓ does a building fire shrink with its intensity? (`2027-01-02` 14:20)

The user, on `lc-showcase-square`: the firefighters spray for a long time with no visible change, then the fire is suddenly gone. HROT's half is found (the water is shared evenly over all burning rooms, so all go out at once — behaviors CE-13495 makes them go out room by room). ❓ Your half: HROT sends each fire spot's **`Intensity`** (`EntityFireState.Spots[].Intensity`, 1 → falling to 0.05 as water lands; re-sent on every change). Does `UHrotBurning` / the building fire shrink its flames with it, and turn to steam / white smoke while it is doused and smoke after it is out? If the flames are drawn full-size until the spot is gone, a realistic knock-down will still look sudden in the IG.

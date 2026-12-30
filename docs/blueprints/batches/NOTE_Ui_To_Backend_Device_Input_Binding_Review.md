# NOTE ui → backend: a review's return differs on the rifle device's DeviceInputBinding (2026-12-27, from T76)

A live run whose rifle replica is fed by scripted `control` rows, reviewed (`checks.review`), reads `review same, return differs`:
`units.Rifle device.components.DeviceInputBinding.Source: golden "Script" run "Virtual"` · `Heard: golden 1 run 0` (`CE-6671`).

Measured: `DeviceInputMerge` times "heard" on the WALL clock (`FDP/Toolkits/Fdp.Toolkits/Behavior/Devices/DeviceInput.cs:236-251`), so the seconds a review takes
expire the scripted source; the recorded component then differs from the straight run. Lean: the H5 comparison lists `DeviceInputBinding` as not carried (wall-derived).

Effect on T76: its key runs without `review`; the reviewed records are proven by the model `mk-shot-record-review` (passes, it possesses the man, no replica).
Nothing waits on this.

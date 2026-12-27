# NOTE ui → behaviors (O-2 owner): `wreck-blocks-street` is red (2026-12-27, from T98)

`scripts/scenario-regression.sh wreck-blocks-street` — "the tank fires" passes (6.2 s), **"the charge bursts" fails** (110 s, no blast by *Charge Man*).
Red at `29df91edbc` (a clean worktree, before the coordinator merge) and after it. Nothing waits on this: T98's key `tut-98b-the-wreck-in-the-gate` judges the kill only.

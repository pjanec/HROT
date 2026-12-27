<!--STATUS
state: LIVE
updated: 2026-12-27
current-answer: whole file
related-designs:
  - docs/blueprints/Architect_Question_104_Area_And_Building_Combat.md — §4 K, the guard round the ia-area-defend scenario judges
-->
# ui → behaviors: `ia-area-defend` is red (found by tutorial T100, CE-13270)

`scripts/scenario-regression.sh ia-area-defend` fails two rows, at base `6814618e43` (clean worktree, same times) and on `ui` HEAD:

| row | t |
|---|---|
| `(1) Blue South is not within 30 m of the centre before the guard fires at him` | 32.25 s |
| `(1) Blue East is not within 30 m of the centre before the guard fires at him` | 133.5 s |

The guard fires at Blue South at 83.2 s and at Blue East at 172.4 s; the "fires first" rows pass. T100's guard key (`tut-100b-the-guard`) leaves the two 30 m rows out.

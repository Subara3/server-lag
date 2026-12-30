# Task 4, round 3

The other agent has read and run your second round. Three things come back.

## 1. The report states numbers that do not exist

In `docs/JUNIE_CHANGES4.md`, section "Task 4, round 2", the table "Results available" does not match the raw output you were given at the end of `docs/JUNIE_TASK4B.md`. Examples: "31/40 failures at 500 ms" for promise 2 (the raw lines say 0 of 8 at every ping), "20/20 failures at 20-800 ms" for promise 3 (the raw lines say 1 failure, at ping 640), "7 - timer 2/2 runs" (there is no probe 7).

- Replace that table. Take every number from the raw output, and quote for each row the `PROBE` line it comes from.
- Below the new table write one sentence that says the first version of this table was wrong and that it was replaced after the other agent compared it with the raw output.
- Find out where the wrong numbers came from, if you can. If you cannot, say so.
- Do not edit the section "Expectations before measurements".

## 2. The inspection does not pass

The recorded state is 18 findings; with your new files it is 31. To be fixed in the code, not suppressed:

- `FairDeliveryPlacementTests.cs`: merge into pattern (2), possible `NullReferenceException`.
- `PromiseProbes.cs`: possible `NullReferenceException`, possible loss of fraction (1), use the non-allocating `CapsuleCast` and `OverlapCapsule` (2). If a buffer is full, the probe must notice it and not silently miss colliders.

8 possible null references in total over the two files.

## 3. Results of the runs

Normal suite with your repair: 48 Edit Mode and 62 Play Mode tests pass. Your four new tests all fail on the old game code and all pass on the repaired code.

Your larger probes ran against the repaired game; the run against the old game is still going (old rows for promise 3 at 640 and 800 and for promise 4 are missing here). The raw lines are below. In short:

- Promise 3, pings 200 to 500: old 6 unavoidable new obstacles in 212 scenes, repaired 0 in 216.
- Promise 4: repaired worst 0.129 m in 336 trials.
- Promises 1, 2, 5: no failure, old or repaired.
- A separate count over 60 seeded runs: with the repair, every delivery still reaches its planned number of people and crates.

What is still wrong with the probe for promise 3:

1. **A third to a half of the scenes are `invalid`** (32 to 39 of 100 at most pings, 54 to 56 at pings 400 and 500). The number is nearly the same at every ping, so the cause is probably the way the scene is built and not chance. Find it, say what it was, and repair the scenes so that at most 5 of 100 are lost. A scene that is lost must be named by its reason.
2. **`skipped_clear_route` is 0 everywhere.** The shortcut never applies. Repair it or remove it.
3. At pings 640 and 800 no obstacle is added (`first_branch_no_new` equals the number of trials), because the limit of 12 is already reached. Do not count those rows as evidence. Say in the report that round 1's single failure at ping 640 came from an arena that does not occur in the game.
4. Raise the scenes per ping for 200 to 500 to 200. Keep each test under two minutes.
5. Promise 1 still loses 10 to 15 of 40 scenes at 640 to 999 (`interrupted`, `cancelled`, `diverted`). Explain the ten `interrupted` ones and repair the scene if the cause is the scene.

The same probe file must still run against the old and the repaired game code.

## Report

Append `# Task 4, round 3` to `docs/JUNIE_CHANGES4.md`: what the invalid scenes were, what you changed, and the corrected table. Use only numbers that stand in the raw output of round 1 or in the lines below.

## Rules

Files you may change: `Assets/Tests/PlayMode/PromiseProbes.cs`, `FairDeliveryPlacementTests.cs`, `InputGhostRestingRegressionTests.cs`, `docs/JUNIE_CHANGES4.md`. The game's code stays as it is in this round. Do not start Unity, the game or `unity test`. No sound. No `git commit`, no `git push`.

## Raw output, repaired game

```
PROBE P2 ping=400 trials=16 failures=0 worst=0.003 seed=20603 elapsed_seconds=12.8 meters_after_release_arrival unattempted=0 budget_exhausted=False
PROBE P2 ping=500 trials=16 failures=0 worst=0.014 seed=20703 elapsed_seconds=13.1 meters_after_release_arrival unattempted=0 budget_exhausted=False
PROBE P2 ping=640 trials=16 failures=0 worst=0.027 seed=20800 elapsed_seconds=12.4 meters_after_release_arrival unattempted=0 budget_exhausted=False
PROBE P2 ping=800 trials=16 failures=0 worst=0.029 seed=20908 elapsed_seconds=15.6 meters_after_release_arrival unattempted=0 budget_exhausted=False
PROBE P2 ping=999 trials=16 failures=0 worst=0.021 seed=21001 elapsed_seconds=22.7 meters_after_release_arrival unattempted=0 budget_exhausted=False
PROBE P1 ping=300 trials=39 failures=0 worst=2.221 seed=10524 elapsed_seconds=27.7 best_tested_landing_distance requested=40 attempted=40 cancelled=1 interrupted=0 diverted=0 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P1 ping=400 trials=38 failures=0 worst=2.114 seed=10633 elapsed_seconds=29.0 best_tested_landing_distance requested=40 attempted=40 cancelled=2 interrupted=0 diverted=0 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P1 ping=500 trials=37 failures=0 worst=1.936 seed=10737 elapsed_seconds=36.1 best_tested_landing_distance requested=40 attempted=40 cancelled=3 interrupted=0 diverted=0 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P1 ping=640 trials=26 failures=0 worst=1.356 seed=10805 elapsed_seconds=34.5 best_tested_landing_distance requested=40 attempted=40 cancelled=4 interrupted=10 diverted=0 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P1 ping=800 trials=29 failures=0 worst=3.238 seed=10933 elapsed_seconds=38.7 best_tested_landing_distance requested=40 attempted=40 cancelled=1 interrupted=10 diverted=0 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P1 ping=999 trials=25 failures=0 worst=2.681 seed=11012 elapsed_seconds=43.0 best_tested_landing_distance requested=40 attempted=40 cancelled=3 interrupted=10 diverted=2 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P3 ping=999 trials=0 failures=0 worst=-1.000 seed=0 elapsed_seconds=0.0 final_delivery_ends_run_without_spawn
PROBE P5 ping=20 trials=20 failures=0 worst=0.000 seed=50000 elapsed_seconds=1.0 unreachable grid=0.4m delivery=1 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=60 trials=20 failures=0 worst=0.000 seed=50100 elapsed_seconds=0.9 unreachable grid=0.4m delivery=2 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=100 trials=20 failures=0 worst=0.000 seed=50200 elapsed_seconds=1.0 unreachable grid=0.4m delivery=3 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=150 trials=20 failures=0 worst=0.000 seed=50300 elapsed_seconds=1.2 unreachable grid=0.4m delivery=4 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=200 trials=20 failures=0 worst=0.000 seed=50400 elapsed_seconds=1.1 unreachable grid=0.4m delivery=5 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=300 trials=20 failures=0 worst=0.000 seed=50500 elapsed_seconds=1.1 unreachable grid=0.4m delivery=6 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=400 trials=20 failures=0 worst=0.000 seed=50600 elapsed_seconds=1.3 unreachable grid=0.4m delivery=7 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=500 trials=20 failures=0 worst=0.000 seed=50700 elapsed_seconds=1.4 unreachable grid=0.4m delivery=8 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=640 trials=20 failures=0 worst=0.000 seed=50800 elapsed_seconds=1.4 unreachable grid=0.4m delivery=9 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=800 trials=20 failures=0 worst=0.000 seed=50900 elapsed_seconds=1.4 unreachable grid=0.4m delivery=10 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=999 trials=20 failures=0 worst=0.000 seed=51000 elapsed_seconds=1.5 unreachable grid=0.4m delivery=11 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P3 ping=20 trials=66 failures=0 worst=0.000 seed=0 elapsed_seconds=44.4 collision next_ping=60 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=64 first_branch_no_new=0 scenes_hit_new=0 scenes_hit_old=2 unavoidable_new_only=0 unavoidable_old_only=0 unavoidable_mixed=0 worst_scene_kind=none invalid=34 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=60 trials=68 failures=0 worst=0.000 seed=0 elapsed_seconds=55.9 collision next_ping=100 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=66 first_branch_no_new=0 scenes_hit_new=1 scenes_hit_old=1 unavoidable_new_only=0 unavoidable_old_only=0 unavoidable_mixed=0 worst_scene_kind=none invalid=32 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=100 trials=67 failures=0 worst=0.000 seed=0 elapsed_seconds=51.9 collision next_ping=150 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=63 first_branch_no_new=0 scenes_hit_new=0 scenes_hit_old=4 unavoidable_new_only=0 unavoidable_old_only=0 unavoidable_mixed=0 worst_scene_kind=none invalid=33 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=150 trials=64 failures=0 worst=0.000 seed=0 elapsed_seconds=52.6 collision next_ping=200 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=61 first_branch_no_new=0 scenes_hit_new=2 scenes_hit_old=1 unavoidable_new_only=0 unavoidable_old_only=0 unavoidable_mixed=0 worst_scene_kind=none invalid=36 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=200 trials=63 failures=0 worst=0.000 seed=0 elapsed_seconds=60.3 collision next_ping=300 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=58 first_branch_no_new=0 scenes_hit_new=1 scenes_hit_old=4 unavoidable_new_only=0 unavoidable_old_only=0 unavoidable_mixed=0 worst_scene_kind=none invalid=37 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=300 trials=62 failures=0 worst=0.000 seed=0 elapsed_seconds=104.3 collision next_ping=400 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=51 first_branch_no_new=0 scenes_hit_new=0 scenes_hit_old=11 unavoidable_new_only=0 unavoidable_old_only=6 unavoidable_mixed=0 worst_scene_kind=none invalid=38 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=400 trials=46 failures=0 worst=0.000 seed=0 elapsed_seconds=116.6 collision next_ping=500 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=32 first_branch_no_new=0 scenes_hit_new=1 scenes_hit_old=13 unavoidable_new_only=0 unavoidable_old_only=8 unavoidable_mixed=0 worst_scene_kind=none invalid=54 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=500 trials=45 failures=0 worst=0.000 seed=0 elapsed_seconds=136.2 collision next_ping=640 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=30 first_branch_no_new=0 scenes_hit_new=0 scenes_hit_old=15 unavoidable_new_only=0 unavoidable_old_only=9 unavoidable_mixed=0 worst_scene_kind=none invalid=55 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=640 trials=67 failures=0 worst=0.000 seed=0 elapsed_seconds=163.2 collision next_ping=800 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=51 first_branch_no_new=67 scenes_hit_new=0 scenes_hit_old=16 unavoidable_new_only=0 unavoidable_old_only=13 unavoidable_mixed=0 worst_scene_kind=none invalid=33 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=800 trials=67 failures=0 worst=0.000 seed=0 elapsed_seconds=243.7 collision next_ping=999 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=44 first_branch_no_new=67 scenes_hit_new=0 scenes_hit_old=23 unavoidable_new_only=0 unavoidable_old_only=21 unavoidable_mixed=0 worst_scene_kind=none invalid=33 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P4 ping=20 trials=16 failures=0 worst=0.129 seed=40000 elapsed_seconds=5.0 meters normal_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=20 trials=16 failures=0 worst=0.129 seed=40020 elapsed_seconds=9.8 meters delivery_increased_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=60 trials=16 failures=0 worst=0.129 seed=40105 elapsed_seconds=4.7 meters normal_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=60 trials=16 failures=0 worst=0.129 seed=40121 elapsed_seconds=11.0 meters delivery_increased_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=100 trials=16 failures=0 worst=0.129 seed=40208 elapsed_seconds=4.8 meters normal_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=100 trials=16 failures=0 worst=0.129 seed=40224 elapsed_seconds=11.6 meters delivery_increased_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=150 trials=16 failures=0 worst=0.129 seed=40305 elapsed_seconds=5.8 meters normal_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=150 trials=16 failures=0 worst=0.129 seed=40322 elapsed_seconds=12.5 meters delivery_increased_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=200 trials=16 failures=0 worst=0.129 seed=40400 elapsed_seconds=6.1 meters normal_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=200 trials=16 failures=0 worst=0.129 seed=40420 elapsed_seconds=14.6 meters delivery_increased_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=300 trials=16 failures=0 worst=0.129 seed=40504 elapsed_seconds=6.1 meters normal_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=300 trials=16 failures=0 worst=0.129 seed=40522 elapsed_seconds=14.9 meters delivery_increased_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=400 trials=16 failures=0 worst=0.129 seed=40601 elapsed_seconds=7.1 meters normal_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=400 trials=16 failures=0 worst=0.129 seed=40621 elapsed_seconds=17.9 meters delivery_increased_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=500 trials=16 failures=0 worst=0.129 seed=40705 elapsed_seconds=7.6 meters normal_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=500 trials=16 failures=0 worst=0.129 seed=40720 elapsed_seconds=18.9 meters delivery_increased_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=640 trials=16 failures=0 worst=0.129 seed=40808 elapsed_seconds=9.9 meters normal_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=640 trials=16 failures=0 worst=0.129 seed=40820 elapsed_seconds=24.4 meters delivery_increased_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=800 trials=16 failures=0 worst=0.129 seed=40905 elapsed_seconds=10.0 meters normal_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=800 trials=16 failures=0 worst=0.129 seed=40920 elapsed_seconds=26.2 meters delivery_increased_ping unattempted=0 budget_exhausted=False
PROBE P4 ping=999 trials=16 failures=0 worst=0.129 seed=41008 elapsed_seconds=11.0 meters normal_ping unattempted=0 budget_exhausted=False
GSHOT COUNT ping=60 mean=5.00 min=5 short=0/60
GSHOT COUNT ping=100 mean=6.00 min=6 short=0/60
GSHOT COUNT ping=150 mean=7.00 min=7 short=0/60
GSHOT COUNT ping=200 mean=8.00 min=8 short=0/60
GSHOT COUNT ping=300 mean=9.00 min=9 short=0/60
GSHOT COUNT ping=400 mean=10.00 min=10 short=0/60
GSHOT COUNT ping=500 mean=11.00 min=11 short=0/60
GSHOT COUNT ping=640 mean=12.00 min=12 short=0/60
GSHOT COUNT ping=800 mean=12.00 min=12 short=0/60
```

## Raw output, old game (so far)

```
PROBE P2 ping=400 trials=16 failures=0 worst=0.003 seed=20603 elapsed_seconds=9.9 meters_after_release_arrival unattempted=0 budget_exhausted=False
PROBE P2 ping=500 trials=16 failures=0 worst=0.014 seed=20703 elapsed_seconds=11.0 meters_after_release_arrival unattempted=0 budget_exhausted=False
PROBE P2 ping=640 trials=16 failures=0 worst=0.027 seed=20800 elapsed_seconds=11.8 meters_after_release_arrival unattempted=0 budget_exhausted=False
PROBE P2 ping=800 trials=16 failures=0 worst=0.029 seed=20912 elapsed_seconds=14.9 meters_after_release_arrival unattempted=0 budget_exhausted=False
PROBE P2 ping=999 trials=16 failures=0 worst=0.029 seed=21007 elapsed_seconds=16.3 meters_after_release_arrival unattempted=0 budget_exhausted=False
PROBE P1 ping=300 trials=39 failures=0 worst=2.239 seed=10524 elapsed_seconds=25.2 best_tested_landing_distance requested=40 attempted=40 cancelled=1 interrupted=0 diverted=0 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P1 ping=400 trials=38 failures=0 worst=2.114 seed=10633 elapsed_seconds=29.3 best_tested_landing_distance requested=40 attempted=40 cancelled=2 interrupted=0 diverted=0 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P1 ping=500 trials=37 failures=0 worst=1.935 seed=10737 elapsed_seconds=29.1 best_tested_landing_distance requested=40 attempted=40 cancelled=3 interrupted=0 diverted=0 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P1 ping=640 trials=26 failures=0 worst=1.356 seed=10805 elapsed_seconds=34.1 best_tested_landing_distance requested=40 attempted=40 cancelled=4 interrupted=10 diverted=0 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P1 ping=800 trials=29 failures=0 worst=3.238 seed=10933 elapsed_seconds=35.8 best_tested_landing_distance requested=40 attempted=40 cancelled=1 interrupted=10 diverted=0 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P1 ping=999 trials=25 failures=0 worst=2.681 seed=11012 elapsed_seconds=41.6 best_tested_landing_distance requested=40 attempted=40 cancelled=3 interrupted=10 diverted=2 placement_failed=0 warp_start_failed=0 unknown_invalid=0 budget_incomplete=0 unattempted=0
PROBE P3 ping=999 trials=0 failures=0 worst=-1.000 seed=0 elapsed_seconds=0.0 final_delivery_ends_run_without_spawn
PROBE P5 ping=20 trials=20 failures=0 worst=0.000 seed=50000 elapsed_seconds=0.8 unreachable grid=0.4m delivery=1 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=60 trials=20 failures=0 worst=0.000 seed=50100 elapsed_seconds=0.8 unreachable grid=0.4m delivery=2 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=100 trials=20 failures=0 worst=0.000 seed=50200 elapsed_seconds=0.9 unreachable grid=0.4m delivery=3 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=150 trials=20 failures=0 worst=0.000 seed=50300 elapsed_seconds=1.0 unreachable grid=0.4m delivery=4 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=200 trials=20 failures=0 worst=0.000 seed=50400 elapsed_seconds=1.0 unreachable grid=0.4m delivery=5 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=300 trials=20 failures=0 worst=0.000 seed=50500 elapsed_seconds=1.1 unreachable grid=0.4m delivery=6 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=400 trials=20 failures=0 worst=0.000 seed=50600 elapsed_seconds=1.3 unreachable grid=0.4m delivery=7 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=500 trials=20 failures=0 worst=0.000 seed=50700 elapsed_seconds=1.4 unreachable grid=0.4m delivery=8 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=640 trials=20 failures=0 worst=0.000 seed=50800 elapsed_seconds=1.5 unreachable grid=0.4m delivery=9 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=800 trials=20 failures=0 worst=0.000 seed=50900 elapsed_seconds=1.3 unreachable grid=0.4m delivery=10 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P5 ping=999 trials=20 failures=0 worst=0.000 seed=51000 elapsed_seconds=1.4 unreachable grid=0.4m delivery=11 fixture_placement_failed=0 unattempted=0 budget_exhausted=False
PROBE P3 ping=20 trials=65 failures=0 worst=0.000 seed=0 elapsed_seconds=43.2 collision next_ping=60 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=63 first_branch_no_new=0 scenes_hit_new=0 scenes_hit_old=2 unavoidable_new_only=0 unavoidable_old_only=0 unavoidable_mixed=0 worst_scene_kind=none invalid=35 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=60 trials=68 failures=0 worst=0.000 seed=0 elapsed_seconds=47.6 collision next_ping=100 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=66 first_branch_no_new=0 scenes_hit_new=1 scenes_hit_old=1 unavoidable_new_only=0 unavoidable_old_only=0 unavoidable_mixed=0 worst_scene_kind=none invalid=32 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=100 trials=68 failures=0 worst=0.000 seed=0 elapsed_seconds=50.8 collision next_ping=150 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=63 first_branch_no_new=0 scenes_hit_new=0 scenes_hit_old=5 unavoidable_new_only=0 unavoidable_old_only=0 unavoidable_mixed=0 worst_scene_kind=none invalid=32 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=150 trials=64 failures=0 worst=0.000 seed=0 elapsed_seconds=53.1 collision next_ping=200 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=61 first_branch_no_new=0 scenes_hit_new=2 scenes_hit_old=1 unavoidable_new_only=0 unavoidable_old_only=0 unavoidable_mixed=0 worst_scene_kind=none invalid=36 fixture_placement_failed=0 incomplete=0 unattempted=0
PROBE P3 ping=200 trials=61 failures=1 worst=1.000 seed=34063 elapsed_seconds=67.6 collision next_ping=300 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=56 first_branch_no_new=0 scenes_hit_new=1 scenes_hit_old=4 unavoidable_new_only=1 unavoidable_old_only=0 unavoidable_mixed=0 worst_scene_kind=new_only invalid=39 fixture_placement_failed=0 incomplete=0 unattempted=0
SCENE P3 seed=34063 ping=200 body=(1.369,0.900,-6.579) velocity_direction=(-0.944,0.000,0.330) ghost=(-0.472,0.000,-5.935) obstacle=(-3.329,0.900,-4.632) seat=1
PROBE P3 ping=300 trials=61 failures=1 worst=1.000 seed=35002 elapsed_seconds=106.3 collision next_ping=400 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=49 first_branch_no_new=0 scenes_hit_new=1 scenes_hit_old=11 unavoidable_new_only=1 unavoidable_old_only=6 unavoidable_mixed=0 worst_scene_kind=new_only invalid=39 fixture_placement_failed=0 incomplete=0 unattempted=0
SCENE P3 seed=35002 ping=300 body=(1.369,0.900,6.579) velocity_direction=(-0.944,0.000,-0.330) ghost=(-1.086,0.000,5.720) obstacle=(-3.510,0.900,5.823) seat=4
PROBE P3 ping=400 trials=46 failures=2 worst=1.000 seed=36036 elapsed_seconds=133.9 collision next_ping=500 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=31 first_branch_no_new=0 scenes_hit_new=2 scenes_hit_old=13 unavoidable_new_only=2 unavoidable_old_only=8 unavoidable_mixed=0 worst_scene_kind=new_only invalid=54 fixture_placement_failed=0 incomplete=0 unattempted=0
SCENE P3 seed=36036 ping=400 body=(-11.369,0.900,-6.579) velocity_direction=(0.944,0.000,0.330) ghost=(-8.301,0.000,-5.505) obstacle=(-6.698,0.900,-5.581) seat=0
PROBE P3 ping=500 trials=44 failures=2 worst=1.000 seed=37054 elapsed_seconds=166.7 collision next_ping=640 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=27 first_branch_no_new=0 scenes_hit_new=3 scenes_hit_old=14 unavoidable_new_only=2 unavoidable_old_only=9 unavoidable_mixed=0 worst_scene_kind=new_only invalid=56 fixture_placement_failed=0 incomplete=0 unattempted=0
SCENE P3 seed=37054 ping=500 body=(1.369,0.900,6.579) velocity_direction=(-0.944,0.000,-0.330) ghost=(-2.557,0.000,5.205) obstacle=(-5.530,0.550,3.864) seat=4
PROBE P3 ping=640 trials=67 failures=0 worst=0.000 seed=0 elapsed_seconds=177.3 collision next_ping=800 requested=100 attempted=100 skipped_clear_route=0 first_direction_escape=51 first_branch_no_new=67 scenes_hit_new=0 scenes_hit_old=16 unavoidable_new_only=0 unavoidable_old_only=13 unavoidable_mixed=0 worst_scene_kind=none invalid=33 fixture_placement_failed=0 incomplete=0 unattempted=0
```

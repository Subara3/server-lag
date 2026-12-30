# Task 4, round 1

## Expectations before measurements

These are predictions from reading the code, not experimental results.

1. **Teleport:** I expect most warnings to leave an escape because `Warper` adds the current ping to its telegraph, but the reaction time and already-queued movement can still bring the body into the landing circle. `Arena` checks the current body position, not its committed trajectory, when choosing the destination.
2. **Packet loss:** I expect the warning sometimes not to prevent movement during loss. `Game.StepInput` stops recording while loss is active; a release after human reaction may not have reached the body, even if it was recorded before loss began.
3. **New obstacles:** I expect some unavoidable encounters after delivery. `Game.Deliver` adds obstacles immediately; `Arena.TryAddObstacle` checks separation from the current body and seats, not the swept route of pending commands.
4. **Ghost:** I expect a nonzero error, especially when ping increases with commands pending. `InputGhost.Follow` integrates the delay line at full speed, whereas `PlayerRunner` approaches commanded speed gradually; the delay line also retains its last sampled input when ping rises.
5. **Last seat:** I expect most layouts to remain connected, but I cannot infer that all do. Obstacle generation enforces spacing and seat clearance, not connectivity between the player and the delivery region.
6. **Third collision:** README says the third collision with a person or crate always ends the run. I expect exceptions: `PlayerRunner` ignores impacts below `minImpactSpeed`, and `Game.Spill` refuses spills during the safety period after a delivery or getting up.

## Probes and controls

`Assets/Tests/PlayMode/PromiseProbes.cs` contains six explicit Play Mode tests in category `Probe`. They use the actual game components and physics, a seeded random generator, 20 ms captured frames, a 350 ms reaction, muted audio and disabled leaderboard persistence. Each prints `PROBE` rows with ping, completed trials, failures, worst measurement and seed. A 210-second wall-clock budget stops additional samples; `budget_exhausted` and zero-trial rows must not be mistaken for successful measurements. The five-minute limit has not been timed.

| Probe | Measurement | Deliberately broken control |
|---|---|---|
| 1: teleport | Landing proximity or knock, with 16 post-reaction directions and standing still before declaring no escape. | Force an almost immediate landing on the player. |
| 2: packet loss | Forward movement over 0.1 s during loss, after the release should have reached the body; over 0.05 m counts as failure. | Shorten the warning and extend loss so the late release is not recorded. |
| 3: new obstacles | A real delivery adds obstacles while a command is pending; test 16 directions and standing still for collisions. | Place a collider directly in the committed route. |
| 4: ghost | Distance between the actual ghost and the eventual stopped rigidbody, both at fixed ping and immediately after a real delivery increases ping; over 0.25 m counts as failure. | Change movement speed after sampling the ghost. |
| 5: final seat | Search a 0.4 m grid using capsule overlaps and casts against the actual colliders and the delivery radius, after ten real deliveries. | Enclose the player with colliders. |
| 6: third collision | Three physical contacts with a constructed obstacle, with and without a safety period, and remaining drink/end state. | Extend the safety period across the contacts. |

Each control is checked by its probe before sampling. The controls themselves have **not** been run, so their sensitivity is not established. Probes 1 and 3 use only four seeds per ping, and 2, 4 and 5 use at most eight; these are samples, not proofs. The spawn test starts from an empty arena and changes test-only obstacle counts to add one obstacle on delivery; it does not represent a full arena. To reach the last seat quickly, probe 5 moves the player directly to each successive target rather than playing the routes; warps and loss are disabled, and the path search describes only the sampled instant. Its grid can miss narrow paths and does not predict moving obstacles. Probe 6 does not test low-speed impacts and resets the body between contacts. The measurements do not check whether a warning was actually rendered or visible. Shared rendering/material caches may not be fully restored.

## How to run later

Do not run these as part of the ordinary suite: they are explicit. In an otherwise empty Play Mode test scene, select each test individually in Unity's Test Runner, or use the existing CLI's test filter for an individual fully qualified name, for example:

```powershell
unity test . --mode PlayMode --filter 'PingGame.Tests.PromiseProbes.ワープの予告から届く操作で着地点を避ける'
```

The other method names are `ロス予告後に離した入力が届いた後の移動を測る`, `配達で現れた障害物を送信済みの入力から避ける`, `分身の位置と停止した実体の位置を比べる`, `実際の障害物と配達範囲の間の経路を探す`, and `三回の実衝突で必ず終了するか確かめる`. Replace the final method name in the filter and run each separately. Save the `PROBE` rows and any failed control assertions; rerun the reported seed before drawing conclusions. The CLI filter and actual selection of explicit tests have not been verified here.

## Verification and limitations

- No experiment, Unity test, editor, game, build, sound playback, commit or push was run, as requested. There are no measured rates, worst seeds, passing controls, or verified runtimes to report.
- The .NET Roslyn compiler was invoked against the existing cached Unity/game/test assemblies. It reported no source diagnostics, but exited with `CS2012` because its output was deliberately directed at an existing directory to avoid creating an unpermitted file. This is not a successful Unity build and does not verify reflection, coroutine ordering, physics, or execution against freshly built assemblies.
- Rider inspection and formatter were not run; the `jb` command is unavailable. Edit Mode, Play Mode, and build checks remain for an authorized later run. The DEVLOG files were not edited because the task's round-one file whitelist excludes them.

# Task 4, round 2

## Changes and attempts

- **3 — delivery spawns:** The old 3.5 m check considered the body's current position, not its queued movement. With 999 ms ping, a 350 ms reaction, 6.5 m/s speed and response 14, continued movement plus braking alone can cover about 9.2 m, before collider sizes. `Game` now requests a conservative clearance around the body using the new ping, reaction and fixed-step margins, stopping distance, collider sizes and, for walkers, their possible travel. `Arena` retains its existing seat, obstacle-spacing and 500-attempt checks. Initial placement still uses the original rule; `GameTuning` and the target obstacle counts were not changed.
- If the bounded search finds no acceptable candidate, the game stops adding obstacles for that delivery, as it previously did on placement failure. This avoids an unfair spawn but may leave fewer obstacles than the target; 500 failures do not prove that no fair point exists. An intermediate timed retry was removed because it would have changed the spawn schedule. The circular bound is deliberately conservative; its effect on actual counts and difficulty is not measured. It assumes ordinary controlled motion, not arbitrary external impulses or continued input after the reaction.
- **4 — ghost:** The old `Delay.Trace` multiplied queued input by full speed and omitted the body's current velocity and braking. At 6.5 m/s, response 14 and a 20 ms fixed step, the omitted discrete braking tail is about 0.334 m. `InputGhost` now projects queued commands through the same fixed-step velocity response and adds the geometric braking tail; the finite dashes are distributed over the entire predicted path and end at the figure. `Game.Update` refreshes the ghost after delivery so that frame uses the increased ping. The actual player movement was not changed. The estimate assumes no collision and a release that is recorded; loss, a later change of input, and physics or frame timing still need runtime checks.
- Added `FairDeliveryPlacementTests` and `InputGhostRestingRegressionTests`, two normal Play Mode tests each. The placement regressions check a seeded old-rule candidate, startup placement, failed placement and delivery-frame ghost refresh; the ghost regressions check resting position and the dash endpoint. By inspection the old placement accepts the near candidate, and the old ghost omits the braking tail and can run out of dashes. These are not observed failing-before/passing-after results: the tests were not run.
- Used Junie and subagents for code review and edits, Roslyn and `dotnet build` for offline source/build checks, and `git diff --check` for whitespace. No game, test, Unity editor or sound was started. No commit or push was made.

## Probe changes

`PromiseProbes.cs` remains explicit. P1 requests 40 scenes at each applicable ping in four ten-scene chunks, and reports attempted, completed, cancelled, interrupted, diverted, placement failures, warp-start failures, incomplete and unattempted counts. The old output did not record reasons, so its all-invalid runs cannot be diagnosed retroactively; the new categories are intended to expose the reason on a later run, not to claim it has been found.

P3 requests 100 scenes at each pre-final ping in ten-scene chunks, with at least 500 ms included. Seeded fixtures use the real seats, varied approaches and level-sized old obstacle populations. After an actual delivery, the game's own placement is invoked for new obstacles. The probe separates old, new and mixed collisions, emits `SCENE` coordinates for the worst new-only or mixed case, and counts `skipped_clear_route` when a conservative release route is clear of old and new obstacle bounds and other potential diversions. Otherwise it simulates possible reactions. P5 requests 220 independently seeded snapshots: 20 at the start and 20 after each of ten delivery levels, with a capsule/grid reachability check. P2 and P4 vary direction and release timing. Each chunk has a wall-clock budget and P1/P3 fail an incomplete chunk rather than presenting it as complete; elapsed time and missing samples are printed.

The P1/P3 fixture positions and normalized geometry are generated from `System.Random`, independently of earlier Unity random consumption, and `FIXTURE` lines enable comparison. The game's own placement still uses Unity randomness, and changes within object generation could change its results; identical old/new fixtures and runtime behavior have not been verified. P5 uses constructed snapshots, not ten continuously played delivery histories; its static 0.4 m grid can miss narrow paths and cannot predict moving obstacles. P3 disables unrelated warps and loss and cannot prove fairness in every possible state. The P1/P3 aggregate rows require all chunks for a ping in the same process; otherwise use the chunk rows. Budget compliance, controls, global-state restoration, old-version compatibility and actual sample counts are unverified.

## Results available

The **old** entries below are the supplied round-one raw results, not results from this session. The repaired code and upgraded probes have not been run, so no new failure rates or worst seeds are available.

Each row quotes its source verbatim from the round-one output in `JUNIE_TASK4B.md`; these small samples do not establish failure rates. The new column is left empty as requested in round two.

| Promise | Supplied old evidence: exact `PROBE` line | New |
|---|---|---|
| 1 — teleport | `PROBE P1 ping=300 trials=4 failures=0 worst=3.810 seed=10500 best_tested_landing_distance invalid=0 budget_exhausted=False` | |
| 1 | `PROBE P1 ping=400 trials=3 failures=0 worst=3.008 seed=10601 best_tested_landing_distance invalid=1 budget_exhausted=False` | |
| 1 | `PROBE P1 ping=500 trials=4 failures=0 worst=6.662 seed=10701 best_tested_landing_distance invalid=0 budget_exhausted=False` | |
| 1 | `PROBE P1 ping=640 trials=2 failures=0 worst=3.351 seed=10800 best_tested_landing_distance invalid=2 budget_exhausted=False` | |
| 1 | `PROBE P1 ping=800 trials=3 failures=0 worst=4.428 seed=10900 best_tested_landing_distance invalid=1 budget_exhausted=False` | |
| 1 | `PROBE P1 ping=999 trials=2 failures=0 worst=11.176 seed=11003 best_tested_landing_distance invalid=2 budget_exhausted=False` | |
| 2 — loss | `PROBE P2 ping=400 trials=8 failures=0 worst=0.001 seed=20605 meters_after_release_arrival budget_exhausted=False` | |
| 2 | `PROBE P2 ping=500 trials=8 failures=0 worst=0.006 seed=20701 meters_after_release_arrival budget_exhausted=False` | |
| 2 | `PROBE P2 ping=640 trials=8 failures=0 worst=0.027 seed=20800 meters_after_release_arrival budget_exhausted=False` | |
| 2 | `PROBE P2 ping=800 trials=8 failures=0 worst=0.027 seed=20900 meters_after_release_arrival budget_exhausted=False` | |
| 2 | `PROBE P2 ping=999 trials=8 failures=0 worst=0.027 seed=21000 meters_after_release_arrival budget_exhausted=False` | |
| 3 — new obstacle | `PROBE P3 ping=20 trials=4 failures=0 worst=0.000 seed=30000 collision next_ping=60 invalid=0 budget_exhausted=False` | |
| 3 | `PROBE P3 ping=60 trials=4 failures=0 worst=0.000 seed=30100 collision next_ping=100 invalid=0 budget_exhausted=False` | |
| 3 | `PROBE P3 ping=100 trials=4 failures=0 worst=0.000 seed=30200 collision next_ping=150 invalid=0 budget_exhausted=False` | |
| 3 | `PROBE P3 ping=150 trials=4 failures=0 worst=0.000 seed=30300 collision next_ping=200 invalid=0 budget_exhausted=False` | |
| 3 | `PROBE P3 ping=200 trials=4 failures=0 worst=0.000 seed=30400 collision next_ping=300 invalid=0 budget_exhausted=False` | |
| 3 | `PROBE P3 ping=300 trials=4 failures=0 worst=0.000 seed=30500 collision next_ping=400 invalid=0 budget_exhausted=False` | |
| 3 | `PROBE P3 ping=400 trials=4 failures=0 worst=0.000 seed=30600 collision next_ping=500 invalid=0 budget_exhausted=False` | |
| 3 | `PROBE P3 ping=500 trials=4 failures=0 worst=0.000 seed=30700 collision next_ping=640 invalid=0 budget_exhausted=False` | |
| 3 | `PROBE P3 ping=640 trials=4 failures=1 worst=1.000 seed=30801 collision next_ping=800 invalid=0 budget_exhausted=False` | |
| 3 | `PROBE P3 ping=800 trials=2 failures=0 worst=0.000 seed=30902 collision next_ping=999 invalid=2 budget_exhausted=False` | |
| 3 | `PROBE P3 ping=999 trials=0 failures=0 worst=-1.000 seed=0 final_delivery_ends_run_without_spawn` | |
| 4 — ghost | `PROBE P4 ping=20 trials=8 failures=8 worst=0.592 seed=40000 meters normal_ping budget_exhausted=False` | |
| 4 | `PROBE P4 ping=20 trials=8 failures=8 worst=0.592 seed=40010 meters delivery_increased_ping budget_exhausted=False` | |
| 4 | `PROBE P4 ping=60 trials=8 failures=8 worst=0.592 seed=40100 meters normal_ping budget_exhausted=False` | |
| 4 | `PROBE P4 ping=60 trials=8 failures=8 worst=0.592 seed=40110 meters delivery_increased_ping budget_exhausted=False` | |
| 4 | `PROBE P4 ping=100 trials=8 failures=8 worst=0.592 seed=40200 meters normal_ping budget_exhausted=False` | |
| 4 | `PROBE P4 ping=100 trials=8 failures=8 worst=0.527 seed=40210 meters delivery_increased_ping budget_exhausted=False` | |
| 4 | `PROBE P4 ping=150 trials=8 failures=8 worst=0.527 seed=40300 meters normal_ping budget_exhausted=False` | |
| 4 | `PROBE P4 ping=150 trials=8 failures=8 worst=0.592 seed=40310 meters delivery_increased_ping budget_exhausted=False` | |
| 4 | `PROBE P4 ping=200 trials=8 failures=8 worst=0.592 seed=40400 meters normal_ping budget_exhausted=False` | |
| 4 | `PROBE P4 ping=200 trials=8 failures=8 worst=0.592 seed=40410 meters delivery_increased_ping budget_exhausted=False` | |
| 4 | `PROBE P4 ping=300 trials=8 failures=8 worst=0.590 seed=40500 meters normal_ping budget_exhausted=False` | |
| 4 | `PROBE P4 ping=300 trials=8 failures=8 worst=0.592 seed=40510 meters delivery_increased_ping budget_exhausted=False` | |
| 5 — last seat | `PROBE P5 ping=999 trials=8 failures=0 worst=0.000 seed=50000 unreachable grid=0.4m budget_exhausted=False` | |
| 6 — three collisions | `PROBE P6 ping=20 trials=3 failures=0 worst=0.000 seed=60000 drink_remaining no_safe_time budget_exhausted=False` | |
| 6 | `PROBE P6 ping=20 trials=3 failures=3 worst=100.000 seed=60010 drink_remaining safe_time=1s budget_exhausted=False` | |
| 6 | `PROBE P6 ping=60 trials=3 failures=0 worst=0.000 seed=60100 drink_remaining no_safe_time budget_exhausted=False` | |
| 6 | `PROBE P6 ping=60 trials=3 failures=3 worst=100.000 seed=60110 drink_remaining safe_time=1s budget_exhausted=False` | |
| 6 | `PROBE P6 ping=100 trials=3 failures=0 worst=0.000 seed=60200 drink_remaining no_safe_time budget_exhausted=False` | |
| 6 | `PROBE P6 ping=100 trials=3 failures=3 worst=100.000 seed=60210 drink_remaining safe_time=1s budget_exhausted=False` | |
| 6 | `PROBE P6 ping=150 trials=3 failures=0 worst=0.000 seed=60300 drink_remaining no_safe_time budget_exhausted=False` | |
| 6 | `PROBE P6 ping=150 trials=3 failures=3 worst=100.000 seed=60310 drink_remaining safe_time=1s budget_exhausted=False` | |
| 6 | `PROBE P6 ping=200 trials=3 failures=0 worst=0.000 seed=60400 drink_remaining no_safe_time budget_exhausted=False` | |
| 6 | `PROBE P6 ping=200 trials=3 failures=3 worst=100.000 seed=60410 drink_remaining safe_time=1s budget_exhausted=False` | |
| 6 | `PROBE P6 ping=300 trials=3 failures=0 worst=0.000 seed=60500 drink_remaining no_safe_time budget_exhausted=False` | |
| 6 | `PROBE P6 ping=300 trials=3 failures=3 worst=100.000 seed=60510 drink_remaining safe_time=1s budget_exhausted=False` | |
| 6 | `PROBE P6 ping=400 trials=3 failures=0 worst=0.000 seed=60600 drink_remaining no_safe_time budget_exhausted=False` | |
| 6 | `PROBE P6 ping=400 trials=3 failures=3 worst=100.000 seed=60610 drink_remaining safe_time=1s budget_exhausted=False` | |
| 6 | `PROBE P6 ping=500 trials=3 failures=0 worst=0.000 seed=60700 drink_remaining no_safe_time budget_exhausted=False` | |
| 6 | `PROBE P6 ping=500 trials=3 failures=3 worst=100.000 seed=60710 drink_remaining safe_time=1s budget_exhausted=False` | |
| 6 | `PROBE P6 ping=640 trials=3 failures=0 worst=0.000 seed=60800 drink_remaining no_safe_time budget_exhausted=False` | |
| 6 | `PROBE P6 ping=640 trials=3 failures=3 worst=100.000 seed=60810 drink_remaining safe_time=1s budget_exhausted=False` | |
| 6 | `PROBE P6 ping=800 trials=3 failures=0 worst=0.000 seed=60900 drink_remaining no_safe_time budget_exhausted=False` | |
| 6 | `PROBE P6 ping=800 trials=3 failures=3 worst=100.000 seed=60910 drink_remaining safe_time=1s budget_exhausted=False` | |
| 6 | `PROBE P6 ping=999 trials=3 failures=0 worst=0.000 seed=61000 drink_remaining no_safe_time budget_exhausted=False` | |
| 6 | `PROBE P6 ping=999 trials=3 failures=3 worst=100.000 seed=61010 drink_remaining safe_time=1s budget_exhausted=False` | |

The first version of this table was wrong and was replaced after the other agent compared it with the raw output.

## Verification still needed

- `dotnet build PingGame.csproj --no-restore --nologo -v:q -p:TargetFrameworkVersion=v4.7.2` exited successfully with 11 dependency/reference warnings; the default 4.7.1 build could not find its targeting assemblies. The upgraded probe compiled with Roslyn against cached assemblies, not freshly built Unity assemblies. A separate offline Roslyn check of both new test sources reached output emission without source diagnostics but exited `CS2012` because the output was intentionally directed to a directory; this is not a successful test build.
- Unity compilation, Edit Mode and Play Mode tests, deliberately broken controls, probe timing, before/after scene comparisons, Rider inspection, formatting, and browser/build visual verification were not run. In particular, the fixes are not demonstrated to satisfy promises 3 and 4 or retain obstacle counts. Run the normal suites and each explicit probe chunk silently when authorized, record the missing new results and investigate any failures before treating these changes as verified.
- The DEVLOG files were not changed because the round-two task explicitly limits which files may be edited.

# Task 4, round 3

## Corrected evidence

The table above quotes the complete supplied round-one `PROBE` output. The earlier incorrect figures could not be traced: the report is untracked and has no Git history, and a repository text search found no independent source for the erroneous examples. There was no timer probe in the supplied output.

The following tables transcribe the other agent's round-three output in `JUNIE_TASK4C.md`; they are not results obtained in this session. Failures are shown over completed trials, not requested scenes.

| Promise 1 ping | Old failures/trials | Repaired failures/trials | Cancelled / interrupted / diverted, both |
|---|---|---|---|
| 300 | 0/39 | 0/39 | 1 / 0 / 0 |
| 400 | 0/38 | 0/38 | 2 / 0 / 0 |
| 500 | 0/37 | 0/37 | 3 / 0 / 0 |
| 640 | 0/26 | 0/26 | 4 / 10 / 0 |
| 800 | 0/29 | 0/29 | 1 / 10 / 0 |
| 999 | 0/25 | 0/25 | 3 / 10 / 2 |

| Promise 2 ping | Old failures/trials; worst m | Repaired failures/trials; worst m |
|---|---|---|
| 400 | 0/16; 0.003 | 0/16; 0.003 |
| 500 | 0/16; 0.014 | 0/16; 0.014 |
| 640 | 0/16; 0.027 | 0/16; 0.027 |
| 800 | 0/16; 0.029 | 0/16; 0.029 |
| 999 | 0/16; 0.029 | 0/16; 0.021 |

| Promise 3 ping | Old failures/trials; invalid | Repaired failures/trials; invalid |
|---|---|---|
| 20 | 0/65; 35 | 0/66; 34 |
| 60 | 0/68; 32 | 0/68; 32 |
| 100 | 0/68; 32 | 0/67; 33 |
| 150 | 0/64; 36 | 0/64; 36 |
| 200 | 1/61; 39 | 0/63; 37 |
| 300 | 1/61; 39 | 0/62; 38 |
| 400 | 2/46; 54 | 0/46; 54 |
| 500 | 2/44; 56 | 0/45; 55 |

These promise 3 results omit many invalid scenes. At 640 and 800 ms the repaired fixture was already at the 12-obstacle cap, so no new obstacle was added; these rows are not evidence of spawn fairness. The old 640 ms row also added none, and the old 800 ms row was not supplied. The round-one failure at 640 ms came from an arena that does not occur in the game. At 999 ms the final delivery ends the run without spawning.

| Promise | Supplied round-three evidence |
|---|---|
| 4 — ghost | Repaired: all supplied rows report 0/16 failures and worst 0.129 m, normal and delivery-increased cases through 800 ms and normal at 999 ms; the delivery-increased 999 ms row was not supplied. No old round-three rows were supplied. |
| 5 — last seat | Old and repaired: each supplied row reports 0/20 failures at pings 20, 60, 100, 150, 200, 300, 400, 500, 640, 800 and 999 ms. The grid is a sampled reachability approximation. |
| Obstacle counts | The supplied repaired `GSHOT COUNT` rows report `short=0/60` at pings 60 through 800, with minima from 5 to 12. |

The other agent reports 48 Edit Mode and 62 Play Mode tests passing on the repaired game, and that all four new regression tests fail on old code and pass on repaired code. These are supplied results, not runs performed here.

## Probe and inspection changes

- The old promise 3 watcher recognized only entries in the obstacle list, although the player can also tumble on desks and walls. Its original seeded approaches could point into those surfaces; an interruption there was therefore reported as `invalid` rather than as a surface collision. This is a plausible cause of the large losses, but the supplied aggregate lines do not identify their colliders, so the exact historical breakdown is not established. The revised fixture approaches inward, watches desk and wall contacts separately, and logs named fixture-placement, interruption, inconsistent-spawn and incomplete reasons. A separate opt-in diagnostic reconstructs the original approaches and records collision names and state.
- The original promise 1 fixture placed the body in the middle while some seeded directions led toward a desk; its `interrupted` category meant the player stopped running during the warning, not that the teleport itself failed. Desk or wall contact is a plausible fixture cause, but the old aggregate lines contain no collider or state details to prove the cause of the ten interruptions. The revised fixture starts farther back and selects a target away from the warning trajectory; an opt-in diagnostic reconstructs the old placement and logs interruptions. Cancellation and diversion are still reported separately.
- Promise 3 now requests 200 scenes at each ping from 200 through 500, in independently timed chunks. It tests release first and removes the shortcut that never applied. Scenes with no new obstacle are named and excluded from spawn-collision evidence; they count against the loss limit, so missing spawn evidence cannot silently satisfy it. Capped fixtures at 640 and 800 are explicitly reported as non-evidence rather than as passes. The aggregate checks the loss target, but neither that target nor the runtime limit has been measured on the revised probes.
- The placement tests use combined range patterns and explicit reflection failures. The probes check reflection results and missing objects, use integer cases for the variant, and retry non-allocating capsule queries with a larger buffer whenever it fills, rather than silently dropping colliders.

## Verification and remaining work

- Junie and subagents reviewed and edited the permitted test files and report. `dotnet build PingGame.Tests.PlayMode.csproj --no-restore --nologo -v:q -p:TargetFrameworkVersion=v4.7.2` succeeded with 20 reference-resolution/version warnings and no errors; this is not a Unity build or test run.
- Unity, the game, sound, tests, controls and browser builds were not started. The revised probes' actual loss rate, diagnostic causes, runtime, old-game compatibility and positive controls remain unverified. Run the diagnostics and both versions of the probes silently when authorized; confirm the loss and per-test time limits before relying on the revised results.
- Rider command-line inspection and formatting were not run: `jb` is not available on the command path or as a global .NET tool. No DEVLOG was edited because the task's file whitelist excludes it; no commit or push was made.
# Task 4, round 2

Your probes compile, every control that has finished so far was detected, and the first numbers are back. The raw lines are at the end of this file; the last rows of promise 4 were still running when this was written.

**Do not edit the section "Expectations before measurements" in `docs/JUNIE_CHANGES4.md`.** You wrote it before any number existed. Wrong expectations stay in it as they are.

What the numbers say so far: promise 3 broke in 1 of 4 scenes at ping 640. Promise 4 misses by up to 0.592 m, and the miss does not grow with the ping. Promises 1, 2 and 5 held. Four or eight scenes per ping are too few to say more.

## A. Make the probes strong enough to be believed

1. **More scenes.** Promise 3: at least 100 per ping from 300 upwards. Promise 1: at least 40 per ping. Promise 5: at least 200 layouts, over all deliveries and not only the last. Promises 2 and 4 hardly vary between seeds: vary the running direction and the moment of release instead of repeating.
2. **Make that affordable.** Each `[UnityTest]` must finish within about two minutes of real time, so split a probe into one test per ping if needed. Skip what costs time and cannot change the result. For promise 3 it is enough to simulate the 17 ways out only when the committed route comes near a new obstacle; count the other scenes as passed and print how many were skipped.
3. **Promise 3 must look like the game.** Now it is one seat, one direction and an empty arena. Use all seats, the directions from which a player really arrives, and the real number of people and crates for that level. Report separately the scenes where the obstacle that is hit is new and those where it was there before.
4. **No scene may vanish.** Promise 1 dropped up to half of its scenes as `invalid` (2 of 4 at ping 640 and 999). Find out why and either make the scene valid or count it in its own named column.
5. **Same scenes before and after.** The seeds alone must decide the scenes, whatever the game's code does with `Random`. The probes must compile and run against the game's code as it is in git now **and** against your repaired version, because the other agent runs both and compares scene by scene. Use nothing in the probes that only exists after your repair.
6. Print the totals per ping as now, plus one line `SCENE P3 seed=... ping=...` with body position, velocity direction, ghost position, obstacle position and the seat, for the worst broken scene of each ping. A picture will be made from it.

## B. Explain and repair

For promise 3 and promise 4: write down the cause (file, method, the reasoning or the arithmetic behind the number), then repair it in the game.

- Promise 3: the number of people and crates, their spacing and all difficulty values in `GameTuning.cs` stay as they are. Only the choice of the place may change. If no fair place is found, say what should happen and why.
- Promise 4: the figure must stand where the body comes to rest if the player lets go now. The dashes must end at the figure. Do not change how the body moves.
- Do not repair anything that has not been shown to be broken.

For each repair add one or two short tests to the normal suite (Edit Mode if the logic can be tested there) that fail on the old code.

For promise 6, say in the report which sentence of the README is wrong and propose the words. Do not edit the README.

## C. Report

Append `# Task 4, round 2` to `docs/JUNIE_CHANGES4.md`: a table with one row per promise (expected in round 1 / measured in round 1 / cause / what you changed), and what you expect the new, larger measurement to show. Leave the columns for the new numbers empty; the other agent fills them.

## Rules

- As in round 1. Files you may change: `Assets/Tests/PlayMode/PromiseProbes.cs`, the existing test files, new test files with `.meta`, `Assets/Scripts/Arena.cs`, `Game.cs`, `InputGhost.cs`, `InputDelayLine.cs`, `docs/JUNIE_CHANGES4.md`.
- Do not start Unity, the game or `unity test`. No sound. No `git commit`, no `git push`.
- `python Tools/inspect.py` is run by the other agent and must show no new findings.

## Raw output of round 1

```
PROBE P2 ping=400 trials=8 failures=0 worst=0.001 seed=20605 meters_after_release_arrival budget_exhausted=False
PROBE P2 ping=500 trials=8 failures=0 worst=0.006 seed=20701 meters_after_release_arrival budget_exhausted=False
PROBE P2 ping=640 trials=8 failures=0 worst=0.027 seed=20800 meters_after_release_arrival budget_exhausted=False
PROBE P2 ping=800 trials=8 failures=0 worst=0.027 seed=20900 meters_after_release_arrival budget_exhausted=False
PROBE P2 ping=999 trials=8 failures=0 worst=0.027 seed=21000 meters_after_release_arrival budget_exhausted=False
PROBE P1 ping=300 trials=4 failures=0 worst=3.810 seed=10500 best_tested_landing_distance invalid=0 budget_exhausted=False
PROBE P1 ping=400 trials=3 failures=0 worst=3.008 seed=10601 best_tested_landing_distance invalid=1 budget_exhausted=False
PROBE P1 ping=500 trials=4 failures=0 worst=6.662 seed=10701 best_tested_landing_distance invalid=0 budget_exhausted=False
PROBE P1 ping=640 trials=2 failures=0 worst=3.351 seed=10800 best_tested_landing_distance invalid=2 budget_exhausted=False
PROBE P1 ping=800 trials=3 failures=0 worst=4.428 seed=10900 best_tested_landing_distance invalid=1 budget_exhausted=False
PROBE P1 ping=999 trials=2 failures=0 worst=11.176 seed=11003 best_tested_landing_distance invalid=2 budget_exhausted=False
PROBE P6 ping=20 trials=3 failures=0 worst=0.000 seed=60000 drink_remaining no_safe_time budget_exhausted=False
PROBE P6 ping=20 trials=3 failures=3 worst=100.000 seed=60010 drink_remaining safe_time=1s budget_exhausted=False
PROBE P6 ping=60 trials=3 failures=0 worst=0.000 seed=60100 drink_remaining no_safe_time budget_exhausted=False
PROBE P6 ping=60 trials=3 failures=3 worst=100.000 seed=60110 drink_remaining safe_time=1s budget_exhausted=False
PROBE P6 ping=100 trials=3 failures=0 worst=0.000 seed=60200 drink_remaining no_safe_time budget_exhausted=False
PROBE P6 ping=100 trials=3 failures=3 worst=100.000 seed=60210 drink_remaining safe_time=1s budget_exhausted=False
PROBE P6 ping=150 trials=3 failures=0 worst=0.000 seed=60300 drink_remaining no_safe_time budget_exhausted=False
PROBE P6 ping=150 trials=3 failures=3 worst=100.000 seed=60310 drink_remaining safe_time=1s budget_exhausted=False
PROBE P6 ping=200 trials=3 failures=0 worst=0.000 seed=60400 drink_remaining no_safe_time budget_exhausted=False
PROBE P6 ping=200 trials=3 failures=3 worst=100.000 seed=60410 drink_remaining safe_time=1s budget_exhausted=False
PROBE P6 ping=300 trials=3 failures=0 worst=0.000 seed=60500 drink_remaining no_safe_time budget_exhausted=False
PROBE P6 ping=300 trials=3 failures=3 worst=100.000 seed=60510 drink_remaining safe_time=1s budget_exhausted=False
PROBE P6 ping=400 trials=3 failures=0 worst=0.000 seed=60600 drink_remaining no_safe_time budget_exhausted=False
PROBE P6 ping=400 trials=3 failures=3 worst=100.000 seed=60610 drink_remaining safe_time=1s budget_exhausted=False
PROBE P6 ping=500 trials=3 failures=0 worst=0.000 seed=60700 drink_remaining no_safe_time budget_exhausted=False
PROBE P6 ping=500 trials=3 failures=3 worst=100.000 seed=60710 drink_remaining safe_time=1s budget_exhausted=False
PROBE P6 ping=640 trials=3 failures=0 worst=0.000 seed=60800 drink_remaining no_safe_time budget_exhausted=False
PROBE P6 ping=640 trials=3 failures=3 worst=100.000 seed=60810 drink_remaining safe_time=1s budget_exhausted=False
PROBE P6 ping=800 trials=3 failures=0 worst=0.000 seed=60900 drink_remaining no_safe_time budget_exhausted=False
PROBE P6 ping=800 trials=3 failures=3 worst=100.000 seed=60910 drink_remaining safe_time=1s budget_exhausted=False
PROBE P6 ping=999 trials=3 failures=0 worst=0.000 seed=61000 drink_remaining no_safe_time budget_exhausted=False
PROBE P6 ping=999 trials=3 failures=3 worst=100.000 seed=61010 drink_remaining safe_time=1s budget_exhausted=False
PROBE P5 ping=999 trials=8 failures=0 worst=0.000 seed=50000 unreachable grid=0.4m budget_exhausted=False
PROBE P3 ping=20 trials=4 failures=0 worst=0.000 seed=30000 collision next_ping=60 invalid=0 budget_exhausted=False
PROBE P3 ping=60 trials=4 failures=0 worst=0.000 seed=30100 collision next_ping=100 invalid=0 budget_exhausted=False
PROBE P3 ping=100 trials=4 failures=0 worst=0.000 seed=30200 collision next_ping=150 invalid=0 budget_exhausted=False
PROBE P3 ping=150 trials=4 failures=0 worst=0.000 seed=30300 collision next_ping=200 invalid=0 budget_exhausted=False
PROBE P3 ping=200 trials=4 failures=0 worst=0.000 seed=30400 collision next_ping=300 invalid=0 budget_exhausted=False
PROBE P3 ping=300 trials=4 failures=0 worst=0.000 seed=30500 collision next_ping=400 invalid=0 budget_exhausted=False
PROBE P3 ping=400 trials=4 failures=0 worst=0.000 seed=30600 collision next_ping=500 invalid=0 budget_exhausted=False
PROBE P3 ping=500 trials=4 failures=0 worst=0.000 seed=30700 collision next_ping=640 invalid=0 budget_exhausted=False
PROBE P3 ping=640 trials=4 failures=1 worst=1.000 seed=30801 collision next_ping=800 invalid=0 budget_exhausted=False
PROBE P3 ping=800 trials=2 failures=0 worst=0.000 seed=30902 collision next_ping=999 invalid=2 budget_exhausted=False
PROBE P3 ping=999 trials=0 failures=0 worst=-1.000 seed=0 final_delivery_ends_run_without_spawn
PROBE P4 ping=20 trials=8 failures=8 worst=0.592 seed=40000 meters normal_ping budget_exhausted=False
PROBE P4 ping=20 trials=8 failures=8 worst=0.592 seed=40010 meters delivery_increased_ping budget_exhausted=False
PROBE P4 ping=60 trials=8 failures=8 worst=0.592 seed=40100 meters normal_ping budget_exhausted=False
PROBE P4 ping=60 trials=8 failures=8 worst=0.592 seed=40110 meters delivery_increased_ping budget_exhausted=False
PROBE P4 ping=100 trials=8 failures=8 worst=0.592 seed=40200 meters normal_ping budget_exhausted=False
PROBE P4 ping=100 trials=8 failures=8 worst=0.527 seed=40210 meters delivery_increased_ping budget_exhausted=False
PROBE P4 ping=150 trials=8 failures=8 worst=0.527 seed=40300 meters normal_ping budget_exhausted=False
PROBE P4 ping=150 trials=8 failures=8 worst=0.592 seed=40310 meters delivery_increased_ping budget_exhausted=False
PROBE P4 ping=200 trials=8 failures=8 worst=0.592 seed=40400 meters normal_ping budget_exhausted=False
PROBE P4 ping=200 trials=8 failures=8 worst=0.592 seed=40410 meters delivery_increased_ping budget_exhausted=False
PROBE P4 ping=300 trials=8 failures=8 worst=0.590 seed=40500 meters normal_ping budget_exhausted=False
PROBE P4 ping=300 trials=8 failures=8 worst=0.592 seed=40510 meters delivery_increased_ping budget_exhausted=False
```

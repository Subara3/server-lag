# Task 4 for Junie: try to break the game's promises

SERVER LAG tells its players that the game is fair although their body is up to a second late. All 106 tests pass, but they check single cases. Nobody has measured whether the promises below hold over many random situations. Try to break them. A broken promise, shown with numbers, is the best result of this task; do not make a check softer to get a pass.

The project's rules are in `.junie/guidelines.md`; where this file and the guidelines differ, this file wins.

## The promises

A **careful player** in these definitions sees something, needs 0.35 seconds to react, and then steers as well as the game allows. The keys reach the body late by the ping, as always.

1. **"Teleports are announced before they hit, so a player can learn to beat them."** From the moment the purple circle appears, a careful player can always get out of the way of that teleport, at every ping from 300 to 999.
2. **"Packet loss is announced"; the banner says LET GO.** A careful player who lets go when the banner appears is not carried on by the lost keys, at every ping from 400 to 999.
3. **"Anything unfair gets a warning first."** A delivery adds people and crates to the arena. None of them appears where a careful player, already running, can no longer avoid it. Keys already sent count: at ping 999 the body is committed to about 6.5 metres.
4. **"The blue ghost runs ahead to where your keys say you are."** If the player lets go and nothing is in the way, the body comes to rest where the ghost stood. Measure the distance, also when a delivery raises the ping while keys are on the way.
5. **"Ping 999 can be finished."** The next seat is never shut off by crates and people that stand still.

If you see another promise in the game's texts (`Hud.cs`, `Game.cs`, `README.md`) that you think is false, add it.

## Round 1: this task

1. Read the code first. For each promise, write down in the report what you expect and why, **before** any number exists.
2. Write the experiments in a new Play Mode file `Assets/Tests/PlayMode/PromiseProbes.cs` (with its `.meta`), one `[UnityTest]` per promise, marked `[Explicit]` and `[Category("Probe")]`, so that they are not part of the normal test run. They run the real `Game`, `Warper`, `Arena` and `PlayerRunner`, not a copy of the rules.
   - Seeded and repeatable. As many trials as fit in five minutes per probe on a desktop PC: put the game straight into the situation instead of playing whole runs, and advance time with `Time.captureDeltaTime`.
   - Before judging a situation as impossible for a careful player, try many ways out (for example 16 directions and standing still). It counts as broken only if none works.
   - Prove that each probe can fail: include a control where the promise is broken on purpose (for example a warning of zero seconds) and show that the probe reports it.
   - Each probe prints one line that starts with `PROBE`, with the promise number, the ping, trials, failures and the worst case with its seed, and does not assert on the failures yet.
3. Do not change the game in this round.
4. Write `docs/JUNIE_CHANGES4.md` in English: the expectations, how each probe decides, and what it cannot see.

The other agent then runs the probes through the Unity CLI on a copy and sends you the output. In round 2 you explain every failure, repair the cause in the game, and leave short regression tests in the normal suite.

## Rules

- Files you may change in this round: `Assets/Tests/PlayMode/PromiseProbes.cs` and its `.meta`, `docs/JUNIE_CHANGES4.md`.
- Do not start Unity, the game, or `unity test`. No sound. No `git commit`, no `git push`.
- Test names and comments in Japanese, as in the existing tests. The report in English. Code style as in the guidelines; the inspections must not get worse.
- The probes must not write to the leaderboard (`Leaderboard.Persist = false`) and must restore every global value they change (`Time`, `Random`, input settings).

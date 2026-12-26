# Task for Junie: implement two items from your own review

Your review is in `docs/JUNIE_REVIEW.md`. The developer decided that you implement two of the things it raised. The project's rules are in `.junie/guidelines.md`; where this file and the guidelines differ, this file wins.

## 1. Tests for the boundaries you named

In "Up to five other pre-submission priorities", item 2, you asked for targeted boundary tests. Add them as Play Mode tests in `Assets/Tests/PlayMode/GrayBoxPlayTests.cs`, in the style of the tests that are already there (the same fixture, the same helpers such as `Hold`, Japanese test names, Japanese comments that say why).

- **Delivery on the frame the time runs out.** `Game.Update` advances the clock, checks the delivery, then checks the time limit. Write a test that fixes the current rule: a delivery that happens on the frame in which the time limit is reached still counts, and the run then ends. If you find that the code does something else, do not change the game; describe what you found.
- **Start, retry and demo transitions.** A press that starts a run from the title, a press that retries from the result screen, and the demo that starts by itself after the idle time must each lead to exactly one new run in the expected state. Cover what the existing tests do not.
- **The beach ball.** Kicking it twice in a row within its cooldown, and its bounce off a wall, without any effect on the player's position, speed, drink or time.

Keep each test short and deterministic. Do not use real waiting where the existing tests step frames.

## 2. Two small fixes in the pause menu

From "Questions and risks" in your review. The developer's answers:

- **What counts as menu activity?** Any deliberate use of the mouse counts: moving it, and clicking anywhere, also outside the rows. Today only a move that changes the selected row refreshes the idle timer (`PauseMenu.ReadMouse`), so a person who is reading the menu with the mouse in hand is thrown out after 40 seconds. Ignore tiny movements (the existing threshold on `mouse.delta` is fine), so that a mouse lying on a vibrating table does not keep the menu open for ever.
- **Direct close.** `PauseMenu.Close()` and `PauseMenu.Quit()` leave `Orbit.inputOff` set when they are called directly, because only the `Step` path in `GameShow.UpdatePause` clears it. Make closing the menu restore look input in every path, in one place. Keep the behaviour that the frame which closes the menu does not also act in the game.

Add or extend a Play Mode test for each of the two fixes.

Do not change anything else about the pause menu: what a pause freezes, the 40 seconds, and the rule about recording a finished run stay as they are.

## Rules

- Files you may change: `Assets/Scripts/PauseMenu.cs`, `Assets/Scripts/GameShow.cs`, `Assets/Scripts/Game.cs` (only if fix 2 needs it), `Assets/Tests/PlayMode/GrayBoxPlayTests.cs`, and your report `docs/JUNIE_CHANGES.md`. No other file. In particular do not touch `docs/SUBMISSION.md`; the developer is editing it.
- Do not change the numbers in `GameTuning.cs`, the ping ladder, or anything a player would feel in a run.
- Do not start Unity, the game, or `unity test`. The Unity editor has this project open, and a second Unity on the same folder fails. Do not play any sound. You may read anything. The other agent will compile your change, run all tests on a copy of the project through the Unity CLI, run the JetBrains inspection (`Tools/inspect.py`) and Rider's formatter, and send you what fails.
- Do not run `git commit`, `git push`, or anything that publishes.
- Follow the code style in `.junie/guidelines.md`: no `private` keyword, `camelCase` fields with no underscore, `new Type()` in full, Japanese comments that say why.
- When you are done, write `docs/JUNIE_CHANGES.md` in English: what you changed (file and method), each test you added and what it fixes in place, anything you decided not to do and why, and what you could not check because you did not run the game.

# Task 2 for Junie: close the open items of your review

Your review is in `docs/JUNIE_REVIEW.md`. After your first task (`docs/JUNIE_TASK.md`, `docs/JUNIE_CHANGES.md`) five of its questions and the naming rules were still open. They are decided below. Implement them. The project's rules are in `.junie/guidelines.md`; where this file and the guidelines differ, this file wins.

Since your review, four methods you called unclear were renamed with Rider's Rename: `Game.RecordInput` is now `StepInput`, `Mischief.MoveBall` is `StepBallPhysics`, `Hud.DrawRankAndName` is `DrawConnectionAndRank`, `Hud.DrawTitleBoards` is `DrawTitleBoardsAndChallenge`.

## Part A. The five questions, as decided

1. **A finished run is recorded, also when the player quits before the result screen.** A run that has ended (all orders delivered, time up, or empty glass) counts. If the menu is opened during the delay after the end and the player chooses to return to the title, record the run exactly as `BeginResult` would have: move what `BeginResult` does about recording into one place that both paths call, so that it can never happen twice. The player goes to the title and sees no result screen and no name entry; the run keeps the default name, as when nobody touches the name screen. If saving the result card depends on the result screen having been drawn, skip the card and say so in your report. A run that is quit before it ended stays unrecorded, as today.
2. **What a pause freezes.** A pause stops the run, and the show waits with it: while the menu is open during a run, no new announcer or commentary line starts. A line that is already being spoken may finish. Lines that were waiting are spoken after the menu closes, unless they have become pointless by then (use the rule the announcer already has for dropping late lines, if it has one). Music and crowd sound keep playing, as today. The replay on the result screen may keep running behind the menu; it is decoration.
3. **Disabling the game while paused.** `Game.OnDisable` (or the place that already handles `OnDestroy`) must leave the time scale and the look input as they were before the menu opened, through the same single clean-up you made in `PauseMenu.FinishClosing`.
4. **How modal the menu is: no change.** A new press on a later frame after the menu has closed may start or retry a run; a booth wants the next player in quickly. F2 keeps working behind the menu; it is a staff shortcut. Write these two decisions as short comments where the code makes the choice, so that the next reader does not ask again.
5. **Losing the pointer lock opens the menu: no change.** In a browser the Esc key never reaches the game, it only releases the pointer, and a run that loses focus should pause. Say so in a comment at the place in `GameShow` that reads the lock state, if the comment that is there does not already say it.
6. **A delivery on the frame the time runs out counts: no change.** Your test already fixes this rule. Add a one-line comment at the ordering in `Game.Update`.

Add or extend a Play Mode test for each of the points 1, 2 and 3, in the style of the tests that are already in `Assets/Tests/PlayMode/GrayBoxPlayTests.cs` (the same fixture, the same helpers, Japanese test names, Japanese comments that say why). For point 1 test both directions: a finished run that is quit is recorded once, and an unfinished run that is quit is not recorded. Keep each test short and deterministic.

## Part B. The naming rules

In your review you wrote a candidate `ping-game.sln.DotSettings` and said it was not verified. Verify it and make it work.

The goal: `resharper_inconsistent_naming_highlighting` in `.editorconfig` is no longer `none`, the naming inspection runs at suggestion severity, and it accepts the names this project uses on purpose (the style is described in `.editorconfig`, under "Naming", and in `.junie/guidelines.md`, under "Code style") while it reports a name that breaks the style.

- You may run the JetBrains inspection for this part. From the project folder:
  `"$JB" inspectcode ping-game.sln --output="$OUT/naming.sarif" --format=Sarif --severity=SUGGESTION --no-build --caches-home="$JBCACHE"`
  The values of `JB`, `OUT` and `JBCACHE` are given at the end of the prompt that started you. Write the SARIF only into `OUT`, never into the repository. One run takes a few minutes. Use at most five runs.
- `python Tools/inspect.py --sarif <file>` compares a SARIF file with the recorded findings (`Tools/inspection-baseline.json`) and lists what is new. Read `Tools/inspect.py` first.
- To prove that a wrong name is reported, add two or three wrongly named members to an existing script for one run (for example `_speed` and `Speed` as private instance fields, `maxCount` as a constant), check that exactly those are reported, and remove them again. They must not be in the working tree when you finish.
- **Do not rename anything that exists.** If the working rules report names in the existing code, do not change the code. List every one in your report with file and line and say whether you think the name or the rule is wrong. Public instance fields are saved by Unity in the scene, so renaming them is not a text edit; the other agent will do any rename with Rider's Rename refactoring.
- If the rules report more than about twenty existing names, the rules do not describe this project yet: change the rules, not the count.
- Do not update `Tools/inspection-baseline.json`. The other agent will do that after reading your list.
- If you cannot make it work within five runs, set `.editorconfig` back to `none`, leave the best `ping-game.sln.DotSettings` you have in place, and report exactly what you tried and what the tool answered each time. A clear account of what does not work is a valid result.

## Rules

- Files you may change: `Assets/Scripts/PauseMenu.cs`, `Assets/Scripts/GameShow.cs`, `Assets/Scripts/Game.cs`, `Assets/Scripts/Announcer.cs`, `Assets/Tests/PlayMode/GrayBoxPlayTests.cs`, `.editorconfig` (the naming section only), `ping-game.sln.DotSettings` (new), and your report `docs/JUNIE_CHANGES2.md`. If point 1 or 2 cannot be done without one more file in `Assets/Scripts/`, change it and say why in the report. No other file. In particular do not touch `docs/SUBMISSION.md`, `README.md`, `AI_SHOWCASE.md` or the development logs.
- Do not change the numbers in `GameTuning.cs`, the ping ladder, or anything a player would feel in an ordinary run.
- Do not start Unity, the game, or `unity test`. The Unity editor has this project open, and a second Unity on the same folder fails. Do not play any sound. The other agent will compile your change, run all tests on a copy of the project through the Unity CLI, run the JetBrains inspection and Rider's formatter, and send you what fails.
- Do not run `git commit`, `git push`, or anything that publishes.
- Follow the code style in `.junie/guidelines.md`: no `private` keyword, `camelCase` fields with no underscore, `new Type()` in full, Japanese comments that say why. Reflection lookups in tests need a null check (the inspection sent your first version back for that).
- When you are done, write `docs/JUNIE_CHANGES2.md` in English: what you changed (file and method), each test you added and what it fixes in place, the result of every inspection run in Part B, the list of reported existing names if there are any, anything you decided not to do and why, and what you could not check because you did not run the game.

# Task for the Air session in Rider: the view of the arena, and the clean-up after Junie

This work is done in an Air agent session inside Rider, with Rider's own refactorings for every rename, extraction and signature change. `.junie/guidelines.md` holds the rules of the project.

State before this task: Junie built the audience screen (`docs/JUNIE_TASK3.md`, `docs/JUNIE_TASK3B.md`, `docs/JUNIE_CHANGES3.md`). The inspection sent its first version back with 11 new findings; two are left.

## 1. The arena looks small (decided by the developer)

Four versions were rendered and compared. The floor stays 28 x 18 m; the view changes. The old camera looked down so steeply that the picture was mostly floor.

- `OrbitCamera`: distance 7 to 4.6, height 1.4 to 1.1, starting pitch 25 to 13 degrees (also in `ResetView`), field of view 60 to 65. `distance`, `height` and `field of view` are saved in `Assets/Scenes/GrayBox.unity`; change them there, in `GrayBoxSceneBuilder` and in the code.
- Check: the close-up after a crash (it takes another 36% off the distance), the overview on the result screen, and a runner standing at a wall, in a corner and right behind a box. The camera must not end up inside a stand, a board or a box.
- The teleport warning on the floor is seen at a flatter angle now. It must still be noticed in time.

## 2. The demo hides the game

In the browser build the two plates "DEMO PLAY" and "PRESS SPACE / CLICK TO PLAY" cover the runner and the crashes, the commentary caption is drawn over the second plate, and the camera is 15.5 m away.

- `Hud.DrawDemo`: "DEMO PLAY" small and out of the middle; the start prompt lower, clear of the drink bar and the caption, still the easiest thing to read.
- The demo uses a camera close to the one a player has. Only the title screen keeps the wide view.

## 3. Clean-up with Rider's refactorings

- Rename `prefix` in `AudienceScreen.DrawPlaying` to `Prefix`, and fix the remaining "use object initializer" finding in the same file.
- Move the audience code of `Game.cs` (fields, `OpenAudienceScreen`, `UpdateAudience`) to where it belongs, if a refactoring makes it clearer: `Game` holds nine new members for it.
- Extract Method where a long method does several things (`Game.Awake`, `Game.Update`, `Mischief.UpdateCat`). Do not extract for the count.
- Record each refactoring: kind, from, to.

## 4. Two details on the audience screens

- Windows: the first digit of a three-digit ping is cut off at the left edge, and the number touches the line below it.
- Browser: the space before the dash is lost in `KENJI- PING 800`.

## Checks

Tests through the Unity CLI on a copy, silent. `python Tools/inspect.py`: no new finding. Rider's formatter: no change in `Assets/`. Then the browser build is opened with `?mute=1`. The difficulty numbers in `GameTuning.cs` stay.

Seen later in the browser build, with the game and the audience page connected; these belong to part 4:

- The page says `1 RUNS TODAY`.
- In a small window the `AUDIENCE SCREEN` and `FULLSCREEN` buttons lie over `PRESS SPACE TO RETRY` on the result screen and touch each other.

Counts to update when everything is done: the tests (100 before this task: 48 Edit Mode, 52 Play Mode) and the inspection findings, in `AI_SHOWCASE.md`, `.junie/guidelines.md`, `docs/SUBMISSION.md` and `Tools/inspection-baseline.json`.

How Rider was used before: `DEVLOG.md`, the two sections of 2026-12-26 about Rider (how the refactorings were called with `air-ide tool call execute_tool`, what Rider refused and what helped), and `AI_SHOWCASE.md`. Read them first. 36 refactorings are recorded there; continue that count.

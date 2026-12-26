# Questions for Junie

This file is the brief for a Junie session in Rider. It asks for a second opinion on the results of the JetBrains code inspection, and for a second pair of eyes on the newest code. Junie's answer goes into `docs/JUNIE_REVIEW.md`. The project's rules are in `.junie/guidelines.md`.

## Background

SERVER LAG is a Unity 6 game (C#), written by another AI agent in a JetBrains Air session. On 2026-12-26 that agent used Rider's refactorings (31 of them), the JetBrains inspection (`jb inspectcode`, ReSharper Command Line Tools 2026.3.2, severity SUGGESTION and above) and Rider's formatter (`jb cleanupcode`) on `ping-game.sln`. The account is in `AI_SHOWCASE.md`.

- Inspection findings: 830 on the first run, 20 now (`Tools/inspection-baseline.json`).
- The naming inspection is turned off in `.editorconfig`. The project's style is: private and public instance fields in `camelCase` with no underscore, constants and static readonly fields and local constants in `PascalCase`. Two attempts to write this as naming rules in `.editorconfig` (`dotnet_naming_rule.*`, then `resharper_csharp_naming_rule.*`) had no effect on `jb inspectcode`.
- The 20 findings that were left, with the other agent's reason for each, are in the table "The 20 that are left" in `AI_SHOWCASE.md`.

## What to do

1. Read the pause menu and its callers: `Assets/Scripts/PauseMenu.cs`, and in `Assets/Scripts/GameShow.cs` the methods `UpdatePause`, `SetVolumeStep`, `SetLookStep`, `LoadSettings`. Look for real bugs: time scale left at 0, input leaking between the menu and the game, a setting that is not saved or not restored, a state from which the player cannot get out.
2. Read the methods that Rider extracted on 2026-12-26 (`Game.Update` and what it calls in `Assets/Scripts/Game.cs`; `DrawResult` and `DrawTitle` in `Assets/Scripts/Hud.cs`; `UpdateBall` in `Assets/Scripts/Mischief.cs`). Say whether the names and the cuts are good, and whether any behaviour could have changed.
3. Say whether you agree with each of the 20 "left" decisions. If one of them hides a real problem, say which and why.
4. Write the naming rules that express the project's style, in the form Rider really reads (`.editorconfig` or a `.DotSettings` file), so that the naming inspection can be turned on again.
5. Name up to five other things you would change before a hackathon submission, most important first.
6. Write your answer to `docs/JUNIE_REVIEW.md` in English: what you read, what you found (file and line), what you recommend, and what you could not check.

## Rules

- Advice first: do not change files other than `docs/JUNIE_REVIEW.md`. If you are sure of a small fix, describe it in the report.
- Do not start Unity or the game, and do not play any sound. Unity is open in another window.
- Do not run `git commit`, `git push`, or anything that publishes.
- If you are not sure something is a bug, list it as a question.

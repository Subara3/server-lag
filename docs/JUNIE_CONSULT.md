# Questions for Junie

This file is the brief for a Junie session in Rider. It asks for advice on the results of the JetBrains code inspection, and for a second pair of eyes on the newest code. Junie's answer goes into `docs/JUNIE_REVIEW.md`.

## Background

SERVER LAG is a Unity 6 game (C#), written by another AI agent in a JetBrains Air session. On 2026-12-26 the JetBrains inspection (`jb inspectcode`, ReSharper Command Line Tools 2026.3.2, severity SUGGESTION and above) was run on `ping-game.sln`.

- First run: 830 findings. After the fixes in code: 788. After `.editorconfig` was added: 114.
- Fixed: culture-sensitive `ToString` (16), shader properties addressed by string (12), XML doc comments (3), unused members removed with Rider's Safe Delete (6), unused parameters removed with Rider's Change Signature (2), one multiplication order, one unused `using`. `PauseMenu.Step` was split with Rider's Extract Method.
- Not fixed, and the reason given by the other agent:
  - `InconsistentNaming` (509): 364 are private instance fields written `camelCase` without an underscore, 67 are public fields in `camelCase` (Unity inspector style), 59 are local constants in `PascalCase`. The project uses these styles on purpose. Two attempts to write this style as naming rules in `.editorconfig` (`dotnet_naming_rule.*`, then `resharper_csharp_naming_rule.*`) had no effect on `jb inspectcode`, so the inspection is turned off in `.editorconfig` for now.
  - `ArrangeObjectCreationWhenTypeEvident` (151): `new Type()` instead of `new()`. Kept for readability, and turned off in `.editorconfig`.
  - `CheckNamespace` (12): files in `Assets/Editor` and `Assets/Tests` use the namespace `PingGame`, not their folder name.
  - `IntDivisionByZero` in `NameEntry.cs` (`% count`): `count` includes the current button, so it is at least 1.
  - `Unity.UnknownResource` in `Sfx.cs` (`Sfx/crowd`): an optional file; the code checks for null.
  - `CompareOfFloatsByEqualityOperator` in `Ui.cs`: compares a stored value with the value just assigned, to skip a redundant update.
  - `MemberCanBePrivate.Global` (36), `LocalVariableHidesMember` (11), `RedundantArgumentDefaultValue` (9), `MergeIntoPattern` (13) and other style suggestions.

## What to do

1. Read the pause menu and its callers: `Assets/Scripts/PauseMenu.cs`, and in `Assets/Scripts/GameShow.cs` the methods `UpdatePause`, `SetVolumeStep`, `SetLookStep`, `LoadSettings`. Look for real bugs: time scale left at 0, input leaking between the menu and the game, cursor lock state, gamepad handling, saved settings, behaviour on the title and result screens.
2. Say whether you agree with each "not fixed" decision above. If one of them hides a real problem, say which and why.
3. Write the naming rules that express the project's style (see `.editorconfig`), in the form Rider really reads (`.editorconfig` or a `.DotSettings` file), so that the naming inspection can be turned on again. Say also whether the two public fields in `PascalCase` (`Game.AskName`, `Hud.ShowStats`) should be renamed.
4. Name up to five other things you would change before a hackathon submission, most important first.
5. Write your answer to `docs/JUNIE_REVIEW.md` in English: what you read, what you found (file and line), what you recommend, and what you could not check.

## Rules

- Advice first: do not change files other than `docs/JUNIE_REVIEW.md`. If you are sure of a small fix, describe it in the report.
- Do not start Unity or the game, and do not play any sound. Unity is open in another window.
- Do not run `git commit`, `git push`, or anything that publishes.
- If you are not sure something is a bug, list it as a question.

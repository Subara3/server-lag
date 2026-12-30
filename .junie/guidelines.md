# Guidelines for Junie in this project

SERVER LAG is a Unity mini game for an esports booth: you carry drinks to the players, and every delivery makes your own ping worse. This file tells an agent how to work in the repository. The same rules were followed by the Air agent that wrote the game.

## The project

- Unity 6000.1.3f1, URP 17.1, Input System. One scene: `Assets/Scenes/GrayBox.unity`.
- All game code is in `Assets/Scripts/`, in the namespace `PingGame`. Almost everything in the scene is built at run time from code, so there are few asset files.
- `Assets/Tests/EditMode/` and `Assets/Tests/PlayMode/` hold 106 tests. The Play Mode tests run the real game.
- `Assets/Editor/` holds the scene builder and the build menu. `Tools/` holds the Python scripts that made the sounds, the voice, the packages and the video.
- `README.md` has a map of the repository. `DEVLOG_en.md` says what was done, in order.

## Rules that must not be broken

1. **Third-party files must be redistributable.** Only CC0 or OFL files go into the repository. Nothing from the Asset Store, nothing bought. Every file that was not made here is listed in `CREDITS.md` and `ThirdParty/` with its source and licence. If the origin of a file is in doubt, say so and do not add it.
2. **No Riot Games art, names or assets.**
3. **Do not start `Unity.exe` yourself.** An agent drives Unity only through the Unity CLI (`unity test`, `unity build`, `unity command`). This was decided by the developer after reading Unity's terms.
4. **No sound.** Every automated run is silent. In batch mode the game sets the listener volume to 0. When you open the browser build, add `?mute=1` and do not raise the volume.
5. **Do not commit, push, publish or create a release** unless the developer asks. Do not add an AI co-author line to a commit.
6. **Nothing personal in public files:** no user names in paths, no e-mail addresses, nothing about the developer's private life.
7. **The title, the licence and what gets published** are the developer's decisions.

## How to check a change

1. It compiles and the tests pass: `unity test . --mode EditMode` and `unity test . --mode PlayMode`.
2. Rider's inspections do not get worse: `jb inspectcode ping-game.sln --output=inspect.sarif --format=Sarif --severity=SUGGESTION --no-build`. The current baseline and its explained `InconsistentNaming` finding for `AudienceScreen.DrawPlaying.prefix` are recorded in `AI_SHOWCASE.md`. A new finding is either fixed or explained.
3. The formatter agrees: `jb cleanupcode ping-game.sln --profile="Built-in: Reformat Code" --no-build` changes nothing in `Assets/`.
4. A change that players can see is checked in a build, not only in the editor. Some bugs in this project appeared only in the browser build.

## Code style

The style is written in `.editorconfig`, and Rider's formatter and inspections follow it.

- `private` is not written. A member with no modifier is private.
- Constants, static readonly fields, public readonly instance fields and public static fields are `PascalCase`; public API reads like properties. Other fields are `camelCase` with no underscore, including mutable public instance fields shown in the Inspector.
- `new Type()` is written in full, not `new()`.
- A call that draws one thing stays on one line, even when the line is long.
- Comments in code are Japanese and say why, not what. Text the player sees, documents for judges and commit messages are English.
- Prefer Rider's refactorings (Rename, Extract Method, Change Signature, Safe Delete) to editing text, so that every usage is updated. When a serialized field is renamed, keep Rider's `FormerlySerializedAs`.
- Public fields of `GameTuning` and `BoothConfig` are settings that Unity or a JSON file fills in. Do not rename them without a reason: `booth.json` on a booth machine uses these names.

## What the game must stay

- One run is 120 seconds at most, and playable with no explanation.
- The camera answers at once. Only the body obeys late, by the ping on screen. The ladder is 20, 60, 100, 150, 200, 300, 400, 500, 640, 800, 999.
- Anything unfair gets a warning first (the purple circle before a teleport, the banner before packet loss).
- The numbers that set the difficulty are in `GameTuning.cs`. They were chosen from measured runs of the bot; change them only with a new measurement.

## Reporting

Write down what you did and with which tool in `DEVLOG.md` (Japanese) and `DEVLOG_en.md` (English), facts only. Say what you did not check.

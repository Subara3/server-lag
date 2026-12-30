# The full record of how JetBrains tools and AI were used

The short version is [AI_SHOWCASE.md](../AI_SHOWCASE.md).

This page states what was actually done, and what was not. The day-by-day record is in [DEVLOG.md](../DEVLOG.md) (Japanese) and [DEVLOG_en.md](../DEVLOG_en.md) (English translation).

## The setup

- **IDE:** JetBrains Rider 2026.3 with the Unity project open. Its refactorings were called by the agent, and its inspections and its formatter were run from the command line (see below).
- **Agent:** an AI coding agent running in an Air agent session inside Rider. The agent wrote the code, ran Unity, read the results and fixed what it found, in the same session as the IDE.
- **Person:** one developer, who set the direction, played the builds, and made the decisions listed at the end of this page.

## What the agent did in the session

### Wrote the game

All C# in `Assets/Scripts/`, `Assets/Editor/` and `Assets/Tests/`, the six shaders in `Assets/Resources/Shaders/`, and the browser page in `Assets/WebGLTemplates/Booth/`. There are almost no art files: the arena, the tray and drink, the interface and the parody ads on the sponsor boards are drawn by code, and the QR code comes from an encoder written for this project. The music and crowd sounds are CC0 recordings that the agent searched for, licence-checked page by page and chose by measurement (length, tempo, loudness), because it cannot hear; a computed soundtrack remains as the fallback. The people are nine CC0 models by Quaternius; the agent found them, checked the licence shown for each one, converted them with a Blender script (`Tools/convert_characters.py`) and wrote the code that animates them.

### Checked its own work without a person at the keyboard

The Unity editor stayed open for play-testing, so the agent kept a copy of the project in a temporary folder and ran Unity there in batch mode. One loop was repeated for every change:

1. **Compile and run the tests.** Edit Mode tests for the pure logic, Play Mode tests that drive the real game with a virtual keyboard.
2. **Look at pictures.** Temporary tests rendered the arena and every screen of the interface to PNG files, and the agent read the images. This found things the tests could not: a teleport warning that had turned white instead of purple, characters that had become giants after a mesh name was wrong, interface colours washed out by the linear colour space, a result card that read "1 crashes".
3. **Measure what cannot be seen.** The agent cannot hear, so the generated music was written to WAV files and checked by numbers: peak level, clipping, the pitch of the first notes, kick drums on the beats, energy per frequency band. The first mix had 94% of the drum energy below 150 Hz; hi-hats and claps were raised and the bass moved up an octave.
4. **Compare with a reference.** The QR encoder's output was compared module by module with an established library for six input lengths, then read back from a rendered result card.
5. **Play the browser build.** The agent served the WebGL build on localhost, opened it in Chrome through a browser extension, started a run, crashed on purpose and read the result screen and the console.

### Found bugs that only exist in a build

Two problems never appeared in the editor:

- The browser build showed a pink floor: the standard material is not included in a build unless something refers to it. A material asset was added under `Resources`.
- The browser build stopped while building the first seat. A debug build with stack traces pointed at `GameObject.CreatePrimitive`: the build had stripped the collider it adds. All shapes are now made from built-in meshes with explicit colliders, and a test compares them with the primitives.

### Used a bot as a tool

`Bot.cs` steers through the same delayed input as a player. It plays the attract-mode demo, and a temporary test ran it at four times speed for 53 rounds at three skill levels.

The result changed the game. With the first numbers (a delivery refilled 30% of the drink, a crash cost 25%), every bot finished all eleven deliveries, including one that crashed 27 times. With a refill of 10% and a cost of 30%, the bot that ignores its lag ended at ping 640 in three rounds out of four (the measurement was stopped early, so only one round of a better bot was run with these numbers; it finished). Those are the numbers now in `GameTuning.cs`. A bot is not a person, so this still needs play-testing with people.

## Rider's refactorings, inspections and formatter, driven by the agent (2026-12-26)

Until the last day the agent had only edited text. The developer read the first draft of this page, which said so, and asked for Rider's own tools to be used for the finish, and then to be used as far as they go. This is what happened, in two rounds on the same day.

### Refactorings: 36 applied by Rider

The Air session gives the agent a command that calls Rider's refactorings on the open solution. Rider finds every usage, so nothing is left to a text search.

| Refactoring | Count | Where |
|---|---|---|
| Extract Method | 16 | `Hud.DrawResult` (4), `Hud.DrawTitle` (3), `Game.Update` (5), `Mischief.UpdateBall` (2), `PauseMenu.Step` (2) |
| Safe Delete | 10 | `Game.PauseBusy`, `Humanoid.AimHand`, `Humanoid.Has`, `Look.FitText`, `Look.FlatText`, `GrayBox.Lag`, two unused overloads of `GrayBox.Box` and `GrayBox.Cylinder`, then `GrayBox.Material` and its cache, which the deletions had left unused |
| Rename | 8 | `PauseMenu.Row.Look` to `LookSpeed`, `Game.AskName` to `askName`, `Hud.ShowStats` to `showStats` (usages in the tests included). Later, on the advice of Junie's review, four of the extracted methods: `Game.RecordInput` to `StepInput`, `Mischief.MoveBall` to `StepBallPhysics`, `Hud.DrawRankAndName` to `DrawConnectionAndRank`, `Hud.DrawTitleBoards` to `DrawTitleBoardsAndChallenge`. And `Arena.Seat.cups` to `Cups`, the one name that the naming rules reported when they were switched on (see Junie, below) |
| Change Signature | 2 | unused parameters of `Mischief.PoseCat` and `Hud.DrawBoard`, with their call sites |

What the long methods look like now (the extracted methods are shown under their present names):

| Method | Lines before | Lines after | Extracted |
|---|---|---|---|
| `Hud.DrawResult` | 119 | 41 | `DrawConnectionAndRank`, `DrawChallengeBadge`, `DrawResultCardAndCode`, `DrawResultBottomBand` |
| `Game.Update` | 110 | 59 | `UpdateMoodAndMusic`, `UpdateOutsideRun`, `UpdateDemo`, `StepInput`, `TickLastSeconds` |
| `Mischief.UpdateBall` | 88 | 24 | `KickBallIfTouched`, `StepBallPhysics` |
| `Hud.DrawTitle` | 84 | 44 | `DrawTitleLogo`, `DrawTitleHowTo`, `DrawTitleBoardsAndChallenge` |
| `PauseMenu.Step` | 64 | 17 | `ReadMouse`, `ReadGamepad`, and `ReadKeyboard` by hand |

Things Rider did that a text edit would not have:

- For the blocks of `Game.Update` that end the frame early, it made the new methods return `bool` and wrote `if (UpdateOutsideRun()) return;` at the call.
- For the ball's movement (extracted as `MoveBall`, now `StepBallPhysics`) it saw that the block changes one local variable and returned it: `position = StepBallPhysics(dt, position);`.
- `askName` and `showStats` are fields that Unity saves in the scene. Rider added `[FormerlySerializedAs("AskName")]` by itself, so the saved value is not lost by the rename.
- When the last use of a `Dictionary` went away with a Safe Delete, it removed the unused `using` too.
- Safe Delete picked the unused overload of two methods with the same name, and a preview showed which one before anything was deleted.

What did not work:

- In the first round, after the second extraction in one file, Rider answered "file has 1 lines" for that file and refused the third extraction and a rename, while it still worked on other files. The third method (`ReadKeyboard`) was extracted by hand. In the second round the rename went through.
- In the second round one extraction was reported as applied but was not in the file on disk afterwards. From then on the agent checked the file after every call, and applied that one again.
- Rider only knows the files of the solution. A capture test in `Tools/video/` uses one of the renamed fields and had to be changed by hand.

### Inspections: 830 findings, then 114, then 20

The agent installed JetBrains' ReSharper Command Line Tools 2026.3.2 and ran `jb inspectcode` on the solution: the same inspection engine as Rider, with a report a program can read.

| | Findings |
|---|---|
| First run | 830 |
| After the first fixes and after the project's style was written into `.editorconfig` | 114 |
| After the second round | 20 |

- **Real defects found.** Sixteen places formatted a number or a date with the system's culture. On a machine set to German, the result screen would have shown "12,5 S", and the date that names "today's ranking" depended on the system calendar. All now use the invariant culture. Twelve shader properties were set by name and now use cached ids.
- **Names that hid Unity's own.** Thirteen locals and parameters called `name`, `tag`, `light` or `renderer` hid members of `UnityEngine.Component`. Nothing was broken, but `name` inside a `MonoBehaviour` reads as the object's name. They were renamed (`connection`, `tagWidth`, `lamp`, `meshRenderer` and so on).
- **Smaller API.** 26 constants, methods and properties that nothing outside their class uses are no longer public.
- **Modern C# where it reads better.** Character ranges as patterns (`c is >= 'A' and <= 'Z' or >= '0' and <= '9'`), `?.` and `??`, `^1`, object initializers, `Array.Empty`.
- **Settled by configuration (672).** 509 findings were names: private fields in `camelCase` without an underscore, public fields in Unity's `camelCase`, local constants in `PascalCase`. That is the style of the project, not a defect. The agent tried twice to express it as naming rules in `.editorconfig` and both attempts had no effect, so the naming inspection was turned off there with a comment that states the style. That was the state at submission. On 2026-12-27 Junie wrote the style as naming rules that Rider reads (`ping-game.sln.DotSettings`), and the naming inspection is on again for the game code (see Junie, below). Two more style rules (`new Type()` written in full, and one namespace for the whole Unity project) are set the same way.
- **An annotation instead of a suppression.** The bot's settings are assigned by the video capture test, which is outside the solution, so Rider reported them as never assigned. The class is marked `[PublicAPI]` (JetBrains.Annotations, which ships with Unity) with a comment that says who the caller is.

The 18 currently recorded findings, and why:

| Finding | Count | Why it stays |
|---|---|---|
| Can be private | 5 | Four are entry points (`ApplyBooth`, `ApplyCamera`, `QueueJump`, `BigScreen.Eye`); one is the public palette colour `Look.DeepBlue`. |
| Inconsistent naming | 1 | `AudienceScreen.DrawPlaying` has a local constant named `prefix`. The requested Rider Rename to `Prefix` was not available in the continuation session, so it remains documented rather than being changed by text replacement. |
| Convert to `using` declaration | 3 | The braces show how long a web request lives. |
| Redundant default argument | 2 | `InputActionType.Value` and a date in a test about dates are written out on purpose. |
| Division by zero | 1 | The divisor counts buttons in a row that always contains the current button. |
| Unknown resource | 1 | `Sfx/crowd` is an optional file, and the code checks for null. |
| Float equality | 1 | Compares a stored value with the one just assigned, to skip a redundant update. |
| Redundant `return`, unused parameter | 2 | Both are in a method whose body exists only in the browser build (`#if UNITY_WEBGL`). |
| Unused enum member | 1 | `FadeRight` is pattern 3 of the interface shader, which has the branch for it. It is kept as a named capability of the shader. (An earlier reason given here, that the numbering had to stay, was wrong: the values are written out, as the Junie review pointed out.) |
| Unused return value | 1 | `GrayBox.Capsule` returns the object like its siblings. |

`Tools/inspect.py` runs the inspection and compares the result with `Tools/inspection-baseline.json`, which records every finding by kind, file and text. It exits with an error when a kind has more findings than recorded, or when a finding appears that is not in the record. It uses a fresh cache for every run: after a change of settings, an old cache returned findings that the new settings no longer produce (Junie ran into this, see below).

### Formatter: the code and Rider now agree

`jb cleanupcode` with the profile "Built-in: Reformat Code" is Rider's formatter on the command line. The first run rewrote 42 files (1,664 lines added, 540 removed), because Rider's defaults are not this project's style (it wrapped the long drawing calls and added blank lines everywhere). The agent did not accept that, and did not give up on the formatter either: it wrote the project's formatting into `.editorconfig` (line length, blank lines, "keep the arrangement the author chose") and ran it again. Over four runs the added lines went 1,664, 582, 170, 168. The last 168 were accepted, because there the formatter was right: one statement per line, comments in one column, initializer braces on their own lines. A run on the result changes nothing.

`.editorconfig` also says that `private` is not written. After that line was added, the methods Rider generated in Extract Method came without `private`, in the project's style, with no hand editing.

### A view inside Rider

The agent showed the inspection result as a page in the Air session view, next to the code: `air-ide ui present` takes a description of the page (A2UI messages) and Rider draws it with its own components. The description is in `docs/air-view/inspection-before-after.a2ui.json`, and this is the page as Rider drew it:

![The Air session view in Rider, showing inspection findings before and after](air-view/inspection-before-after.png)

The first attempt to show a page failed, because the machine was busy composing the video and the view did not start in time; it worked on the second try.

### What it cost, and how it was checked

- One inspection run was started while a video was being captured. The capture depends on real time, so that run of the bot came out different (it delivered all eleven drinks) and the capture had to be repeated on an idle machine.
- One of the agent's own scripted renames (not Rider's) also changed `name` inside an object initializer. The compiler caught it.
- After the 2026-12-30 continuation: all 106 repository tests of that version pass (48 Edit Mode, 58 Play Mode) through the Unity CLI on a copy, silently. The inspection records 18 findings, including the documented `prefix` naming finding; a repeated formatter run was hash-checked across 483 tracked or non-ignored untracked files under `Assets` and changed none. At submission the number of tests was 78, and that is the number on the Devpost page.

To repeat: clone into a folder named `ping-game` (Unity names the solution after the folder, and Rider reads the naming rules from `ping-game.sln.DotSettings`), open the project once in Unity or Rider so that `ping-game.sln` exists, run `dotnet tool install -g JetBrains.ReSharper.GlobalTools`, then `python Tools/inspect.py`.

### Continuation on 2026-12-30

- The arena camera now uses the closer framing (4.6 m distance, 1.1 m height, 13 degree pitch, 65 degree field of view) with an obstruction cast. The demo has a small upper-left label and a lower start prompt. The audience ping and unit were repositioned; the browser page now uses the singular `RUN TODAY`, gives the ping suffix space after the player name, and places its two controls below the top-right timer.
- The six camera regression tests were added in `GrayBoxPlayTests.cs`. Edit Mode passed 48/48 and Play Mode passed 58/58. The WebGL build succeeded in the verification copy at 30,000,811 bytes with zero build errors. The audience page's waiting state rendered in the browser; the game page stayed at its loading screen, so demo layout and the buttons over the result prompt were not visually confirmed. The Windows audience screen was not re-rendered because the supplied capture script would overwrite existing images.
- No Rider refactoring was applied in this continuation; the historical total remains 36. The requested Rename (`AudienceScreen.DrawPlaying.prefix` to `Prefix`), Move of the audience members out of `Game.cs`, and Extract Method operations on `Game.Awake`, `Game.Update` and `Mischief.UpdateCat` were not performed because no Rider refactoring action was exposed in the session. No text-based substitute was used.
- The inspection baseline was updated from 20 to 18 findings. The remaining `InconsistentNaming` result for `prefix` is explicitly explained above; all other findings match the recorded baseline. `GameTuning.cs` was not changed.

## Junie

- `.junie/guidelines.md` holds the rules of this project for Junie: what must not be broken (licences, no direct start of Unity, no sound), how to check a change with the tests, the inspection and the formatter, and the code style.
- **Junie reviewed the code on 2026-12-26.** The brief is [docs/JUNIE_CONSULT.md](JUNIE_CONSULT.md) and Junie's answer, unedited, is [docs/JUNIE_REVIEW.md](JUNIE_REVIEW.md). It was Junie CLI 26.12.2 (model `gpt-6.1-terra`, medium effort), started from the command line by an agent session with the brief as its task, after the developer had signed in. It was not started from the Rider window: an attempt to start a Junie session from the Air session was refused three times (the IDE answered that it knows no such agent), and the registry of agents that Rider keeps pointed to JetBrains' release of the Junie CLI, which was then installed (signature and published hash checked).
- The review was read-only: Junie read the code and compared the extracted methods with the commit before the extraction, and ran nothing. Its instruction was to write only the review file.
- What it found:
  - Two things it calls confirmed bugs. The M key can turn the sound on in a run that was started silent (the `?mute=1` address, or an automated run). The booth settings accept a run of up to 170 seconds although the project's own rule is two minutes. The agent checked both against the code and they are as Junie says. The developer decided to fix both, and they were fixed the same day: an automated run now stays silent whatever is pressed, a choice made in a silent-start run is not saved, and the settings allow 120 seconds at most. A test covers each.
  - No change of behaviour from Rider's 16 Extract Method refactorings. It would rename a few of the new methods whose names say less than they do (`RecordInput`, `MoveBall`, `DrawRankAndName`). They were renamed on 2026-12-27 with Rider's Rename, and `DrawTitleBoards` with them.
  - On the 20 findings that were left: it agrees with 11, and accepts 9 with reservations. One reservation was a mistake in this page: the reason given for keeping `FadeRight` was wrong, and has been corrected in the table above.
  - A weakness in `Tools/inspect.py`: it compared only the count per kind of finding, so a new finding could hide behind a fixed one. This was changed the same day: the baseline now records every finding by kind, file and text. That also confirmed the eight members that Junie could only name as "likely".
  - Seven questions about the pause menu (what counts as activity, what a pause should freeze, and others), and a candidate `.DotSettings` file for the naming rules, marked by Junie as not verified. The developer answered two of the questions and Junie implemented them (next point). The other five and the `.DotSettings` file were closed in a second task on 2026-12-27 (the point after that).
- **Junie then implemented two items of its own review**, the same day. The task is [docs/JUNIE_TASK.md](JUNIE_TASK.md), Junie's report is [docs/JUNIE_CHANGES.md](JUNIE_CHANGES.md), and the change is one commit, "Junie: ten boundary tests and two pause-menu fixes from its own review".
  - Ten Play Mode tests for the boundaries its review had named: a delivery on the frame the time runs out (it counts, and the last delivery still ends the run as a clear), one new run per start, retry and demo, the beach ball's cooldown and wall bounce with no effect on the player, and the two fixes below.
  - Two fixes in the pause menu. A person who moved or clicked the mouse without changing the selected row was treated as idle and sent to the title after 40 seconds; now any deliberate mouse use counts, and a tiny movement still does not. Closing the menu by a direct call left look input switched off; closing and quitting now restore it in one place.
  - How the work was split. Junie wrote the code and did not start Unity: this project lets an agent reach Unity only through the Unity CLI, on a copy, with the sound off, and that loop already ran in the Air agent session. That session compiled Junie's change and ran everything. All 36 Edit Mode and 45 Play Mode tests passed on the first run, Junie's ten included. The JetBrains inspection did not pass: `Tools/inspect.py` reported five new findings (reflection lookups in the new tests, used without a null check). They were sent back to the same Junie session, which fixed them in about a minute. After that the inspection was back at 20 findings, Rider's formatter changed nothing, and the tests passed again.
  - The script that stopped Junie's first version is the one that Junie's review had asked to be made stricter a few hours earlier. Every change goes through it, whoever wrote the change.
- **Junie then closed the rest of its review**, on 2026-12-27, after the submission. The developer asked for the open items to be finished. The answers to the five open questions were proposed by the agent in the Air session and are written in [docs/JUNIE_TASK2.md](JUNIE_TASK2.md); Junie's report, unedited, is [docs/JUNIE_CHANGES2.md](JUNIE_CHANGES2.md). The same Junie CLI was used, in one session with one follow-up, and its work is two commits whose messages start with "Junie:".
  - Three changes in the game. A run that has ended is now recorded also when the player opens the menu and returns to the title before the result screen (the recording moved into one method that both paths call, so it cannot happen twice; a run that is quit before it ended is still not recorded). While the menu is open during a run, the announcer and the commentary start no new line, and a line that was waiting is spoken after the menu closes unless it has become too late. If the game object is disabled while the menu is open, the time scale and the look input are put back. A Play Mode test covers each.
  - Three decisions that needed no code, written as comments where the code makes the choice: a new press after the menu has closed may start the next run, F2 works behind the menu, and losing the pointer lock in a browser opens the menu.
  - The naming rules. Junie's first attempt did not reach the goal within the five inspection runs it was given, and its report says so: the old inspection cache returned findings from the old settings, and with a fresh cache its rules reported fourteen existing names, nine public fields and five test methods with Japanese names. It set the inspection back to off, as instructed, and listed the names. The reading of that list was that the names were right and the written rule was too coarse: a public field that Unity does not save is API and is written in `PascalCase`. In a second round Junie wrote that into the rules, exempted the tests in `.editorconfig`, and turned `Game.Autopilot` into a property. All five wrongly named probes it added for one run were reported, and removed again. The last run reported one existing name, `Arena.Seat.cups`, which did break the rule; it was renamed with Rider's Rename. The naming inspection is now on: 509 findings at the first inspection, none now in the game code (the tests are exempt, because their names are Japanese sentences), and that one field is the only name that was changed for it.
  - How it was checked. Junie did not start Unity. The agent session compiled both rounds and ran all tests through the Unity CLI, silent, on a copy: 36 Edit Mode and 52 Play Mode tests passed on the first run each time (34 and 47 of them are in the repository). `Tools/inspect.py` reports 20 findings and none is new. Rider's formatter changed nothing.
  - What Junie's report says was not checked, because it did not run the game: the browser pointer lock, the actual speech, and the look and saving of the card on an early quit. The tests cover the logic; these have not been checked in a build.
- **Junie then checked the game against its own explanations**, on 2026-12-30: predictions first ([docs/JUNIE_CHANGES4.md](JUNIE_CHANGES4.md)), then a check for each, two fixes and four regression tests. The numbers are in [DEVLOG_en.md](../DEVLOG_en.md).
- In this review and the two tasks after it, Junie wrote thirteen tests, five fixes in the pause menu and the end of a run, and the naming rules. The audience screen and the check above came later.
- No code was generated by any other AI tool.

## Decisions made by the person

- The game idea, and the rule that the camera answers at once while only the body lags.
- "Every hazard must be announced, so a player can learn to dodge it" - which shaped the teleport and packet-loss warnings.
- Replacing a commercial sound bundle with CC0 sounds so that everything in the repository can be redistributed.
- The booth direction: turnover, a card to share, a ranking, sponsor boards.
- The look of the interface: bold, slanted, high-contrast.
- Title, licence and publication.

## Characters and the drink (2026-12-26)

After playing the build, the author asked for better-looking people and for a tray and glass that do not look glued together. The same agent session did the following.

- **Finding models that may be redistributed.** Bought assets cannot go into a public repository, so the agent looked for CC0 models. The author's download folder for the chosen packs refused downloads that day ("quota exceeded"), so the agent took the same models one by one from Poly Pizza and used only those that site labels CC0. Three models labelled CC-BY 3.0 there were left out.
- **Conversion.** Blender 3.5 was already on the machine. A background Blender script joins each character's four meshes, keeps ten animations in one shared file and writes FBX. An `AssetPostprocessor` (`Assets/Editor/CharacterImport.cs`) sets the import options, so a fresh clone imports them the same way.
- **Animation by code.** `Humanoid.cs` plays the walk and run clips, then overrides bones after the animation: a two-bone solver keeps the right hand under the tray, seated players get bent legs and typing hands, and anyone knocked over flails arms and legs.
- **Tray and drink.** `DrinkTray.cs` follows the hand on a spring; the glass slides and rocks on the tray and the liquid surface tilts with acceleration (a mesh rebuilt every frame, drawn by `Drink.shader`). It is visual only and does not change the score.
- **What the screenshots caught.** The first render showed a floating tray and no person: the model was scaled to almost nothing because `SkinnedMeshRenderer.localBounds` is unreliable for this rig. The second showed seated players with feet stretched to the floor: in this rig the foot bones are not children of the shin bones. Both were found by reading the rendered images, not by tests, which passed throughout.
- **Checked:** all EditMode and PlayMode tests pass in batch mode with sound off, including a new PlayMode test for the models and the tray (the repository now has 16 PlayMode tests); the new look was read from 18 rendered images.

## Sound made by an agent that cannot hear (2026-12-26)

The author asked for crowd reactions, punchier effects, an announcer, a bigger spill, and a name screen for the ranking.

- **Crowd.** The agent searched Freesound for CC0 recordings, read the licence on each sound's own page, and cut 17 reactions out of eight recordings (`Tools/cut_crowd.py`). It chose the cut points from the loudness curve of each file, since it cannot listen.
- **Effects.** Seventeen effects (the "bzzzt" when the ping rises, the stutter of packet loss, a fanfare, key clicks) are computed by `Tools/make_sfx.py` from sine sweeps, noise and envelopes. Nothing was recorded or downloaded for them.
- **Announcer.** Kyutai's Pocket TTS was already on the machine. `Tools/make_voice.py` reads each of the 66 lines six to eight times, transcribes every take with faster-whisper, and keeps a take only if the transcript matches the written line. A small recogniser accepted takes that a large one heard differently ("New number one!" came back as "No, go on."), so the selection was redone with the large one and three lines were reworded until every line passed. The model is licensed CC BY 4.0 and the voice comes from Kyutai's CC0 voice donations; both are recorded in `CREDITS.md`.
- **What this does not prove.** A transcript shows that a line is intelligible. It does not show that it sounds excited, or that the volume sits well against the music. That was left for the author to judge by ear.
- **Impact and name entry.** `Impact.cs` adds a short freeze, a camera punch, rings, sparks and drink that flies in arcs and stays on the floor as coloured stains. `NameEntry.cs` is an on-screen keyboard for runs in today's top five; it is skippable and closes itself after 20 seconds, so a queue is not held up.
- **What the screenshots caught.** The impact flash hid the fall it was meant to underline; the name screen's backdrop was too thin, because colours blend in linear space; the caption covered the replay legend. All three were fixed and rendered again.

## A video made without a screen recorder (2026-12-26)

The developer suggested a video in the style of a live commentary: "what kind of game is this?". The agent made it from start to finish, and never played a sound on the machine (in this project every automated check runs silently).

- **Footage.** A Play Mode test ran through the Unity CLI plays one run with the game's own bot at a fixed 30 frames per second and writes every frame to disk. The sound is taken with Unity's `AudioRenderer`, which writes the game's mix to a file while the speakers get silence. The same test logs which frame each delivery, crash, teleport warning and packet loss happened in.
- **Choosing the player.** The first take used the strongest bot, which finished all eleven deliveries in 35 seconds and left no time to explain anything. The agent then ran 27 silent, picture-less runs with different bot settings and picked a weaker, more human setting that crashes often.
- **Commentary.** Two commentators were written against the event log, so that "Packet loss!" is said when packet loss happens. The lines were generated with the same open text-to-speech model as the in-game announcer. Because the agent cannot hear, every take was transcribed with a speech recogniser and only takes heard as written were kept; the finished sound track was transcribed again to check that every line is understood over the crowd.
- **Editing.** A Python script draws subtitles, a checklist that ticks off each rule as it is explained, and frames around the ping and input-delay displays, mixes the voices over the game sound, and encodes the video. The opening shot is a crash from the same run at half speed.
- **What the agent could not judge:** how the voices and the mix actually sound. The developer has to listen before publishing.
- **Made twice.** After the developer had approved the first version, one water sound in the game was removed because its origin was questioned (see CREDITS.md). The sound could have been in the video, so the footage was captured again and the commentary was fitted to the new run, which went differently: one line was dropped, one was replaced, and the times were set again from the event log.

- **A second cut, from looking at the first (2026-12-27).** Asked what could still be improved, the agent laid the finished video out as contact sheets and wrote down what a judge would not see: the delay itself, how the JetBrains tools were used, and the falls, which were small on screen. It captured a second, scripted test (three key presses at ping 500) and shows it in a small window with the keys and the body half a second apart; it moves the picture in at each spill; and it added a 21-second card on how the game was built, with numbers taken from this file. The same recorded run was used.

The scripts are in `Tools/video/`.

## A rules check, and the day the agent stopped itself (2026-12-26)

- **Asked for:** "Check everything against the hackathon rules now, with evidence, so nobody is in trouble later."
- **What the agent read:** the Official Rules and Submission Specifics, every licence page of every third-party file again (13 on Freesound, 2 on OpenGameArt, 9 on Poly Pizza, the Kenney licence files, the font licence, the model card of the speech model), and the terms of the tools it was using itself.
- **What it fixed:** there was no `.gitignore`; the credits were in Japanese only (the rules ask for English); the builds carried no licence files; the built game still named the Unity template's company as its author.
- **What it found about itself:** Unity's terms, updated a few weeks earlier, name the Unity CLI as the route for AI agents. The agent had been starting `Unity.exe` in batch mode directly. It could not tell whether that counts, so it stopped starting Unity, kept working on what did not need it (the documents, and code checked with `dotnet build` alone), and asked. The person chose the Unity CLI; the agent read the installer before running it, and tests and builds now go through `unity test` and `unity build`.
- **The same day's request:** "a cat, a ball, and tell the fallen player their controller is probably fine". All three were built without colliders and with their own random numbers, so the difficulty measured earlier stays as measured, and four Play Mode tests hold that in place.

# Submission text (Devpost)

Text to paste into the Devpost form. The form's own field names may differ; each block below says what it is for.

## Project name

SERVER LAG

## Tagline (one line)

A two-minute booth game that turns lag into the attraction: deliver drinks in an esports arena while every delivery makes your own ping worse.

## Category

Category 3: Event Mini Game

## Links

- Play in the browser: https://subara3.com/freegame/server-lag/
- Source: https://github.com/Subara3/server-lag
- Windows build: https://github.com/Subara3/server-lag/releases/latest
- Video: https://youtu.be/s5lxyN4QXno

## Video on YouTube (title and description)

Title:

```
SERVER LAG: every drink you deliver makes your ping worse (Cloud9 x JetBrains Hackathon)
```

Description:

```
SERVER LAG is a two-minute booth game for esports events. You are the drink runner in an arena. Every drink you deliver makes your own ping worse, from 20 ms up to 999 ms. The camera still answers at once; only your body obeys late.

Play in the browser: https://subara3.com/freegame/server-lag/
Source (MIT): https://github.com/Subara3/server-lag
Windows build: https://github.com/Subara3/server-lag/releases/latest

Built for the Cloud9 x JetBrains "Sky's The Limit" Hackathon, Category 3 (Event Mini Game). Made with Unity 6 and C# in JetBrains Rider, with an AI coding agent in a JetBrains Air session, and Junie.

The run in this video is played by the game's own bot, through the same delayed input as a player. The commentators' voices are synthetic (Kyutai Pocket TTS). The leaderboard names and the booth statistics are sample data. Music and sound effects are CC0; the sources are in CREDITS.md in the repository.
```

Settings: public; not made for kids.

## The problem, and who it is for (short pitch)

A booth at an esports event has about two minutes of a passer-by's attention, and three jobs to do in that time: stop people walking past, give them a reason to remember the brand, and send them away telling a friend. SERVER LAG is built around those three jobs.

**It stops people.** The rule needs no explanation because every esports fan already knows it: you deliver drinks in the arena, and every delivery makes your own ping worse, from 20 ms all the way to 999 ms. The camera answers at once; only your body obeys late. From the aisle, what a passer-by sees is a player running into a wall a moment after pressing the key, while an announcer and a crowd react. That is a spectacle, and spectacles gather a queue.

**It carries the sponsor.** Ten boards around the arena are sponsor space. They ship with ads for made-up brands, and booth staff can replace them with real sponsor names or artwork by editing a settings file and adding image files: no rebuild, no developer needed on site. The boards line the floor the player runs on, so they are on screen through the run and can appear in the photo of the fall that goes on the result card.

**It sends players away advertising.** Each run ends with a result card: a photo of the player's best fall, the ping they survived to, and a nickname for their connection ("Coffee Shop Wi-Fi", "Carrier Pigeon"). A QR code on the card challenges a friend ("beat PING 640") and opens the browser version, which has touch controls, so the friend can play on the phone that scanned the code. The booth's reach continues after the player leaves the hall.

**It runs itself.** A run lasts two minutes at most, so the queue keeps moving. When nobody is playing, an attract mode plays by itself. Instructions are three lines. The loop is complete and resets by itself: title, run, result screen with the score, and back to the title after 45 seconds without input, ready for the next player. The ranking of the day is stored on the booth machine and needs no network. There is a mute key, a pause menu, and a statistics page (F2) so staff can see how many people played and how far they got. Settings such as run length and volume live in a file staff can edit.

## Methodology (the approach, and how it answers the category)

Category 3 asks for a mini game that can be played at a Cloud9 booth or event. The work started from the booth, not from the game.

1. **One rule that the audience already knows.** Lag is the rule: the camera answers at once and the body obeys late, by the ping on screen. Everything else in the game is a consequence of that rule.
2. **Prove the fun before the looks.** A throwaway 2D page tested the delay first. Then a gray-box 3D version tested running, lagging and falling over. Characters, lights and sound came only after the developer had played it and said it was fun.
3. **Booth requirements became features.** A run of two minutes at most, an attract mode that plays by itself, three lines of instructions, a ranking of the day, a result card with a photo of the best fall, a QR code that challenges a friend on their phone, sponsor boards that staff can change in a text file, a statistics page for staff, a mute key and a pause menu.
4. **Fairness was measured, not guessed.** A bot plays through the same delayed input as a person. It was run with different skill settings, and the drink numbers were changed until a careless player ends in the middle of the ping ladder and a careful one can reach the top.
5. **Everything is checked in a build.** 81 automated tests run the real game, and every browser and Windows build was opened and checked, because some bugs only appeared in a build.
6. **Everything can be redistributed.** Third-party files are CC0 or OFL and listed with their sources. When the origin of one sound was questioned, it was removed the same day. The game can be put on a booth, shown in a stream or handed out as a download, and the licence of every third-party file can be looked up.

## About the project

### Inspiration

Everyone who plays online games knows the feeling: you press the key, and the character moves a moment later, straight into a wall. It is infuriating in a match and very funny to watch. SERVER LAG turns that feeling into the whole game, and puts it where esports fans already are: on the arena floor.

The title works twice. You are the server who carries the drinks, and you are lagging against the server.

### What it does

You are the drink runner at an esports event. A yellow beam marks the seat of the player who ordered. Deliver the drink and the next seat lights up.

Every delivery moves your ping one step: 20, 60, 100, 150, 200, 300, 400, 500, 640, 800, 999 ms. The camera still answers at once. Only your body obeys late, by exactly the ping on screen. Run into a wall, a person or a crate and you fall over and spill. An empty glass or the two-minute clock ends the run, and your result reads "I survived up to PING 640".

The ping is the difficulty, and each step adds something that online players will recognise:

- From ping 150, people start walking across your path.
- From ping 300, the other people lag too: they teleport a few metres.
- From ping 400, packet loss: for 0.6 seconds your keys are not sent.

Every hazard is announced before it happens (a shrinking circle on the floor, a countdown bar), so a player who has seen it once can learn to deal with it.

It is built for a booth:

- No explanation needed: three lines on the title screen, and the first delivery is at ping 20.
- A run is two minutes at most. If nobody touches the machine, a demo run plays by itself.
- An announcer and a crowd react to what you do, with captions on screen.
- Today's ranking, with an optional six-letter name for the top five.
- A result card to take away: a photo of your best fall, your ping, and a nickname for your connection ("Coffee Shop Wi-Fi", "Carrier Pigeon").
- A QR code that opens the browser version as a challenge: "A friend challenges you: beat PING 640". The link carries only the ping and the time. The browser version has touch controls, so the friend can play on the phone that scanned the code.
- Ten sponsor boards with ads for made-up brands. Booth staff can replace them with real sponsor names or images by editing a text file, without rebuilding the game.
- For staff: Esc pauses or quits a run, F2 shows the day's statistics, and a settings file controls run length, volume and the attract mode.

### How it was built

- Unity 6 (6000.1.3f1) with the Universal Render Pipeline and the Input System. One scene; the arena, the people, the interface and the ads are all built by code at run time.
- JetBrains Rider 2026.3 was the IDE. The code was written by an AI coding agent in an Air agent session inside Rider. One developer set the direction, played every build and made the decisions; the agent wrote the code, ran the tests and the builds, and reported what it had and had not checked.
- The lag is a small, tested piece of code: every input is recorded with its time, and the character is given the input from one ping ago. Packet loss and the "where your input is" ghost use the same record.
- 81 automated tests (34 Edit Mode, 47 Play Mode) run the real game: delayed movement, crashes, deliveries, teleports, packet loss, the result screen, the pause menu and the booth features. A bot that steers through the same delayed input plays the attract mode, and was used to tune how far players of different skill get.
- Tests and builds were run from the command line through the Unity CLI, on a copy of the project, with sound off.
- Everything that was not made in the project is CC0 or SIL OFL: character models by Quaternius, sound effects by Kenney, music from OpenGameArt, crowd sounds from Freesound. The announcer's voice is synthetic speech generated with an open model. Sources and licences are listed in CREDITS.md.

The day-by-day record of what was done with which tool is in DEVLOG.md (Japanese) and DEVLOG_en.md (English translation). AI_SHOWCASE.md describes how the agent was used, and what was not used.

### Challenges

- Making lag fun and not just annoying. The rule that fixed it: the camera never lags, only the body does, and the INPUT DELAY bar shows the key presses that are still on the way. You always know why you crashed.
- Keeping it fair at ping 999. Hazards are announced, the drink refills a little on each delivery, and the numbers were tuned with the bot.
- Sound made by an agent that cannot hear. Levels, loops and timing were checked by measuring the files and by tests, and then by the developer's ears.
- Licences. A commercial sound bundle was removed early so that every file in the repository can be redistributed.
- Browser builds: some bugs only appeared in a build, so every build was opened and checked, not only the editor.

### What we are proud of

- A stranger can walk up, play without a word of explanation, laugh at their own fall, and leave with a card that makes a friend want to beat it.
- The whole booth loop is there: attract mode, short runs, ranking, a shareable card, a QR challenge that plays on a phone, sponsor boards, staff settings and statistics.
- The game explains a real thing about online play. After two minutes, anyone understands what 300 ms feels like. That understanding is the souvenir.

### What we learned

- One clear rule (camera now, body later) is worth more than many features.
- A hazard is fun when it is announced and unfair when it is not.
- Automated play tests and a bot make it possible to change a game quickly without breaking it.

### What's next

- Real sponsor boards and event branding for a specific event, using the settings file.
- A world ranking across booths (the browser version already has a simple one).
- More "bad connection" events at high ping, each with its own warning.

## Built with

Unity, C#, Universal Render Pipeline, JetBrains Rider, JetBrains Air, Junie, Unity CLI, WebGL

## How JetBrains tools were used

Category 3 asks for a JetBrains tool, "Rider recommended". This project took that recommendation literally and built its whole workflow inside Rider 2026.3: not as an editor the code passed through, but as the place where the code was written, checked, refactored and reviewed.

**Rider was the workshop.** The Unity project stayed open in Rider for the entire build. The game code, the tests and the build scripts were written there, in an Air agent session running inside the IDE (the ten tests and two fixes that Junie wrote are described below). One developer set the direction and played every build; the agent worked in Rider, ran the tests and builds, and reported what it had and had not checked. The day-by-day record of which tool did what is in DEVLOG_en.md.

**Air was the pair of hands.** The agent did not just generate files. Through the IDE tools of the Air session it called Rider's own refactorings 36 times: Extract Method (16) split the four longest methods of the game (the result screen went from 119 lines to 41), and Safe Delete (10), Rename (8) and Change Signature (2) did the rest. When two fields that Unity saves in the scene were renamed, Rider added `FormerlySerializedAs` by itself. That is the difference between an agent editing text and an agent operating an IDE that understands the project: a rename that could silently lose saved values in a plain editor was made safe automatically.

**Inspections were the quality gate.** JetBrains code inspections (`jb inspectcode`, the engine Rider uses) reported 830 findings on the first run. They are down to 20, each kept with a written reason, and a script (`Tools/inspect.py`) fails when a new finding appears, so the count cannot quietly grow back. The inspections earned their place by finding real defects, for example 16 places where a number or a date was formatted with the system's culture, which would have shown "12,5 S" on some machines. An Air view in Rider (`docs/air-view/`) shows the inspection result before and after.

**The formatter ended style arguments.** The project's formatting style was written into `.editorconfig` over four runs of Rider's formatter (`jb cleanupcode`), until the formatter and the code agreed. A run now changes nothing, so a later change, by a person or by an agent, can be brought to the same style with one command.

**Junie was part of the build, first as the second pair of eyes, then as a second pair of hands.** It reviewed the finished code read-only (Junie CLI, with the brief in `docs/JUNIE_CONSULT.md`; its answer is `docs/JUNIE_REVIEW.md`). It confirmed that the refactorings had not changed behaviour, and found two real defects in edge cases, a mistake in the project's own notes and a weakness in the inspection script. All four were fixed the same day. Then it implemented two items of its own review (`docs/JUNIE_TASK.md`, `docs/JUNIE_CHANGES.md`): ten Play Mode tests for the boundaries it had named, and two fixes in the pause menu. Its first version passed every test and failed the JetBrains inspection with five new findings; they went back to the same Junie session and were fixed. In a second task (`docs/JUNIE_TASK2.md`, `docs/JUNIE_CHANGES2.md`) it closed the rest of its review: three more fixes with a test each, and the project's naming style written as rules that Rider reads, so the naming inspection, which had been switched off with 509 findings, is on for the game code and reports nothing. The project's rules for Junie are in `.junie/guidelines.md`. Junie did not write the rest of the game. That is a fair picture of where each tool belongs: Air builds, Rider keeps the code safe to change, and the inspections and Junie catch what the builder missed.

Everything claimed here can be checked in the repository: the `.idea` folder, `.junie/guidelines.md`, `.editorconfig`, the inspection script, the Junie brief, review and changes, and AI_SHOWCASE.md, which also records what was not used and what failed. The longer account is in AI_SHOWCASE.md and DEVLOG_en.md.

## Devpost form, as submitted (2026-12-27)

This section records the form as it was sent. The numbers in it (78 tests, 31 refactorings) are those of that moment. The text above has since been brought up to date (81 tests, 36 refactorings, Junie's second task); the Devpost page has not been changed yet.

Project page: https://devpost.com/software/server-lag

The public page ("Project details") is made of the sections above, in this order: the short pitch (under the heading "Why this game belongs at a booth"), "About the project", "How JetBrains tools were used".

- Built with (tags): unity, c#, rider, jetbrains, junie, webgl, jetbrains-air, urp, unity-cli
- "Try it out" links: the browser version, the repository, the latest release
- Thumbnail: `docs/media/cover-3x2.jpg`
- Gallery, in order, with captions:
  1. `play.jpg`: Deliver the drink to the lit seat. The camera answers at once; your body obeys late, by the ping on screen.
  2. `spill.gif`: Run into something and you fall over and spill the drink.
  3. `ping999.jpg`: Ping 999, the top of the ladder. The sponsor boards around the arena can be replaced from a settings file.
  4. `result.jpg`: The result card: a photo of your best fall, the ping you survived to, and a QR code that challenges a friend.
  5. `ping400.jpg`: Ping 400: packet loss begins. For 0.6 seconds your keys are not sent, after a warning.
  6. `name-entry.jpg`: A top-five run can enter a name of up to six characters, by keyboard, mouse or touch.
  7. `title.jpg`: The title screen: three lines of instructions, and a demo run when nobody is playing.
  8. `pause.jpg`: Esc pauses or quits a run, and the volume can be changed here.

### Additional info (for judges and organizers)

- Category: Category 3 (Event Mini Game)
- New or existing: New. "N/A. The project is new: nothing of it existed before the submission period."
- Code repository: https://github.com/Subara3/server-lag
- Working demo: https://subara3.com/freegame/server-lag/
- Which JetBrains tools: JetBrains Air, Junie, Rider
- Junie used: "Yes, briefly" (the other choices are "Yes, extensively" and "No")
- JetBrains IDE with Air: Yes
- Methodology write-up: the "Methodology" section above, without the bold marks
- Bonus prize: Yes, with https://github.com/Subara3/server-lag/blob/main/AI_SHOWCASE.md

Testing instructions:

```
No account or credentials are needed.

Browser: open https://subara3.com/freegame/server-lag/ in a desktop browser. Press Space or Enter, or click, to start. Move with WASD or the arrow keys, look with the mouse. Esc opens the pause menu (resume, volume, look speed, quit) and M mutes. A gamepad also works, and on a phone held sideways there are touch controls. A run ends after two minutes or when the glass is empty; the result screen then shows the score, the result card and the ranking, and returns to the title by itself.

Windows: download server-lag-windows.zip from https://github.com/Subara3/server-lag/releases/latest, unzip it and run PingGame.exe.

Booth features: leave the title screen untouched to see the demo run (attract mode); F2 shows the statistics of the day; docs/BOOTH.md in the repository describes the settings file (sponsor boards, run length, volume).

From source: Unity 6000.1.3f1. README.md has the steps, and the 78 automated tests run from the Unity Test Runner.
```

How the project meets the main technology requirement:

```
Tools used: JetBrains Rider 2026.3, JetBrains Air (an agent session inside Rider) and Junie (Junie CLI).

Rider was the IDE for the whole build. The Unity project stayed open in Rider, and the game code, the tests and the build scripts were written there. Rider's own refactorings were applied 31 times through the IDE tools of the Air session: Extract Method 16, Safe Delete 10, Rename 3, Change Signature 2. When two fields that Unity saves in the scene were renamed, Rider added FormerlySerializedAs by itself. JetBrains code inspections (jb inspectcode, the engine Rider uses) went from 830 findings to 20; each of the 20 is kept with a written reason, and Tools/inspect.py fails when a new finding appears. Rider's formatter (jb cleanupcode) and .editorconfig keep one style.

Air: an AI coding agent in an Air session inside Rider wrote the game code under the direction of one developer, ran the 78 automated tests and the builds, and called the Rider refactorings above. An Air view (docs/air-view/) shows the inspection result before and after.

Junie: reviewed the finished code read-only (docs/JUNIE_CONSULT.md, docs/JUNIE_REVIEW.md). It found two real defects in edge cases, a mistake in the project notes and a weakness in the inspection script; all four were fixed the same day. It then implemented two items of its own review: ten Play Mode tests and two fixes in the pause menu (docs/JUNIE_TASK.md, docs/JUNIE_CHANGES.md). The rules for Junie are in .junie/guidelines.md. Junie did not write the rest of the game.

Evidence in the repository: the .idea folder, .junie/guidelines.md, .editorconfig, Tools/inspect.py, DEVLOG_en.md (day-by-day record) and AI_SHOWCASE.md (which also records what was not used and what failed).
```

- AI tools: JetBrains Air (the agent session inside Rider), Junie, Kyutai Pocket TTS for the announcer voice, faster-whisper to check the generated lines, and a chat assistant for advice on the wording of the submission text. No image or music generator was used.

"Describe your contribution" (public, on the project page):

```
Solo project. The concept, lag itself as the whole game, is mine, and so is every call on feel, difficulty, sound and licences. I played every build and decided what stayed. The code was written by an AI coding agent in a JetBrains Air session inside Rider, working to my direction; Junie reviewed the result and then wrote ten tests and two fixes of its own. What I brought was the booth-first design, the final say on the tuning, and the refusal to ship anything I had not played.
```

Left for the submitter to fill in: submitter type, organization name, country of residence, province, the two survey questions, and the three eligibility boxes.

## Comment and thumbnail on YouTube (2026-12-27)

Comment under the video, posted from the channel. It is not pinned yet: pinning needs a one-time verification of the channel in YouTube Studio, which only the owner can do. The same verification makes the links in the description clickable.

```
SERVER LAG is a two-minute booth game: every drink you deliver makes your own ping worse, up to 999 ms. Play it in the browser (touch controls on phones): https://subara3.com/freegame/server-lag/ How far up the ping ladder can you get? Built for the Cloud9 x JetBrains hackathon, Category 3. Source: https://github.com/Subara3/server-lag
```

Thumbnail of the video: `docs/media/youtube-thumb.jpg` (1280x720, the ping 999 capture), set in YouTube Studio.

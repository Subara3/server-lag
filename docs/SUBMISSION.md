# Submission text (Devpost)

Text to paste into the Devpost form. The form's own field names may differ; each block below says what it is for.

## Project name

SERVER LAG

## Tagline (one line)

A two-minute booth game: every drink you deliver makes your own ping worse.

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

A booth at an esports event has to make people stop, give the queue something to watch, and send players home with something to remember.

SERVER LAG uses the one problem everyone in that hall has had: lag. You run drinks to the players in an arena. Each delivery raises your ping by a step, from 20 ms to 999 ms. The camera responds immediately. Your body obeys late. A see-through copy of you runs ahead to where your input already is, and your body follows it, often straight into a wall, while the game's announcer and crowd call the crash.

**For people walking past.** When nobody is playing, the game plays itself, falls included.

**For the queue.** A second monitor shows the live ping, the drink that is left, today's ranking and the score to beat next. The highest ping wins, and the faster run breaks a tie. It needs no Wi-Fi.

**For the player.** At 500 ms, reacting is too late. You have to turn before the corner and read where people will be, half a second ahead. That skill grows from one turn to the next, and the ping ladder shows exactly how far it got you.

**For booth staff.** A run lasts two minutes at most, three hard falls empty the glass, and the title comes back by itself. Ten boards around the arena take real sponsor names or artwork from a settings file, with no rebuild. F2 shows how many people played and how far they got.

**After the event.** The result card has a photo of your best fall, the ping you survived and a QR code: "beat PING 640". A friend scans it and answers the challenge on a phone.

## Methodology (the approach, and how it answers the category)

1. **Start with the queue.** The features came from what a booth needs: a demo that plays by itself, short runs, a ranking on a second monitor, a card to take away, sponsor boards.
2. **Use one rule.** The camera responds immediately and the body obeys late, by the ping on screen. Walkers, teleports and packet loss are all things online players know, and each is announced before it happens.
3. **Test the fun before the looks.** First a throwaway 2D page to feel the delay, then a gray box in 3D. Characters, lights and sound came after the developer had played it and said it was fun.
4. **Tune with a bot and a person.** A bot plays through the same delayed input at different skill levels. When the developer found that players failed too rarely for a moving queue, the bot's runs were used to choose new numbers: the drink no longer refills, and a crash costs more.
5. **Check every change the same way.** An agent in JetBrains Air wrote most of the code inside Rider. Rider's refactorings changed its structure, Junie reviewed it and built features, and everything had to pass 106 automated tests and the JetBrains inspections.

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
- Today's ranking, with an optional six-letter name for the top five, on the game screen and on a second monitor for the queue. No network needed.
- A result card to take away: a photo of your best fall, your ping, and a nickname for your connection ("Coffee Shop Wi-Fi", "Carrier Pigeon").
- A QR code that opens the browser version as a challenge: "A friend challenges you: beat PING 640". The link carries only the ping and the time. The browser version has touch controls, so the friend can play on the phone that scanned the code.
- Ten sponsor boards with ads for made-up brands. Booth staff can replace them with real sponsor names or images by editing a text file, without rebuilding the game.
- For staff: Esc pauses or quits a run, F2 shows the day's statistics, and a settings file controls run length, volume and the attract mode.

### How it was built

- Unity 6 with the Universal Render Pipeline and the Input System. The arena, the interface and the parody ads are built by code at run time.
- JetBrains Rider 2026.3 was the IDE. Most of the code was written by an AI coding agent in a JetBrains Air session inside Rider, under the direction of one developer who played the builds and made the decisions. Junie built the audience screen.
- The lag is a small, tested piece of code: every input is recorded with its time, and the character is given the input from one ping ago. Packet loss and the see-through copy use the same record.
- 106 automated tests (48 Edit Mode, 58 Play Mode) run the real game: delayed movement, crashes, deliveries, teleports, packet loss, the camera, the result screen and the booth features.
- Everything that was not made in the project is CC0 or SIL OFL, apart from the announcer's voice, which is synthetic speech from an open model. Sources and licences are listed in CREDITS.md.

How the JetBrains tools were used is told in AI_SHOWCASE.md. DEVLOG_en.md is the day-by-day record.

### Challenges

- **Making lag fun.** The camera never lags, only the body does, and the see-through copy shows where your input already is. You can see why you crashed.
- **Keeping ping 999 playable.** Every hazard is announced, and a bot that uses the same delayed input can finish the ladder.
- **Sound from an agent that cannot hear.** Levels, loops and timing were measured from the files, then judged by the developer's ears.
- **Bugs that only exist in a build.** The first browser build had a pink floor and stopped at the first seat. Since then the builds are opened and played, not only the editor.

### What we are proud of

- The whole booth loop is there: a demo that plays by itself, short runs, a second screen for the queue, a card, a challenge that plays on a phone, sponsor boards and staff statistics.
- It explains something real about online play. Two minutes in, you know what 300 ms feels like.
- The check that Junie helped to tighten stopped Junie's own code within the hour.

### What we learned

- One rule that the audience knows already carries more than a list of features.
- A hazard is fair when it is announced.
- Automated tests can all pass on code that the inspections still have good reasons to send back.

### What's next

- Real sponsor boards and event branding for a specific event, using the settings file.
- A world ranking across booths (the browser version already has a simple one).
- More "bad connection" events at high ping, each with its own warning.

## Built with

Unity, C#, Universal Render Pipeline, JetBrains Rider, JetBrains Air, Junie, Unity CLI, WebGL

## How JetBrains tools were used

**Rider and Air.** The Unity project was open in Rider, and an AI coding agent in a JetBrains Air session inside it wrote most of the game, its tests and its build scripts. The agent also ran Rider's own refactorings from that session, 36 times: Extract Method 16, Safe Delete 10, Rename 8, Change Signature 2. The method that draws the result screen went from 119 lines to 41, and the main game loop from 110 to 59. When a field that Unity saves in the scene was renamed, Rider added `FormerlySerializedAs`, and the saved value was kept.

**Inspections.** The first run of JetBrains inspections reported 830 findings. The count is now 18, each with a written reason, and `Tools/inspect.py` fails when a new one appears. Sixteen of the findings were numbers and dates formatted with the computer's regional settings: on a German booth PC a time would have read "12,5 S".

**Formatter.** The project's style is written in `.editorconfig` for Rider's formatter (`jb cleanupcode`), so the agent's code and Junie's code come out the same.

**Junie as reviewer.** Junie compared the refactored code with the version before it, confirmed that the behaviour was the same, and found two real bugs. It also found that the inspection script could miss a new finding. The script was made stricter the same evening. Within the hour it refused Junie's own change, ten tests and two fixes, for five new findings, and Junie corrected them.

**Junie as builder.** Junie wrote the project's naming rules, which let a naming inspection with 509 findings be switched back on. It then built the audience screen, the second monitor for the queue, with 16 tests. The inspections sent the first version back with 11 new findings, together with a request for numbers that can be read from several metres away.

The full story, with the commits, Junie's briefs and its unedited answers, is in AI_SHOWCASE.md.

## Devpost form, next update (not sent yet)

Replace on the project page: the tagline, the short pitch, "About the project" and "How JetBrains tools were used" (the sections above). Replace in the form: the methodology (without the bold marks) and the two fields below. Send this only after the site, the release and the repository hold the same version.

How the project meets the main technology requirement:

```
Tools used: JetBrains Rider 2026.3, JetBrains Air (an agent session inside Rider) and Junie (Junie CLI).

Air and Rider: an AI coding agent in an Air session inside Rider wrote most of the game, its tests and its build scripts. From that session it ran Rider's own refactorings 36 times (Extract Method 16, Safe Delete 10, Rename 8, Change Signature 2). The result screen's main method went from 119 lines to 41, the game loop from 110 to 59.

Inspections: 830 findings on the first run, 18 now, each with a written reason. Tools/inspect.py fails when a new finding appears.

Junie: reviewed the refactored code and found two bugs and a hole in the inspection script; wrote thirteen tests and five fixes from its review; wrote the project's naming rules; and built the audience screen (second monitor, no network) with 16 tests. The inspections sent Junie's code back twice, and Junie corrected it.

Evidence: AI_SHOWCASE.md, docs/JUNIE_REVIEW.md, docs/JUNIE_TASK3.md, docs/JUNIE_CHANGES3.md, .junie/guidelines.md, .editorconfig, Tools/inspect.py, the .idea folder and DEVLOG_en.md.
```

- Junie used: "Yes, extensively" (it was "Yes, briefly"). Decided by the submitter on 2026-12-30.
- Testing instructions: 78 tests becomes 106, and the booth features gain the audience screen (the button on the title page in a desktop browser; F3 on Windows with a second monitor).

"Describe your contribution" (approved by the submitter on 2026-12-30):

```
Solo project. The concept, lag itself as the whole game, is mine, and so is every call on feel, difficulty, sound and licences. I played the builds and decided what stayed, and I asked for the changes that make it work as a booth game: shorter turns, falls you can see, a wider-looking arena. Most of the code was written by an AI coding agent in a JetBrains Air session inside Rider, working to my direction. Junie reviewed it, wrote tests and fixes, and built the audience screen.
```

Gallery for the next update, in order, with captions (thumbnail: `docs/media/cover-3x2.jpg`):

1. `ghost.jpg`: Ping 999. The blue ghost stands where your keys say you are; your body gets there a second later.
2. `spill.gif`: Run into someone and you fall over and spill the drink.
3. `audience.jpg`: The audience screen on a second monitor: live ping, drink left, today's ranking and the score to beat. No Wi-Fi needed. (Sample names.)
4. `play.jpg`: Ping 640. Deliver the drink to the lit seat while your body runs behind your input.
5. `packet-loss.jpg`: Packet loss: for 0.6 seconds your keys are not sent, after a warning.
6. `result.jpg`: The result card: a photo of your best fall, the ping you survived to, and a QR code that challenges a friend.
7. `title.jpg`: The title screen: three lines of instructions, and a demo run when nobody is playing.

## Devpost form, as submitted (2026-12-27)

This section records the form as it was sent. The numbers in it (78 tests, 31 refactorings) are those of that moment. The sections above are newer; the Devpost page has not been changed yet.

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

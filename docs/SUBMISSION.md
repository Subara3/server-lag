# Submission text (Devpost)

Text to paste into the Devpost form. The form's own field names may differ; each block below says what it is for.

## Project name

SERVER LAG

## Tagline (one line)

A two-minute booth game: every delivery raises your ping, up to 999 ms, and your body obeys late.

## Category

Category 3: Event Mini Game

## Links

- Play in the browser: https://subara3.com/freegame/server-lag/
- Source: https://github.com/Subara3/server-lag
- Windows build: https://github.com/Subara3/server-lag/releases/latest
- Video: https://youtu.be/jaRQIFxz8Sk

## Video on YouTube (title and description)

Title:

```
SERVER LAG: every drink you deliver makes your ping worse (Cloud9 x JetBrains Hackathon)
```

Description:

```
SERVER LAG is a two-minute booth game for esports events. You are the drink runner in an arena. Every drink you deliver makes your own ping worse, from 20 ms up to 999 ms. The camera still answers at once; only your body obeys late. A blue ghost runs ahead to where your keys say you are, and a second screen shows the whole queue your live ping.

Play in the browser: https://subara3.com/freegame/server-lag/
Source (MIT): https://github.com/Subara3/server-lag
Windows build: https://github.com/Subara3/server-lag/releases/latest

Built for the Cloud9 x JetBrains "Sky's The Limit" Hackathon, Category 3 (Event Mini Game). Made with Unity 6 and C# in JetBrains Rider, with an AI coding agent in a JetBrains Air session, and Junie.

The run in this video is played by the game's own bot, through the same delayed input as a player. The commentators' voices are synthetic (Kyutai Pocket TTS). The leaderboard names and the booth statistics are sample data. Music and sound effects are CC0; the sources are in CREDITS.md in the repository.
```

Settings: public; not made for kids.

## Project story (the body of the Devpost page)

You run drinks to the players in an esports arena, and every delivery raises your own ping, from 20 ms to 999 ms. The camera answers at once, while your body obeys late by exactly the ping on screen. A blue ghost runs ahead to where your keys say you are, and your body follows it into walls, crates and people as the announcer calls the crash.

SERVER LAG is a two-minute booth game built around that delay, with a second screen for the queue.

### The queue has its own screen

A second monitor shows the live ping, the drink that is left, today's ranking and the score to beat next. It runs on the booth machine and needs no Wi-Fi.

The ghost makes the delay visible, so people watching can see the crash coming before the player's body gets there. When nobody is playing, the game plays itself, falls included.

### The skill: reading ahead

At 500 ms, reacting is too late. You turn before the corner and steer for where people will be half a second from now. That is the habit a bad connection asks of any online player, and the ping ladder measures it: 20, 60, 100, 150, 200, 300, 400, 500, 640, 800, 999.

Each stage brings trouble that players will recognise:

- **From ping 150**, people walk across your path.
- **From ping 300**, the other people lag too, and teleport.
- **From ping 400**, packet loss: for 0.6 seconds your keys are not sent.

Teleports and packet loss are announced before they hit, so a player can learn to beat them. The highest ping wins the day, and the faster run breaks a tie.

### Two minutes, then the next player

The title screen explains the game in three lines, and the first delivery is at ping 20. Three hard falls empty the glass. The title comes back by itself, ready for the next person.

### Players take the challenge home

The result card has a photo of your best fall, the ping you survived and a name for your connection, such as "Coffee Shop Wi-Fi" or "Carrier Pigeon". Its QR code dares a friend: "beat PING 640". The friend can answer on the phone that scanned it.

### Ready for a sponsor

Ten boards around the arena take real sponsor names or artwork from a settings file, with no rebuild. They stand along the floor where the player runs. One key shows staff how many people played today and how far they got.

### How the lag works

Every input is recorded with its time, and the body receives the input from one ping ago. The ghost and packet loss use the same record. A bot plays through that same delayed input at different skill levels, and its runs were used to choose the difficulty numbers.

The game is built in Unity 6. Its arena, interface and parody ads are drawn by code, and 110 automated tests play the real game: crashes, deliveries, teleports, packet loss, the camera and the booth features.

### Built with Rider, Air and Junie

**Air and Rider.** An AI coding agent in a JetBrains Air session inside Rider wrote most of the code. From that session it could preview a Rider refactoring, see every use it would touch, and then apply it. It applied 36. The result screen's main method went from 119 lines to 41, and the game loop from 110 to 59.

**Inspections.** JetBrains inspections went from 830 findings to 18, each with a written reason, and a script stops any change that adds a new one. They caught 16 numbers and dates that would have gone wrong abroad: on a German booth PC, a time would have read "12,5 S".

**Junie.** Junie predicted which of the game's explanations would not match how it plays, then wrote a test for each. The blue ghost was more than 25 cm off in 259 of 336 stops. After Junie's fix, in none. Junie also reviewed the code and found two bugs and a hole in the inspection script. The script was tightened the same evening, and within the hour it stopped Junie's own next change, which Junie then corrected. The project's naming rules and the queue's screen, with its 16 tests, are Junie's work too.

The whole story, with commits, is in AI_SHOWCASE.md. How it was made, in one minute: https://youtu.be/0iXBEGIxKWw

## Methodology (the approach, and how it answers the category)

1. **Start with the queue.** The second screen, the short runs and the result card are there for the people waiting, playing and leaving.
2. **Make the delay visible.** The camera answers at once and the body obeys late. The ghost shows where the input already is, so the player and the queue can both see why a crash happened.
3. **Find the fun first.** A throwaway 2D page tested the feel of the delay, then a gray box in 3D. Characters, lights and sound came after the delay had been played in both.
4. **Tune with a bot and a person.** The developer played and asked for a faster turnover. A bot that plays through the same delayed input was then used to choose the numbers: the drink no longer refills, and a crash costs more.
5. **Give each JetBrains tool a job.** An agent in Air wrote most of the code inside Rider. Rider's refactorings reshaped it. Junie reviewed it and built features. JetBrains inspections and 110 automated tests checked the changes.

## Built with

Unity, C#, Universal Render Pipeline, JetBrains Rider, JetBrains Air, Junie, Unity CLI, WebGL

## Devpost form, updated on 2026-12-30

Sent on 2026-12-30: the tagline and the project story (above), the pictures, the video, the methodology (without the bold marks) and the fields below.

How the project meets the main technology requirement:

```
Tools used: JetBrains Rider 2026.3, JetBrains Air (an agent session inside Rider) and Junie (Junie CLI).

Air and Rider: an AI coding agent in an Air session inside Rider wrote most of the game, its tests and its build scripts. From that session it ran Rider's own refactorings 36 times (Extract Method 16, Safe Delete 10, Rename 8, Change Signature 2). The result screen's main method went from 119 lines to 41, the game loop from 110 to 59.

Inspections: 830 findings on the first run, 18 now, each with a written reason. Tools/inspect.py fails when a new finding appears.

Junie: reviewed the refactored code and found two bugs and a hole in the inspection script; turned its own review into tests and fixes in two rounds (ten tests and two fixes, then three tests and three fixes); predicted which of the game's explanations would not match how it plays, wrote a test for each and fixed the two that failed (the blue ghost was more than 25 cm off in 259 of 336 stops, now in none); wrote the project's naming rules; and built the audience screen (second monitor, no network) with 16 tests. The inspections sent Junie's code back twice, and Junie corrected it.

Evidence: AI_SHOWCASE.md, docs/JUNIE_REVIEW.md, docs/JUNIE_TASK3.md, docs/JUNIE_CHANGES3.md, docs/JUNIE_CHANGES4.md, .junie/guidelines.md, .editorconfig, Tools/inspect.py, the .idea folder and DEVLOG_en.md.
```

- Junie used: "Yes, extensively" (it was "Yes, briefly"). Decided by the submitter on 2026-12-30.
- Testing instructions: 78 tests becomes 110, and the booth features gain the audience screen (the button on the title page in a desktop browser; F3 on Windows with a second monitor).

"Describe your contribution" (approved by the submitter on 2026-12-30):

```
Solo project. The concept, lag itself as the whole game, is mine, and so is every call on feel, difficulty, sound and licences. I played the builds and decided what stayed, and I asked for the changes that make it work as a booth game: shorter turns, falls you can see, a wider-looking arena. Most of the code was written by an AI coding agent in a JetBrains Air session inside Rider, working to my direction. Junie reviewed it, wrote tests and fixes, and built the audience screen.
```

Gallery, in order, with captions (thumbnail: `docs/media/cover-3x2.jpg`):

1. `ghost.jpg`: Ping 999. The blue ghost stands where your keys say you are; your body gets there a second later.
2. `spill.gif`: Run into someone and you fall over and spill the drink.
3. `audience.jpg`: The audience screen on a second monitor: live ping, drink left, today's ranking and the score to beat. No Wi-Fi needed. (Sample names.)
4. `play.jpg`: Ping 640. Deliver the drink to the lit seat while your body runs behind your input.
5. `packet-loss.jpg`: Packet loss: for 0.6 seconds your keys are not sent, after a warning.
6. `result.jpg`: The result card: a photo of your best fall, the ping you survived to, and a QR code that challenges a friend.
7. `title.jpg`: The title screen: three lines of instructions, and a demo run when nobody is playing.

## Devpost form, as submitted (2026-12-27)

This section records the form as it was sent. The numbers in it (78 tests, 31 refactorings) are those of that moment. The section above records the update of 2026-12-30.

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
